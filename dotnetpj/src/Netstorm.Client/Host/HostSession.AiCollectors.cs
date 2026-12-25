using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// AI 수집자가 실제 생산·비용·배치·사제·음향 장치를 같은 세션에서 사용하도록 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 본체·풀·TYPE·난수·현재 전역을 빌리는 실제 수집자 본체다.</summary>
    private RawAiCollectors? _aiCollectors;

    /// <summary>조립된 수집자 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiCollectors AiCollectors => _aiCollectors ?? throw new InvalidOperationException("AI 수집자 미연결");

    /// <summary>같은 세션 사운드 서비스의 수집자 드롭 효과음 요청 장치다. 바인딩 전에는 null이며 실제 장면·전역 소리 본체는 Game 계층에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.004에서 R6-live4c37 b1 효과음 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2897행의 collectors dropSound 조립이다.</remarks>
    private Action? _aiCollectorDropSound;

    /// <summary>같은 세션 사운드 서비스의 수집자 드롭 효과음 요청기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="sound">같은 전역 소리에 droppiece.wav를 재생하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.004에서 R6-live4c37 b1 효과음 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2897행의 collectors dropSound 조립이다. 실제 장면 소리 본체 연결은 Game 후속에서 잇는다.</remarks>
    public void BindAiCollectorDropSound(Action sound)
    {
        ArgumentNullException.ThrowIfNull(sound);
        if (_aiCollectorDropSound is not null)
        {
            throw new InvalidOperationException("AI 수집자 효과음 장치 중복 연결");
        }

        _aiCollectorDropSound = sound;
    }

    /// <summary>같은 세션 사운드 서비스로 수집자 드롭 효과음을 재생한다. 바인딩 전에는 명시 오류다.</summary>
    /// <remarks>2026-12-13 2.004에서 R6-live4c37 b1 효과음 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2897행의 collectors dropSound 조립이다. 배치 통지 갈고리와 검사가 같은 진입점을 공유하며 실제 장면 소리 본체 연결은 Game 후속에서 잇는다.</remarks>
    public void PlayAiCollectorDropSound()
    {
        (_aiCollectorDropSound ?? throw new InvalidOperationException("AI 수집자 효과음 미연결(R6)"))();
    }

    /// <summary>원문 4922e0의 진단 뒤 같은 실제 Player 활성/flags22·사제 owner 상태를 읽는다. 범위 밖은 원문과 같이 거짓으로 빠져 비행 선택을 건너뛴다.</summary>
    /// <param name="owner">조회할 소유자 번호다.</param>
    /// <returns>적 사제가 있으면 참이다.</returns>
    /// <remarks>2026-12-10 1.965에서 R6-live4 b1 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2952행의 AiEnemyAvailable이다.</remarks>
    private bool AiEnemyAvailable(uint owner)
    {
        if (owner < 1 || owner > 8)
        {
            _aiRuntimeDiagnostics.Add("assert:enemyPlayerId != INVALID_PLAYER_ID");
            return false;
        }

        return (PlayerRecords[(int)owner * PlayerRecordStride + PlayerFlagsOffset] & 0x22) != 0
            && PriestState.Priests.GetOwnerState()[owner] == 0;
    }

    /// <summary>같은 생산 조회·HP·로그 장치를 수집자 하위 여덟 갈고리에 연결한다.</summary>
    /// <remarks>2026-11-25 R4-5b 수집자 호출자용으로 추가했다. 근거: cpppj RawCampaignSession.cpp의 수집자 AiCollectorsHooks 조립이다.
    /// 2026-12-10 1.965에서 R6-live4 b1 결선으로 구매 비교·참여 상태·배치 검사를 실제 장치에 연결했다. 생산 배치는 전개 본체를 거쳐 R11 송신·R6 로컬 갈래에서 명시 거부한다. 효과음은 2026-12-13 2.004에서 같은 세션 사운드 서비스 바인딩에 이었고 실제 장면 소리 본체는 Game 후속에서 잇는다.</remarks>
    private void BuildAiCollectorsDevice(IReadOnlyList<OriginalTypeRecord> types, RawAiStrategySetup strategy)
    {
        if (_aiCollectors is not null)
        {
            throw new InvalidOperationException("AI 수집자 장치 중복 연결");
        }

        RawSquidReward hp = _fortHp ?? throw new InvalidOperationException("AI 수집자 HP 미연결");
        _aiCollectors = new RawAiCollectors(AiBrainMemory, Pool, types, Game,
            new AiCollectorsGlobals
            {
                Now = () => ProcessTime.Value,
                LocalOwner = () => MissionPlayer.BattleOwner,
                InvalidGraph = () => TerrainBookkeeping.InvalidGraph,
            },
            new AiCollectorsHooks
            {
                EnforceFunds = true, // 특수 비행 수집자도 본섬 배치 전에 자금을 본다(2.474, cpppj 1577).
                Product = strategy.FindProduct,
                CanAfford = (token, type) => AiDeployment.CanAfford(token, type),
                MaxHitPoints = priest => hp.MaxHitPoints(priest),
                EnemyAvailable = AiEnemyAvailable,
                MayPlace = query => MayPlaceMissionFortGameplay(query),
                HasEnergy = query => EnergySupply.Evaluate(query.X, query.Y, query.Type, query.Owner, out _) != 0, // 저장 후보 재검사와 같은 공급 판정이다(D12, 2.293).
                Deploy = (token, type, x, y, argument, direction) => AiDeployment.Place(token, type, x, y, argument, direction),
                Log = (brain, type, x, y) => _aiRuntimeLogs.Add(brain + ":collector:" + type + ":" + x + "," + y),
                DropSound = () => PlayAiCollectorDropSound(),
            });
    }

    /// <summary>현재 owner1..8의 실제 brain에 수집자 확보를 실행한다. brain 부재는 효과 없이 거짓이다.</summary>
    /// <remarks>근거: cpppj RawCampaignSession.cpp의 전체 프레임 수집자 호출 순서다. 매 프레임 호출은 R4-5e 틱 결선에서 잇는다.</remarks>
    public bool ManageAiCollectors(uint owner)
    {
        if (owner < 1 || owner > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "AI 수집자 소유자는 1..8이어야 합니다.");
        }

        if (!AiBrains.TryGetValue(owner, out uint brain))
        {
            return false;
        }

        AiCollectors.Ensure(brain);
        return true;
    }
}
