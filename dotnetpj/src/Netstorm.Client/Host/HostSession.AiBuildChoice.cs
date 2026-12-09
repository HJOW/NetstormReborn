using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// AI 건설 선택·지갑을 같은 실제 본체·TYPE·사제 상태·SP에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 실제 본체·Player9로 지갑을 읽는 AI 지갑 본체다.</summary>
    private RawAiWallet? _aiWallet;

    /// <summary>조립한 AI 지갑 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiWallet AiWallet => _aiWallet ?? throw new InvalidOperationException("AI 지갑 미연결");

    /// <summary>같은 실제 본체·TYPE·사제 상태·비용으로 다음 건설을 고르는 본체다.</summary>
    private RawAiBuildChoice? _aiBuildChoice;

    /// <summary>조립한 건설 선택 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiBuildChoice AiBuildChoice => _aiBuildChoice ?? throw new InvalidOperationException("AI 건설 선택 미연결");

    /// <summary>원문 004922e0의 진단 뒤 같은 실제 Player 활성/사제 owner 상태를 읽는다. 범위 밖은 원문과 같이 참으로 빠져 적 자금 부족으로 처리한다.</summary>
    /// <param name="owner">조회할 소유자 번호다.</param>
    /// <returns>적 사제가 죽었으면 참이다.</returns>
    /// <remarks>2026-12-10 1.971에서 R6-live4c5 건설 선택 결선용으로 추가했다. 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2956행의 <c>AiPriestDead</c>와 <c>o/RawMissionOutcome.cpp</c> 39행의 <c>PriestDead</c>다.</remarks>
    private bool AiPriestDead(uint owner)
    {
        if (owner < 1 || owner > 8)
        {
            _aiRuntimeDiagnostics.Add("choice:playerId > INVALID_PLAYER_ID && playerId < MAX_PLAYERS");
            return true;
        }

        return (PlayerRecords[(int)owner * PlayerRecordStride + PlayerFlagsOffset] & 0x22) == 0
            || PriestState.Priests.GetOwnerState()[owner] == 2;
    }

    /// <summary>같은 실제 지갑·사제 상태·비용·SP에 건설 선택 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <remarks>2026-12-10 1.971에서 R6-live4c5 건설 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2837행의 지갑 조립과 2907~2908행의 건설 선택 조립이다.
    /// 워크샾 기본 TYPE은 theme0/1/2/3이 읽는 86/87/88/85이며, 신전 TYPE은 theme0/1/2이 읽는 123/124/125다(보호 PE 기본값과 같음).
    /// 지갑 비활성은 같은 현재 챌린지 모드·데모 조회를 빌리며, 건설 비용은 전개 본체에 실제 연결한다(호출 시점에 해결하므로 배치 본체보다 먼저 조립한다).</remarks>
    private void BuildAiBuildChoiceDevice(IReadOnlyList<OriginalTypeRecord> types)
    {
        if (_aiWallet is not null || _aiBuildChoice is not null)
        {
            throw new InvalidOperationException("AI 건설 선택 장치 중복 연결");
        }

        ArgumentNullException.ThrowIfNull(types);
        _aiWallet = new RawAiWallet(
            () => BorrowAiWalletMemory(),
            () => new ReadOnlyMemory<byte>(PlayerRecords),
            new AiWalletReads
            {
                Disabled = () => OwnerMode.Challenge,
                Demo = () => _aiDemo() != 0,
            });
        uint[] workshops = [86u, 87u, 88u, 85u];
        _aiBuildChoice = new RawAiBuildChoice(AiBrainMemory, types,
            new AiBuildChoiceGlobals
            {
                LocalOwner = () => MissionPlayer.BattleOwner,
                PlayerKnown = () => MissionPlayer.PlayerKnown,
                CollectorType = () => GameAux.TempleProductTypeBox.Value,
                DaisType = () => GameAux.DaisTypeBox.Value,
                Workshops = workshops,
                Temple = index => index switch
                {
                    0u => 123u,
                    1u => 124u,
                    2u => 125u,
                    _ => throw new ArgumentOutOfRangeException(nameof(index), "AI 건설 선택 신전 theme 범위"),
                },
            },
            new AiBuildChoiceHooks
            {
                Captured = AiPriestCaptured,
                Dead = AiPriestDead,
                CanAfford = (token, type) => AiDeployment.CanAfford(token, type),
                Wallet = owner => AiWallet.Balance(owner),
                StoredSp = owner => BitConverter.UInt32BitsToSingle(Sp.Get(owner)),
                Assertion = (text, line) => _aiRuntimeDiagnostics.Add("choice:" + line + ":" + text),
            });
    }
}
