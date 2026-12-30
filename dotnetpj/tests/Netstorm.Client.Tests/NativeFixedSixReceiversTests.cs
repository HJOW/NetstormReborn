// 고정 0x40·0x61·0x6d·0x54·0x51·0x6c 여섯 수신의 실제 Session 본체 연결을 검증한다.
using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 NativeFixedSixReceiversTests 형식이 있다.
namespace Netstorm.Client.Tests;

// H-1f1b21b2 여섯 수신의 라우팅과 원문 분기를 검사한다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class NativeFixedSixReceiversTests
{
    /// <summary>게임 전역 상태와 그것을 공유하는 표면 저장소를 만든다.</summary>
    private static (ClientGameplayGlobals Game, RawSurfaceStorage Storage) Scene()
    {
        var game = new ClientGameplayGlobals();
        return (game, new RawSurfaceStorage(OriginalEdition.Patch1078, game.Authority, game.GameAux));
    }

    /// <summary>원본 타입 개수만큼 빈 타입 레코드 목록을 만든다.</summary>
    private static List<OriginalTypeRecord> Types188() => Enumerable.Range(0, OriginalConstructors.TypeCount).Select(_ => new OriginalTypeRecord()).ToList();

    /// <summary>공유 전역 상태와 객체 풀을 쓰는 시험 세션을 만든다.</summary>
    private static HostSession Session(ClientGameplayGlobals game, RawSurfaceStorage storage, int capacity = 256)
    {
        return new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(2), poolCapacity: capacity, sharedGameplay: game, pool: storage.Pool);
    }

    /// <summary>객체 슬롯의 지정 오프셋에 값을 리틀 엔디언으로 width바이트 쓴다.</summary>
    private static void WriteSlot(RawSidPool pool, int sid, int offset, uint value, int width = 4)
    {
        Span<byte> raw = pool.AllocatedBytes(sid);
        // 값의 낮은 바이트부터 width바이트를 차례로 쓴다.
        for (int i = 0; i < width; ++i) raw[offset + i] = (byte)(value >> (i * 8));
    }

    // 0x61 애시드 포획: 소리→분해→가상 삭제 순서다.
    [Fact]
    public void AcidZapRoutesToActualBody()
    {
        var (game, storage) = Scene();
        var session = Session(game, storage);
        try
        {
            using var runtime = HostMissionRuntime.Create(session, storage);
            var types = Types188();
            var calls = new List<string>();
            session.BuildAcidZapWorldDevices(types, new AcidZapState(), new FormPacketHeader(0x61, 1, 11), new AcidZapHooks
            {
                Sound = (x, y, name, repeat) => calls.Add($"sound:{name}"),
                Dissolve = (victim, first, second, direction) => calls.Add($"dissolve:{victim.Value},{first.Value},{second.Value}"),
                Destroy = (victim, flags) => calls.Add($"destroy:{victim.Value},{flags:x}"),
            });
            int victim = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
            int first = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
            int second = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
            WriteSlot(session.Pool, victim, 10, 5); WriteSlot(session.Pool, victim, 14, BitConverter.SingleToUInt32Bits(1.0f)); WriteSlot(session.Pool, victim, 18, BitConverter.SingleToUInt32Bits(2.0f)); WriteSlot(session.Pool, victim, 34, 1);
            WriteSlot(session.Pool, first, 10, 6); WriteSlot(session.Pool, first, 34, 2);
            WriteSlot(session.Pool, second, 10, 7);
            byte[] packet = [1, 0x61, 11, 0, 0, 0, 0, 0, 0, 0, 0];
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), (ushort)victim);
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6, 2), (ushort)first);
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(8, 2), (ushort)second);
            session.ReceiveFixedCarrierPacket(0x0048bfe0, 0, packet);
            Assert.Equal(["sound:dissolve.wav", $"dissolve:{victim},{first},{second}", $"destroy:{victim},{(2u << 16 | 0x400048u):x}"], calls);
        }
        finally { session.ReleasePlayerProcesses(); }
    }

    // 0x54 회수: 미션/소유자/권한 뒤 환불과 가상 삭제다.
    [Fact]
    public void SalvageRoutesToActualBody()
    {
        var (game, storage) = Scene();
        var session = Session(game, storage);
        try
        {
            using var runtime = HostMissionRuntime.Create(session, storage);
            var types = Types188();
            types[164].Cost = 100; types[165].Cost = 100;
            var calls = new List<string>();
            session.BuildSalvageCommandWorldDevices(types,
                new SalvageCommandState { LocalOwner = () => 1, DenySalvage = () => 0, Checking = new RawCheckingFlag(false), Mission = () => true, Boss = () => true, AltarType = () => 164u, DaisType = () => 165u, NuggetType = () => 154u },
                new SalvageCommandHooks
                {
                    DaisAt = sid => { calls.Add($"dais:{sid.Value}"); return new Sid(0); },
                    Tell = text => calls.Add($"tell:{text}"),
                    Assertion = code => calls.Add($"assert:{code}"),
                    Send = (target, packet) => calls.Add($"send:{target}"),
                    Refund = (sid, owner, full) => calls.Add($"refund:{sid.Value},{owner},{full}"),
                    Destroy = (sid, flags) => calls.Add($"destroy:{sid.Value},{flags:x}"),
                });
            int sid = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
            WriteSlot(session.Pool, sid, 10, 70); WriteSlot(session.Pool, sid, 34, 3);
            byte[] packet = [1, 0x54, 8, 0, 0, 0, 0x20, 0];
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), (ushort)sid);
            session.ReceiveFixedConstructionPacket(0x004436f0, 3, packet);
            Assert.Contains($"refund:{sid},3,True", calls); Assert.Contains($"destroy:{sid},200000", calls);
        }
        finally { session.ReleasePlayerProcesses(); }
    }

    // 0x6d 기도: 희망 쓰기→상태·방향→boss 이동 제거·배포→605·4다.
    [Fact]
    public void PriestPrayerRoutesToActualBody()
    {
        var (game, storage) = Scene();
        var session = Session(game, storage);
        try
        {
            using var runtime = HostMissionRuntime.Create(session, storage);
            var types = Enumerable.Range(0, OriginalConstructors.TypeCount).Select(_ => new PriestPrayerType()).ToList();
            var calls = new List<string>();
            session.BuildPriestPrayerWorldDevices(types, new PriestPrayerHooks
            {
                HasEvent = (parent, ev) => false, Direction = parent => 0, MovementType = type => 1,
                Movement = (parent, type, flags, remove) => { calls.Add($"move:{parent}"); return 0; },
                Request = (target, packet) => calls.Add("request"),
                Broadcast = packet => calls.Add("broadcast"),
                ReserveShared = () => true, AddShared = (parent, ev, payload) => calls.Add($"shared:{parent}"),
                Ritual = (parent, kind) => calls.Add($"ritual:{parent},{kind}"),
                Immobile = parent => false, ContainedType = (a, b, c, d) => 0u,
                Discard = parent => calls.Add("discard"), Create = (a, b, c, d, e, f) => calls.Add("create"),
                SetFrame = (a, b, c) => calls.Add("frame"), Panic = parent => calls.Add("panic"),
                Parent = (parent, code, parameter) => 0,
            });
            int parent = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
            WriteSlot(session.Pool, parent, 10, 158); WriteSlot(session.Pool, parent, 11, 0);
            byte[] packet = [1, 0x6d, 8, 0, 0, 0, 5, 0];
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), (ushort)parent);
            session.ReceiveFixedCarrierPacket(0x00493f80, 0, packet);
            Assert.Contains("broadcast", calls); Assert.Contains($"ritual:{parent},4", calls);
        }
        finally { session.ReleasePlayerProcesses(); }
    }

    // 0x40 이동: 실제 분기와 현재 읽기 순서다.
    [Fact]
    public void CarrierMoveRoutesToActualBody()
    {
        var (game, storage) = Scene();
        var session = Session(game, storage);
        try
        {
            using var runtime = HostMissionRuntime.Create(session, storage);
            var types = Types188();
            types[9].Flags2 = 0x30000u;
            var calls = new List<string>();
            session.BuildCarrierMoveWorldDevices(types, new CarrierMoveState(), new CarrierMoveHooks
            {
                Selected = () => new Sid(0), Select = (a, b, c) => calls.Add("select"),
                Assertion = code => calls.Add($"assert:{code}"), Connected = (a, b) => true,
                Movement = type => 1, Path = (sid, type) => null, Send = (target, packet) => calls.Add("send"),
                Regular = (sid, ev) => false, Candidate = (sid, point) => (new Sid(0), false),
                ReturnPlace = point => new Sid(0), Target = (a, b) => calls.Add("target"),
                GenusAt = (point, genus) => new Sid(0), Geyser = (a, b) => null,
                AltarAllowed = (a, b) => false, Sacrifice = (a, b) => calls.Add("sacrifice"),
                Start = request => { calls.Add($"start:{request.Parent}"); return null; },
            });
            int parent = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
            WriteSlot(session.Pool, parent, 10, 9); WriteSlot(session.Pool, parent, 11, 0); WriteSlot(session.Pool, parent, 34, 7);
            WriteSlot(session.Pool, parent, 14, BitConverter.SingleToUInt32Bits(10.0f)); WriteSlot(session.Pool, parent, 18, BitConverter.SingleToUInt32Bits(20.0f));
            byte[] packet = new byte[18];
            packet[0] = 1; packet[1] = 0x40; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), 18);
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), (ushort)parent);
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(6, 4), BitConverter.SingleToUInt32Bits(30.0f));
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(10, 4), BitConverter.SingleToUInt32Bits(40.0f));
            session.ReceiveFixedCarrierPacket(0x00428570, 7, packet);
            Assert.Contains($"start:{parent}", calls);
        }
        finally { session.ReleasePlayerProcesses(); }
    }

    // 0x51 상승: 존재하지 않는 섬은 로그만 남긴다.
    [Fact]
    public void VortexDepartureRoutesToActualBody()
    {
        var (game, storage) = Scene();
        var session = Session(game, storage);
        try
        {
            using var runtime = HostMissionRuntime.Create(session, storage);
            var types = Types188();
            var islands = session.BuildIslands(new IslandRuntimeHooks { SetResidenceOwner = (_, _) => { }, Assertion = _ => { } });
            var calls = new List<string>();
            session.BuildVortexDepartureWorldDevices(types, islands, new VortexDepartureHooks
            {
                Assertion = (expression, file, line) => calls.Add($"assert:{expression}"),
                State = (sid, state) => calls.Add($"state:{sid.Value}"), ReadTerritory = (owner, records) => { },
                WriteTerritory = (owner, records) => { }, RefreshProduction = () => calls.Add("refresh"),
                Snapshot = () => calls.Add("snapshot"), Owner = (sid, owner) => calls.Add($"owner:{sid.Value}"),
                Destroy = (sid, flags) => calls.Add($"destroy:{sid.Value}"), IslandNumber = (x, y) => 0,
                OwnedIslands = owner => 1, RequestEdit = () => calls.Add("edit"), Log = text => calls.Add($"log:{text.Trim()}"),
                SendExcept = (sender, packet) => calls.Add("sendExcept"), Regular = sid => calls.Add($"regular:{sid.Value}"),
                WarnAscend = owner => calls.Add($"warn:{owner}"), Sound = name => calls.Add($"sound:{name}"),
                Candidate = (sid, island, owner) => false,
            });
            byte[] packet = [1, 0x51, 8, 0, 99, 10, 0, 0];
            session.ReceiveFixedConstructionPacket(0x004dc050, 0, packet);
            Assert.Contains($"log:Can't ascend island 99", calls);
        }
        finally { session.ReleasePlayerProcesses(); }
    }

    // 0x6c 송금: 로컬/원격 가산과 안내·중계 순서다.
    [Fact]
    public void MoneyNoticeRoutesToActualBody()
    {
        var (game, storage) = Scene();
        game.Authority.Server = false;
        var session = Session(game, storage);
        try
        {
            using var runtime = HostMissionRuntime.Create(session, storage);
            var calls = new List<string>();
            session.BuildMoneyNoticeWorldDevices(
                (message, player, value) => calls.Add($"notice:{message},{player},{value}"),
                packet => calls.Add($"broadcast:{packet.Length}"),
                (type, player, x, y, argument, direction) => calls.Add("shortfall"),
                (owner, amount) => calls.Add($"addOwner:{owner},{amount}"),
                amount => calls.Add($"addLocal:{amount}"));
            byte[] packet = new byte[11];
            packet[0] = 1; packet[1] = 0x6c; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), 11);
            packet[4] = 1; packet[5] = 2; packet[6] = 0;
            BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(7, 4), 500);
            session.ReceiveFixedConstructionPacket(0x004d56f0, 0, packet);
            Assert.Contains("addOwner:2,-500", calls); Assert.Contains("addLocal:500", calls); Assert.Contains("notice:4,2,500", calls);
            Assert.DoesNotContain(calls, call => call.StartsWith("broadcast"));
        }
        finally { session.ReleasePlayerProcesses(); }
    }
}
