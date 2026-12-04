using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 writer·같은 Pool·현재 종속과 공간 후처리 순서를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>월드 동기화의 대상·두 서버 순회·재진입과 실패 시 실제 전역을 검증한다.</summary>
public sealed class PeerWorldSyncTests
{
    /// <summary>원문 물리 입력과 실제 전송기를 소유하는 독립 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 PATCH 슬롯 표다.</summary>
        internal readonly RawSidPool Pool = new(24000, false);
        /// <summary>현재 TYPE 플래그를 같은 칸에서 변경하는 표다.</summary>
        internal readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>실제 공통 버퍼와 동기화 전역이다.</summary>
        internal readonly RawSquidTransmissionState State = new() { Compress = 0 };
        /// <summary>실제 대상별 송신이 관측한 번호/대상 순서다.</summary>
        internal readonly List<(int Sid, int Target)> Sent = [];
        /// <summary>실제 ProcessForm writer의 원문 인자다.</summary>
        internal readonly List<uint> Arguments = [];
        /// <summary>송신 효과 안에서 바꿀 수 있는 입력 장치다.</summary>
        internal Action<int>? OnSend;
        /// <summary>현재 공유 Regular TYPE의 전체 DWORD다.</summary>
        internal uint Shared = 4;
        /// <summary>후보별 현재 TYPE 조회 횟수다.</summary>
        internal int SharedReads;
        /// <summary>빈 송신으로 바꾸지 않은 실제35BYTE/Form writer다.</summary>
        internal readonly RawSquidTransmission Writer;
        /// <summary>같은 writer의 실제 송신 위치에서만 관측·재진입을 실행한다.</summary>
        internal Scene()
        {
            Writer = new(Pool, State, new()
            {
                Connected = _ => true,
                SendMutable = (target, packet) =>
                {
                    Assert.Same(State.Buffer, packet); int sid = BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(4));
                    Sent.Add((sid, target)); OnSend?.Invoke(sid);
                },
                ProcessPacket = (sid, packet, argument) =>
                {
                    Arguments.Add(argument); packet[1] = 0x7e;
                    BinaryPrimitives.WriteUInt16LittleEndian(packet[2..], 8); BinaryPrimitives.WriteUInt16LittleEndian(packet[4..], (ushort)sid); return 8;
                },
            });
        }
        /// <summary>미리 정한 슬롯의 입력만 쓰며 free/TYPE 관문은 제품 본체가 판정한다.</summary>
        internal void Mark(int sid, byte type, bool surface = false)
        {
            Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); raw[10] = type; raw[34] = 2;
            BinaryPrimitives.WriteUInt32LittleEndian(raw, type < 70 ? 0x512098u : 0x501dd0u);
            if (type < Types.Length && surface) Types[type].Flags1 |= 0x800;
        }
        /// <summary>현재 child/sibling 링크의 한 WORD만 변경한다.</summary>
        internal void Link(int sid, int offset, ushort target) => BinaryPrimitives.WriteUInt16LittleEndian(Pool.RawSlot(sid).Slice(offset, 2), target);
        /// <summary>매 후보의 실제 현재 TYPE를 읽고 선택된 공간 효과만 연결한다.</summary>
        internal RawPeerWorldSync Sync(Action<int, uint>? unpop = null, Action<int, uint>? repop = null) => new(Pool, Types, State, Writer,
            new() { SharedRegularType = () => { SharedReads++; return Shared; }, Unpop = unpop, Repop = repop });
    }

    /// <summary>지형 우선·포함 서버 양끝·서버 Form/공유 Regular 종속과 제외 조건을 실제 writer로 검사한다.</summary>
    [Fact]
    public void SurfacePassPrecedesOtherServersAndCurrentChildren()
    {
        var s = new Scene(); s.Mark(15000, 70); s.Mark(15001, 71, true); s.Mark(23000, 72, true); s.Mark(23001, 73); s.Mark(14999, 74);
        s.Mark(15002, 4); s.Mark(7, 4); s.Mark(8, 3); s.Mark(9, 74); s.Mark(4, 3);
        s.Pool.RawSlot(15002)[11] |= 1; s.Pool.RawSlot(7)[11] |= 1;
        s.Link(15001, 6, 15002); s.Link(15002, 6, 7); s.Link(7, 4, 8); s.Link(8, 4, 9); s.Link(9, 4, 4);
        s.Sync().Synchronize(3);
        Assert.Equal(new[] { (15001, 3), (15002, 3), (7, 3), (23000, 3), (15000, 3) }, s.Sent);
        Assert.Equal(new uint[] { 1, 1 }, s.Arguments); Assert.Equal(2, s.SharedReads);
        Assert.Equal(0u, s.State.ClientSidAllowed); Assert.Equal(0u, s.State.SameOwnerEnabled); Assert.Equal(0xffffff9du, s.State.LastOwner); Assert.Equal(3u, s.State.SyncTarget);
    }
    /// <summary>송신이 바꾼 첫 child·후행 sibling·현재 대상/공유 TYPE를 각 원문 위치에서 다시 읽는다.</summary>
    [Fact]
    public void RequeriesTargetLinksAndSharedTypeAfterSend()
    {
        var s = new Scene(); s.Mark(15000, 70); s.Mark(7, 4); s.Mark(9, 4); s.Mark(8, 3); s.Link(15000, 6, 7);
        s.OnSend = sid =>
        {
            if (sid == 15000) { s.Link(sid, 6, 9); s.State.SyncTarget = 0xfffffffe; }
            if (sid == 9) { s.Link(sid, 4, 8); s.Shared = 3; }
        };
        s.Sync().Synchronize(3);
        Assert.Equal(new[] { (15000, 3), (9, -2), (8, -2) }, s.Sent); Assert.Equal(2, s.SharedReads); Assert.Equal(0xfffffffeu, s.State.SyncTarget);
    }
    /// <summary>서버 종속의 전송이 새로 연결한 자식도 현재 목록에서 재귀 처리한다.</summary>
    [Fact]
    public void ServerChildRequeriesItsChildAfterActualWriter()
    {
        var s = new Scene(); s.Mark(15000, 70); s.Mark(15001, 4); s.Mark(7, 4); s.Link(15000, 6, 15001);
        s.OnSend = sid => { if (sid == 15001) s.Link(sid, 6, 7); };
        s.Sync().Synchronize(2); Assert.Equal(new[] { (15000, 2), (15001, 2), (7, 2) }, s.Sent);
    }
    /// <summary>실제 송신/두 공간 효과에서 중단하면 앞선 전역·효과를 되돌리거나 끝의 허용0을 합성하지 않는다.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void FailurePreservesTransmissionOrWalkerPrefix(int selected)
    {
        var s = new Scene(); var calls = new List<string>();
        if (selected == 0) { s.Mark(15000, 70); s.OnSend = _ => throw new IOException("송신 중단"); }
        else { s.Mark(5, 70); s.Types[70].Flags2 = 0x10000; }
        var sync = s.Sync((sid, flags) => { Assert.Equal(0u, flags); calls.Add("unpop"); if (selected == 1) throw new IOException("공간 해제 중단"); },
            (sid, flags) => { Assert.Equal(0u, flags); calls.Add("repop"); throw new IOException("재등록 중단"); });
        Assert.Throws<IOException>(() => sync.Synchronize(7)); Assert.Equal(1u, s.State.ClientSidAllowed); Assert.Equal(selected == 0 ? 1u : 0u, s.State.SameOwnerEnabled); Assert.Equal(7u, s.State.SyncTarget);
        Assert.Equal(selected == 0 ? Array.Empty<string>() : selected == 1 ? new[] { "unpop" } : new[] { "unpop", "repop" }, calls);
    }
    /// <summary>두 공간 효과 사이 TYPE가 바뀌어도 repop하며 두 효과 뒤 다음 현재 free 상태를 읽는다.</summary>
    [Fact]
    public void WalkerRechecksNextSlotAfterBothSpatialEffects()
    {
        var s = new Scene(); s.Mark(5, 70); s.Mark(6, 70); s.Types[70].Flags2 = 0x10000; var calls = new List<string>();
        s.Sync((sid, flags) =>
        {
            Assert.Equal(0u, s.State.SameOwnerEnabled); Assert.Equal(1u, s.State.ClientSidAllowed); calls.Add("u" + sid);
            if (sid == 5) { s.Pool.RawSlot(5)[10] = 71; s.Pool.RawSlot(6)[11] |= 1; s.Mark(7, 70); }
        }, (sid, flags) => { calls.Add("r" + sid); if (sid == 5) { s.Pool.RawSlot(7)[11] |= 1; s.Mark(8, 70); } }).Synchronize(2);
        Assert.Equal(new[] { "u5", "r5", "u8", "r8" }, calls); Assert.Equal(0u, s.State.ClientSidAllowed);
    }
    /// <summary>현재 TYPE 물리 실패의 선행 허용/모드 쓰기를 서버·walker 단계별로 보존한다.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InvalidCurrentTypePreservesPhasePrefix(bool server)
    {
        var s = new Scene(); s.Mark(server ? 15000 : 5, 250);
        Assert.Throws<ArgumentOutOfRangeException>(() => s.Sync().Synchronize(6)); Assert.Equal(1u, s.State.ClientSidAllowed); Assert.Equal(server ? 1u : 0u, s.State.SameOwnerEnabled);
    }
    /// <summary>현재 전체 공유 TYPE는 BYTE로 잘리지 않으며 선택된 누락 장치만 실패한다.</summary>
    [Fact]
    public void SharedTypeKeepsDwordAndRequiresOnlySelectedDevice()
    {
        var s = new Scene(); s.Mark(15000, 70); s.Mark(7, 4); s.Link(15000, 6, 7); s.Shared = 260;
        s.Sync().Synchronize(2); Assert.Single(s.Sent);
        Assert.Throws<InvalidOperationException>(() => new RawPeerWorldSync(s.Pool, s.Types, s.State, s.Writer, new()).Synchronize(2)); Assert.Equal(1u, s.State.SameOwnerEnabled);
    }
    /// <summary>CD의 별도 SID 경계를 PATCH 부모로 해석하지 않는다.</summary>
    [Fact]
    public void RejectsCdBeforeStateWrites()
    {
        var s = new Scene(); var cd = new RawSidPool(24000, edition: OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawPeerWorldSync(cd, s.Types, s.State, s.Writer, new())); Assert.Equal(0u, s.State.ClientSidAllowed);
    }
    /// <summary>실제 SurfaceWorld가 같은 장기 Native writer/전체 예약을 사용하고 성공·실패 접두를 노출한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ActualWorldUsesLongNativeTransmissionAndCurrentTarget(bool fail)
    {
        var types = Enumerable.Range(0, 188).Select(index => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(index), FootX = 1, FootY = 1 }).ToArray();
        var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, types, Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(), Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray());
        storage.Authority().Server = true; storage.GameAux().SquidTransmission.Compress = 0; int sends = 0;
        storage.BindTransmissionDevices(new()
        {
            Broadcast = _ => throw new IOException("미선택 방송"), Connected = target => { Assert.Equal(-2, target); return true; },
            Send = (target, packet) => { sends++; Assert.Equal(-2, target); Assert.Same(storage.GameAux().SquidTransmission.Buffer, packet); Assert.Equal(2048, packet.Length); Assert.Equal(15000, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(4))); if (fail) throw new IOException("실제 송신 중단"); },
        });
        using var world = new RawSurfaceWorld(OriginalEdition.Patch1078, storage.Types, 97, storage); Assert.Equal(15000, world.Create(74));
        if (fail) Assert.Throws<IOException>(() => world.SynchronizePeer(0xfffffffe)); else world.SynchronizePeer(0xfffffffe);
        Assert.Equal(1, sends); Assert.Equal(fail ? 1u : 0u, storage.GameAux().SquidTransmission.ClientSidAllowed); Assert.Equal(fail ? 1u : 0u, storage.GameAux().SquidTransmission.SameOwnerEnabled);
        Assert.Equal(0xfffffffeu, storage.GameAux().SquidTransmission.SyncTarget);
    }
}
