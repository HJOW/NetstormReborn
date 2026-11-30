using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 활성화 수신을 실제 로딩 비용/SP·정기 예약·현재 소유자와 같은 Native 장치로 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 여섯 준비 이전의 공통 주문 활성화 계약을 창 없이 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 실제 생성자 표에서 부모를 만들고 소유자/좌표만 검사 입력으로 지정한다.</summary>
    private static int ActivationParent(BombStrikeContext scene, uint table, byte owner = 1)
    {
        int type = Enumerable.Range(70, scene.Types.Count - 70).First(kind => OriginalConstructors.Recipe(scene.Types[kind].ConstructorAddress)?.Vtable == table);
        int parent = scene.Session.BuildPlayerWorldHooks().Create!((uint)type, 2); scene.Session.Pool.AllocatedBytes(parent)[34] = owner; LightningPosition(scene.Session, parent, 50, 60); return parent;
    }
    /// <summary>실제5c 수신의6BYTE와 부모 낮은WORD를 구성한다.</summary>
    private static byte[] ActivationPacket(int parent) { byte[] packet = [1, 0x5c, 6, 0, 0, 0]; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent); return packet; }
    /// <summary>준비는 Player/풀/난수/Kernel을 보존하고 실제 반납 뒤 수신/조회는 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombActivationPreparationDoesNotInitializeOrCast()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldBombActivation); PrepareBombTargets(scene);
        byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int count = session.Kernel.Size(); double now = session.ProcessTime.Value; session.BuildBombActivationWorldDevices();
        Assert.Same(session.Pool, session.WorldBombActivation.Pool); Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(count, session.Kernel.Size()); Assert.Equal(now, session.ProcessTime.Value); Assert.Throws<InvalidOperationException>(session.BuildBombActivationWorldDevices);
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldBombActivation); Assert.Throws<ObjectDisposedException>(() => session.ReceiveWorldBombActivation([]));
    }
    /// <summary>열여섯 실제 가상 표는 같은 부모의 실제 Form/Kernel 정기를 현재 시각에 부착한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(0x503188u)] [InlineData(0x5026a0u)] [InlineData(0x502778u)] [InlineData(0x502840u)]
    [InlineData(0x502908u)] [InlineData(0x502b70u)] [InlineData(0x5029d0u)] [InlineData(0x502aa8u)]
    [InlineData(0x5030c0u)] [InlineData(0x502448u)] [InlineData(0x502370u)] [InlineData(0x502510u)]
    [InlineData(0x502ff8u)] [InlineData(0x5025d8u)] [InlineData(0x502e68u)] [InlineData(0x502f30u)]
    public void NativeBombActivationAttachesActualRegularForAllConnectedTables(uint table)
    {
        using var scene = new BombStrikeContext(); PrepareBombTargets(scene); HostSession session = scene.Session; session.BuildBombActivationWorldDevices(); int parent = ActivationParent(scene, table); session.Sp.Set(1, BitConverter.SingleToUInt32Bits(5000)); session.ProcessTime.Value = 17.25; int baseline = session.Kernel.Size();
        session.ReceiveWorldBombActivation(ActivationPacket(parent)); RegularProcess process = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(parent, 0)); Assert.Equal(parent, process.Parent()); Assert.Equal(.1f, process.Payload()); Assert.Equal(0u, process.Count()); Assert.Equal(17.25, process.Time()); Assert.Equal(baseline + 1, session.Kernel.Size()); Assert.Same(process, session.PlayerProcesses.FromForm(process.Form())); Assert.Same(process, session.Kernel.Get(session.Kernel.Find(process))); Assert.Equal(5000f, BitConverter.UInt32BitsToSingle(session.Sp.Get(1)));
        int form = process.Form(); Assert.Equal(61, session.Pool.Slot(form)[10]); session.PlayerProcesses.Kill(process, 0); Assert.Equal(baseline, session.Kernel.Size()); Assert.Null(session.PlayerProcesses.FromForm(form)); Assert.NotEqual(0, session.Pool.Slot(form)[11] & 3); session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldBombActivation);
    }
    /// <summary>수신마다 현재 로컬owner 전체DWORD와 실제 비용/SP를 읽고 중복 요청도 원문대로 각각 예약한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombActivationChargesRemoteOwnerAndUsesCurrentFullLocalOwner()
    {
        using var scene = new BombStrikeContext(); PrepareBombTargets(scene); HostSession session = scene.Session; session.BuildBombActivationWorldDevices(); int parent = ActivationParent(scene, 0x502370, 2), type = session.Pool.Slot(parent)[10]; scene.Types[type].Cost = 37.75f; session.Sp.Set(2, BitConverter.SingleToUInt32Bits(1000)); int baseline = session.Kernel.Size();
        session.ReceiveWorldBombActivation(ActivationPacket(parent)); Assert.Equal(963f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Equal(baseline + 1, session.Kernel.Size());
        session.MissionPlayer.BattleOwner = 2; session.ReceiveWorldBombActivation(ActivationPacket(parent)); Assert.Equal(963f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Equal(baseline + 2, session.Kernel.Size());
        session.MissionPlayer.BattleOwner = 0x1000002; scene.Types[type].Cost = 12; session.ReceiveWorldBombActivation(ActivationPacket(parent)); Assert.Equal(951f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Equal(baseline + 3, session.Kernel.Size()); session.MissionPlayer.BattleOwner = 1;
    }
    /// <summary>원격의 실제 비용 차감 뒤 현재 genus 진단이 중단하면 예약은 아직 생기지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombActivationKeepsCostPrefixWhenActualGenusDiagnosticFails()
    {
        using var scene = new BombStrikeContext(); PrepareBombTargets(scene); HostSession session = scene.Session; session.BuildBombActivationWorldDevices(); int parent = ActivationParent(scene, 0x502370, 2), type = session.Pool.Slot(parent)[10]; scene.Types[type].Cost = 41; scene.Types[type].Flags2 &= ~0x100u; session.Sp.Set(2, BitConverter.SingleToUInt32Bits(1000)); int baseline = session.Kernel.Size();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ReceiveWorldBombActivation(ActivationPacket(parent))); Assert.Contains("206", error.Message); Assert.Equal(959f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Equal(baseline, session.Kernel.Size()); Assert.Null(session.PlayerProcesses.FindEvent(parent, 0));
        scene.Types[type].Flags2 |= 0x100; session.ReceiveWorldBombActivation(ActivationPacket(parent)); Assert.Equal(918f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 0));
    }
    /// <summary>free/dead 조기 반환은 미연결 VT보다 앞서고 살아 있는 미연결 부모와 짧은 패킷은 거부한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData((byte)1)] [InlineData((byte)2)] [InlineData((byte)3)]
    public void NativeBombActivationPreservesDeadAndFreeEarlyReturn(byte state)
    {
        using var scene = new BombStrikeContext(); PrepareBombTargets(scene); HostSession session = scene.Session; session.BuildBombActivationWorldDevices(); int parent = ActivationParent(scene, 0x502370, 2); Span<byte> raw = session.Pool.AllocatedBytes(parent); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x12345678); raw[11] = state; int baseline = session.Kernel.Size(); uint random = session.Game.State();
        session.ReceiveWorldBombActivation(ActivationPacket(parent)); Assert.Equal(baseline, session.Kernel.Size()); Assert.Equal(random, session.Game.State()); raw[11] = 4; Assert.Throws<InvalidOperationException>(() => session.ReceiveWorldBombActivation(ActivationPacket(parent))); Assert.Throws<ArgumentException>(() => session.ReceiveWorldBombActivation([1, 0x5c, 6, 0])); BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(parent), 0x502370);
    }
}
