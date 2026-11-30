using Netstorm.Core.Original;
using Netstorm.Net;

// RawCampaignMeltdown.inc의 요청/배포와 실제 피해·지면/다리·시청각을 같은 Session에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 실제 Source와 Native 세계를 빌리는 Meltdown 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 현재 풀/해시의 검색·수신 본체이며 조회로 생성하지 않는다.</summary>
    private RawMeltdown? _worldMeltdown;
    /// <summary>실제 현재 권한/로컬 소유자와 동일 동맹 배열·정적 헤더다.</summary>
    private MeltdownState? _worldMeltdownState;
    /// <summary>준비/반납 경계를 확인하고 같은 실제 본체를 빌린다.</summary>
    public RawMeltdown WorldMeltdown { get { RequireMeltdownWorld(); return _worldMeltdown!; } }
    /// <summary>현재 값 조회 장치와 같은 헤더 owner를 반환한다.</summary>
    public MeltdownState WorldMeltdownState { get { RequireMeltdownWorld(); return _worldMeltdownState!; } }
    /// <summary>전송·시전이나 현재 전역 초기화 없이 실제 후단을 한 번 조립한다.</summary>
    public void BuildMeltdownWorldDevices(Action<string> sound)
    {
        ArgumentNullException.ThrowIfNull(sound); RequireBombTargetsWorld();
        if (_worldMeltdown is not null) throw new InvalidOperationException("실제 Meltdown 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("Meltdown 실제 Native Surface 미연결");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("Meltdown 실제 TYPE 미연결");
        var hash = _terrainHash ?? throw new InvalidOperationException("Meltdown 실제 해시 미연결");
        var damage = WorldDamageBindings.DamageHooks(new()).Damage ?? throw new InvalidOperationException("Meltdown 실제 가상98 미연결");
        RawSquidReward hp = Reward;
        var state = new MeltdownState
        {
            Boss = () => { RequireMeltdownWorld(); return Gameplay.Authority.Boss ? 1u : 0; },
            LocalOwner = () => { RequireMeltdownWorld(); return MissionPlayer.BattleOwner; }, Alliances = Alliances,
        };
        var body = new RawMeltdown(Pool, hash, types, WorldFrames, state, new()
        {
            HasHitPoints = sid => { RequireMeltdownWorld(); return hp.HasHitPoints(sid); },
            Assertion = line => { RequireMeltdownWorld(); storage.AssertDisplay("boss", @".\Bomb.cpp", line); },
            Find = (x, y, radius, targets) => { RequireMeltdownWorld(); _worldMeltdown!.Find(x, y, radius, targets); },
            Send = SendWorldMeltdownRequest,
            Broadcast = packet => { RequireMeltdownWorld(); storage.BroadcastAssetPacket(packet); },
            Receive = (_, _, packet) => ReceiveWorldMeltdownEffect(packet.Span),
            Destroy = (sid, flags) => { RequireMeltdownWorld(); DestroyWorldObject(sid, flags); },
            Damage = (sid, amount, owner, parent) => { RequireMeltdownWorld(); damage(checked((ushort)sid), amount, unchecked((byte)owner), checked((ushort)parent)); },
            Ground = EmitGroundGunImpact, Edge = ConvertWorldBridgeEnd, Visual = EmitGunImpact,
            Sound = name => { RequireMeltdownWorld(); sound(name); },
        });
        _worldMeltdownState = state; _worldMeltdown = body;
    }
    /// <summary>현재9번 연결의 실제 Source를 대여한 동안 같은 원문 가상 송신을 실행한다.</summary>
    private void SendWorldMeltdownRequest(int target, ReadOnlyMemory<byte> packet)
    {
        RequireMeltdownWorld(); var registry = Connections.Registry; var slots = registry.Cleanup().Transceivers;
        uint token = target >= 0 && target < slots.Length ? slots[target] : 0;
        using NativeBattleSource? source = token == 0 ? null : Connections.PacketSources.Resolve(registry.Node(token))
            ?? throw new InvalidOperationException("Meltdown 실제 요청 Source 수명 미공개");
        _ = registry.SendMutableNative(target, packet.ToArray(), Gameplay.PlayerRecords.Records, _surfaceStorage!.AssertDisplay);
    }
    /// <summary>선택된 실제 장치만 호출하고 반납 뒤 패킷/풀 변경을 거부한다.</summary>
    private void RequireMeltdownWorld()
    {
        RequireWorldEffectLifetime(); if (_worldMeltdown is null) throw new InvalidOperationException("실제 Meltdown 미설치");
    }
    /// <summary>요청 송신 뒤 같은 필수 공통 명령 부모를 실행한다. 빈 부모를 대신 설치하지 않는다.</summary>
    public void CommandWorldMeltdown(int parent, uint code, Action<int, uint> common) { RequireMeltdownWorld(); _worldMeltdown!.Command(parent, code, common); }
    /// <summary>현재 요청의 검색→실제 배포/로컬 수신→부모 삭제를 실행한다.</summary>
    public void ReceiveWorldMeltdownRequest(ReadOnlySpan<byte> packet) { RequireMeltdownWorld(); _worldMeltdown!.ReceiveRequest(packet); }
    /// <summary>같은 수신 바이트의 세 실제 시각/전역 음향·피해와 다리 경계를 실행한다.</summary>
    public void ReceiveWorldMeltdownEffect(ReadOnlySpan<byte> packet) { RequireMeltdownWorld(); _worldMeltdown!.ReceiveEffect(packet); }
    /// <summary>같은 Host 자식 정리 뒤 이 Session의 장치 참조를 반납한다.</summary>
    private void ReleaseMeltdownWorld() { _worldMeltdown = null; _worldMeltdownState = null; }
}
