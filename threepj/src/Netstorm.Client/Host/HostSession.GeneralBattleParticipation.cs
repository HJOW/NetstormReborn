using System.Buffers.Binary;
using Netstorm.Client.Chat;
using Netstorm.Core.Original;

// 일반 Login과 고정 동맹 수신이 같은 실제 연결/Chat/AI 참여 부모를 빌린다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession::ConnectAi와 Login::Begin의 실제 참여 장치 결선이다.</summary>
public sealed partial class HostSession
{
    /// <summary>이번 일반 전투가 소유하며 고정 수신과 Login이 공유하는 유일한 참여 부모다.</summary>
    private RawPlayerParticipation? _generalBattleParticipation;
    /// <summary>현재 같은 실제 일반 World의 참여 부모를 빌리고 조회로 생성하지 않는다.</summary>
    public RawPlayerParticipation GeneralBattleParticipation
    {
        get { RequireGeneralBattleTerrainWorld(); return _generalBattleParticipation ?? throw new InvalidOperationException("일반 전투의 실제 참여 부모 미설치"); }
    }
    /// <summary>모듈 준비 중 실제 장기 채널/연결과 소유한 AI 수명만 한 번 결합한다. 생성 시 현재 Player/Chat/전송을 실행하지 않는다.</summary>
    public void InstallNativeGeneralBattleAllianceDevices(RawChatChannels channels, HostAlliancePacketEffects effects, Action<PlayerParticipationAssertion> assertion)
    {
        ArgumentNullException.ThrowIfNull(channels); ArgumentNullException.ThrowIfNull(effects); ArgumentNullException.ThrowIfNull(assertion);
        RequireGeneralBattleTerrainWorld();
        if (!_generalBattleModulesPreparing || _generalBattleParticipation is not null || _generalBattleLoginStarted || _campaignTransport is null
            || effects.IgnoredSubscriber is null || effects.Tell is null || effects.Broadcast is null || effects.Status is null)
            throw new InvalidOperationException("일반 참여의 같은 실제 준비/Chat/연결/한 번 결합 계약");
        var participation = new RawPlayerParticipation(Pool.Edition, PlayerRecords, Alliances, HiddenPlayers, new(), new()
        {
            Assertion = assertion, AssignConnection = (pending, owner) => CampaignTransport.Assign(pending, owner),
            RejectLogin = pending => GeneralBattleLogin.Server.SendReply(pending, 0), Disconnect = pending => CampaignTransport.Close(pending),
            ClearChat = channels.Clear, AddChat = (subscriber, name, channel) => { _ = channels.AddToChannel(subscriber, name, channel); },
            SendAlliance = (target, owner, mask) =>
            {
                byte[] packet = [1, 0x3d, 9, 0, unchecked((byte)owner), 0, 0, 0, 0];
                BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(5), mask); _ = CampaignTransport.Send(unchecked((int)target), packet);
            },
            // 20차: 사라지는 본체의 개선 계획을 함께 버린다(LAN/메타는 항상 기존 전략이라 보통 비어 있다). (2026-12-24 CP-AI20)
            DestructBrain = brain => { _aiImproved?.Forget(brain); AiConstructorFor(brain).Destruct(brain); },
            FreeBrain = brain =>
            {
                AiConstructorFor(brain).FreeBody(brain); _aiConstructors.Remove(brain);
                // 실제 반납한 토큰의 진단 항목만 지우고 다른 현재 AI를 초기화하지 않는다.
                foreach (uint owner in AiBrains.Where(pair => pair.Value == brain).Select(pair => pair.Key).ToArray()) AiBrains.Remove(owner);
            },
        });
        participation.BindCurrentInputs(new()
        {
            LocalOwner = () => MissionPlayer.BattleOwner, PlayerKnown = () => MissionPlayer.PlayerKnown,
            Battle = () => OwnerMode.Battle, Metamap = () => OwnerMode.Challenge, LocalTransport = () => LocalState.Simulconnect.Value,
        });
        BindFixedAlliancePackets(participation, effects with { Boss = () => Gameplay.Authority.Boss });
        _generalBattleParticipation = participation;
    }
}
