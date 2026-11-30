using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// Meltdown을 실제 Native 피해·anim/지면·다리와 같은 Source 양끝에 결합해 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>창 없이 실제 장치를 사용하는 준비/수신·전송/반납 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 실제 후단을 준비하며 음향을 관측할 때에도 같은 전역 재생을 실행한다.</summary>
    private static void PrepareMeltdown(BombStrikeContext scene, List<string>? sounds = null)
    {
        PrepareBombTargets(scene); scene.Session.BuildMeltdownWorldDevices(name => { sounds?.Add(name); scene.Audio.PlayGlobal(name); });
    }
    /// <summary>원문 전체220BYTE의 의미 있는 필드와 낮은WORD 대상을 작성하고 나머지ff를 보존한다.</summary>
    private static byte[] MeltdownEffect(int parent, uint owner, params int[] targets)
    {
        byte[] packet = Enumerable.Repeat((byte)255, 220).ToArray(); packet[0] = 1; packet[1] = 0x75; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), 4);
        BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(4), 50); BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(8), 60); packet[12] = 4; packet[13] = (byte)owner; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(14), (ushort)parent); BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(16), targets.Length);
        // 실제 수신자는 대상 수마다 같은 낮은WORD를 읽는다.
        for (int index = 0; index < targets.Length; index++) BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(20 + index * 2), (ushort)targets[index]);
        return packet;
    }
    /// <summary>원문6BYTE 요청에 현재 부모의 낮은WORD를 기록한다.</summary>
    private static byte[] MeltdownRequest(int parent) { byte[] packet = [1, 0x76, 6, 0, 0, 0]; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent); return packet; }
    /// <summary>실제 같은 연결표/Player를 사용하고 송신 결과만 관측하는 Editor 두 끝을 연다.</summary>
    private static EditorLocalTransport MeltdownSource(HostSession session, List<byte[]> sent)
    {
        session.Gameplay.Authority.Server = true;
        var source = new EditorLocalTransport(session.PlayerRecords, () => session.Gameplay.Authority.Server, new()
        {
            Now = () => 100, Record = (_, _, _) => { }, Terminate = _ => throw new IOException("Meltdown 검사 예상 밖 종료"), Close = _ => { }, Release = _ => { },
            Players = () => session.PlayerRecords, Sent = (_, packet, length) => sent.Add(packet.Span[..length].ToArray()),
        }, session.Connections.Registry);
        session.Connections.PacketSources.Publish(source); source.Open(6799); Assert.Equal(0, source.Poll()); source.AssignConnection(-1, 2); return source;
    }
    /// <summary>조립은 현재 소유자/풀/난수/Kernel을 보존하고 실제 권한/전체 로컬owner를 매번 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeMeltdownPreparationKeepsCurrentOwnersAndRejectsRetiredWorld()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldMeltdown); PrepareBombTargets(scene);
        uint random = session.Game.State(), free = session.Pool.FreeCount; int count = session.Kernel.Size(); byte[] players = session.PlayerRecords.ToArray(); scene.Audio.BindMeltdownWorld(session);
        Assert.Same(session.Pool, session.WorldMeltdown.Pool); Assert.Same(session.Alliances, session.WorldMeltdownState.Alliances); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(count, session.Kernel.Size()); Assert.Equal(players, session.PlayerRecords); Assert.Throws<InvalidOperationException>(() => scene.Audio.BindMeltdownWorld(session));
        session.Gameplay.Authority.Boss = false; session.MissionPlayer.BattleOwner = 0x1000001; Assert.Equal(0u, session.WorldMeltdownState.Boss!()); Assert.Equal(0x1000001u, session.WorldMeltdownState.LocalOwner!());
        session.MissionPlayer.BattleOwner = 1; session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldMeltdown); Assert.Throws<ObjectDisposedException>(() => session.ReceiveWorldMeltdownEffect([]));
    }
    /// <summary>세 실제anim과 전역음 뒤 현재 동맹에 따라100피해/지면 효과를 실행한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeMeltdownEffectUsesActualAnimationsSoundDamageAndGround()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); var sounds = new List<string>(); PrepareMeltdown(scene, sounds); HostSession session = scene.Session; var (target, qa) = StrikeActors(scene); int parent = GeneralTarget(session, 180, 10000); session.WorldGlobals.MissionPost = true; session.Alliances[10] = 1;
        uint made = session.TotalMade.GlobalCounts[160]; session.ReceiveWorldMeltdownEffect(MeltdownEffect(parent, 1, target)); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Equal(made + 3, session.TotalMade.GlobalCounts[160]); Assert.Equal(new[] { "whirligigFire-1000.wav" }, sounds);
        var animations = Enumerable.Range(1, session.Pool.Capacity - 1).Where(sid => session.Pool.Slot(sid)[10] == 160 && (session.Pool.Slot(sid)[11] & 3) == 0).ToArray(); Assert.Equal(3, animations.Length);
        Assert.Equal(new[] { (45.5f, 55.5f), (49.5f, 63.5f), (53.5f, 59.5f) }, animations.Select(sid => (BitConverter.ToSingle(session.Pool.Slot(sid)[14..18]), BitConverter.ToSingle(session.Pool.Slot(sid)[18..22]))).OrderBy(point => point.Item1));
        Assert.All(animations, sid => Assert.Equal(BitConverter.UInt32BitsToSingle(0x3d23d70a), Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(sid, 1)).Payload()));
        session.Alliances[10] = 0; session.ReceiveWorldMeltdownEffect(MeltdownEffect(parent, 1, target)); Assert.Equal(9900, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Equal(made + 7, session.TotalMade.GlobalCounts[160]); Assert.Equal(2, sounds.Count);
    }
    /// <summary>실제 로그인 억제는 시각만 보류하며 같은 원문 피해/음향은 보존한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeMeltdownEffectUsesCurrentSuppressionAndSkipsDeadTarget()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); var sounds = new List<string>(); PrepareMeltdown(scene, sounds); HostSession session = scene.Session; var (target, qa) = StrikeActors(scene); int parent = GeneralTarget(session, 180, 10000); session.WorldGlobals.MissionPost = true; session.Alliances[10] = 0; session.WorldLoginEnd.Value = 17;
        uint made = session.TotalMade.GlobalCounts[160]; session.ReceiveWorldMeltdownEffect(MeltdownEffect(parent, 1, target)); Assert.Equal(made, session.TotalMade.GlobalCounts[160]); Assert.Equal(9900, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Single(sounds);
        session.Pool.AllocatedBytes(target)[11] |= 2; session.ReceiveWorldMeltdownEffect(MeltdownEffect(parent, 1, target)); Assert.Equal(9900, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Equal(made, session.TotalMade.GlobalCounts[160]); Assert.Equal(2, sounds.Count);
    }
    /// <summary>반경 안 다리는 같은 실제 가상 삭제/수명 장치로 제거한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeMeltdownEffectDeletesActualBridgeAndRestoresDepth()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); PrepareMeltdown(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = GeneralTarget(session, 180, 10000), target = session.BuildPlayerWorldHooks().Create!(82, 2); LightningPosition(session, target, 50, 60); session.WorldGlobals.Editor = 1;
        session.ReceiveWorldMeltdownEffect(MeltdownEffect(parent, 1, target)); Assert.NotEqual(0, session.Pool.Slot(target)[11] & 3); Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PreDepth); Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PostDepth);
    }
    /// <summary>반경 경계에서 현재 boss0은 끝 칸을 읽지 않고 boss1은 실제 변환을 선택한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeMeltdownBridgeEdgeReadsCurrentAuthority()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); PrepareMeltdown(scene); HostSession session = scene.Session; int parent = GeneralTarget(session, 180, 10000), target = session.BuildPlayerWorldHooks().Create!(82, 2); LightningPosition(session, target, 70, 60); BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(target)[36..], uint.MaxValue); session.Gameplay.Authority.Boss = false;
        session.WorldMeltdown.Apply(50, 60, 4, 1, target, parent); Assert.Equal(uint.MaxValue, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(target)[36..])); session.Gameplay.Authority.Boss = true; Assert.Throws<ArgumentOutOfRangeException>(() => session.WorldMeltdown.Apply(50, 60, 4, 1, target, parent));
    }
    /// <summary>현재9번 실제 Source로 요청을 보내고 공통 부모는 송신 뒤 실행한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeMeltdownCommandUsesActualSourceAndPreservesCommonOrder()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); PrepareMeltdown(scene); HostSession session = scene.Session; var sent = new List<byte[]>(); using var source = MeltdownSource(session, sent); int parent = GeneralTarget(session, 180, 10000), common = 0; sent.Clear();
        bool fail = true; var failure = new IOException("실제 요청 observer 중단"); source.Dispatch.ObservePacket(0x76, (_, _) => { if (fail) throw failure; }); Assert.Same(failure, Assert.Throws<IOException>(() => session.CommandWorldMeltdown(parent, 0x830000f8, (_, _) => common++))); Assert.Empty(sent); Assert.Equal(0, common); fail = false;
        session.CommandWorldMeltdown(parent, 0x830000f8, (sid, code) => { Assert.Equal(parent, sid); Assert.Equal(0x830000f8u, code); Assert.Equal(MeltdownRequest(parent), Assert.Single(sent)); common++; }); Assert.Equal(1, common);
        session.CommandWorldMeltdown(parent, 0x020000f8, (_, _) => common++); Assert.Single(sent); Assert.Equal(2, common);
        source.CloseOwnedConnections(); source.CloseListener(); session.CommandWorldMeltdown(parent, 0x030000f8, (_, _) => common++); Assert.Single(sent); Assert.Equal(3, common);
    }
    /// <summary>실제 요청은 같은 해시 검색/로컬 효과 뒤 부모를 삭제하고 dead 요청은 무효과다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeMeltdownRequestUsesActualFindLocalEffectAndParentDeletion()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); var sounds = new List<string>(); PrepareMeltdown(scene, sounds); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); var (target, qa) = StrikeActors(scene); int parent = GeneralTarget(session, 180, 10000); LightningPosition(session, parent, 50, 60); session.WorldGlobals.MissionPost = true; session.WorldGlobals.Editor = 1; session.Alliances[10] = 0;
        var list = new BombTargetList(new uint[100], 100); OriginalTypeRecord type = scene.Types[session.Pool.Slot(parent)[10]]; session.WorldMeltdown.Find((float)(50.0 - type.FootX * .5), (float)(60.0 - type.FootY * .5), 4, list); Assert.Contains((uint)target, list.Storage.Span[..list.Count].ToArray());
        session.ReceiveWorldMeltdownRequest(MeltdownRequest(parent)); Assert.Equal(9900, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3); Assert.Single(sounds);
        uint free = session.Pool.FreeCount; session.ReceiveWorldMeltdownRequest(MeltdownRequest(parent)); Assert.Equal(free, session.Pool.FreeCount); Assert.Single(sounds);
    }
    /// <summary>활성 실제 peer가 있을 때만 송신 observer가220BYTE의 선언 길이를 확정한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeMeltdownRequestBroadcastUsesMutableActualSourceObserver()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); PrepareMeltdown(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); var sent = new List<byte[]>(); using var source = MeltdownSource(session, sent); int observers = 0; source.Dispatch.ObservePacket(0x75, (packet, writing) => { Assert.Equal(220, packet.Length); Assert.Equal(255, packet.Span[219]); observers++; RawMeltdown.FinalizePacket(packet.Span, writing != 0); }); session.PlayerRecords[2 * 180 + 0x50] |= 1;
        int parent = GeneralTarget(session, 180, 10000); LightningPosition(session, parent, 50, 60); session.WorldGlobals.Editor = 1; sent.Clear(); session.ReceiveWorldMeltdownRequest(MeltdownRequest(parent)); byte[] effect = Assert.Single(sent, packet => packet[1] == 0x75); Assert.Equal(1, observers); Assert.Equal(effect.Length, BinaryPrimitives.ReadUInt16LittleEndian(effect.AsSpan(2))); Assert.Equal((BinaryPrimitives.ReadUInt16LittleEndian(effect.AsSpan(16)) + 10) * 2, effect.Length); source.CloseOwnedConnections(); source.CloseListener();
    }
}
