using System.Buffers.Binary;
using Netstorm.Core.Original;
using static Netstorm.Core.Tests.RawPathProcessTests;

// 원문 금융 관측의 본문과 CPP 취소 finder/삭제의 현재 경계를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>환불/취소 패킷 폭과 모든 matching 예측 객체의 삭제 순서를 확인한다.</summary>
public sealed class RawConstructionFailurePacketTests
{
    /// <summary>기존532개 금융 입력에서 실제 환불/거부가 만든 통지 본문을 원문 관측과 비교한다.</summary>
    [Fact]
    public void WritersMatchFinancialObservationsAndNativeHeaders()
    {
        int count = 0;
        // 기대 본문은 production 통지의 입력으로 쓰지 않고 실제 처리 뒤에만 대조한다.
        foreach (string[] row in Rows("constructionplace-x86.tsv").Where(row => row[0] is "Refund" or "Reject" or "Charge"))
        {
            uint[] v = row[2].Split(',').Select(U).ToArray(); bool charge = row[0] == "Charge"; var pool = new RawSidPool(24000, false, edition: Edition(row[1])); var types = Enumerable.Range(0, pool.Edition == OriginalEdition.Patch1078 ? 188 : 171).Select(_ => new OriginalTypeRecord()).ToArray(); types[v[0]].Cost = BitConverter.UInt32BitsToSingle(v[charge ? 6 : 4]);
            var state = new ConstructionPlaceState { LocalPlayer = v[2], Authority = charge && v[3] != 0, BattleShown = v[charge ? 5 : 3] != 0 };
            // 원문 비용 부족의 독립 Player 표시/이름 입력을 같은 방식으로 보충한다.
            for (uint player = 0; player < 9; player++) { state.PlayerNames[player] = $"P{player}"; state.PlayerFlags[player] = (player % 2 != 0 ? 0xfffffbffu : 0u) | (charge && v[4] != 0 ? 0x400u : 0u); }
            var packets = new List<(uint Owner, byte[] Packet)>(); var hooks = RawConstructionShortfallTests.Hooks([]) with { SendMoney = (owner, notice) => packets.Add((owner, RawConstructionFailurePackets.WriteMoney(notice))), SendReject = (owner, notice) => packets.Add((owner, RawConstructionFailurePackets.WriteReject(notice))) }; var body = new RawConstructionPlace(pool, types, state, hooks);
            if (charge) body.ChargeShortfall(v[0], v[1], BitConverter.UInt32BitsToSingle(v[7]), BitConverter.UInt32BitsToSingle(v[8]), v[9], v[10]); else if (row[0] == "Refund") body.Refund(v[0], v[1]); else body.Reject(v[0], v[1], BitConverter.UInt32BitsToSingle(v[5]), BitConverter.UInt32BitsToSingle(v[6]), v[7], v[8]);
            var actual = new List<string>();
            // 현재 송신 대상 DWORD와 원문 본문을 고정 Native header와 함께 관측한다.
            foreach ((uint owner, byte[] packet) in packets)
            {
                Assert.Equal((byte)1, packet[0]); Assert.Contains(packet[1], new byte[] { 0x6c, 0x2f }); Assert.Equal(packet.Length, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(2))); Assert.Equal(packet[1] == 0x6c ? 11 : 15, packet.Length);
                actual.Add($"M:{owner}:{(packet[1] == 0x6c ? "money" : "reject")}:{Convert.ToHexString(packet.AsSpan(4)).ToLowerInvariant()}");
            }
            Assert.Equal(row[3].Split(';').Where(value => value.StartsWith("M:")).ToArray(), actual); count++;
        }
        Assert.Equal(532, count);
    }

    /// <summary>같은 실제 finder와 입력 표만 보유하는 독립 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>예약/서버/클라이언트 번호를 함께 공급하는 실제 풀이다.</summary>
        public RawSidPool Pool { get; }
        /// <summary>후보 체인의 실제 공간 해시다.</summary>
        public RawSquidHash Hash { get; } = new();
        /// <summary>현재 후보 발자국의 입력 표다.</summary>
        public OriginalTypeRecord[] Types { get; }
        /// <summary>일반 한 칸 Canon을 공급하는 프레임 표다.</summary>
        public PriestPlainCanonType[] Frames { get; }
        /// <summary>실제 호출자가 빌리는 여덟 역할이다.</summary>
        public uint[] Patterns { get; } = [107, 82, 94, 157, 131, 129, 140, 142];
        /// <summary>삭제 효과 사이에 바뀔 수 있는 받침 TYPE다.</summary>
        public UIntBox NoIsland { get; } = new() { Value = 157 };
        /// <summary>현재 판본의 물리 표를 준비한다.</summary>
        public Scene(OriginalEdition edition = OriginalEdition.Patch1078)
        {
            Pool = new(24000, false, edition: edition); int count = edition == OriginalEdition.Patch1078 ? 188 : 171; Types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord { FootX = 1, FootY = 1 }).ToArray(); Frames = Enumerable.Range(0, count).Select(_ => new PriestPlainCanonType { Frames = RawConstructionClearTests.InputFrames(0), DefaultFrame = 3 }).ToArray();
        }
        /// <summary>같은 입력 메모리와 선택된 현재 받침 getter를 취소 뷰에 빌린다.</summary>
        public ConstructionFailureWorld World(Func<uint>? noIsland = null, CanonDecoderDiagnostics? diagnostics = null) => new(Pool, Hash, Types, Frames, Patterns, noIsland ?? (() => NoIsland.Value), diagnostics);
        /// <summary>원문 finder가 읽는 현재 raw와 같은 버킷 머리를 연결한다.</summary>
        public void Node(int sid, byte type, byte extra)
        {
            Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); raw[10] = type; raw[40] = extra; BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 20); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 21); ref ushort head = ref Hash.Bucket(0, 20, 21); BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)sid;
        }
    }

    /// <summary>소유자/첫 후보/로컬 번호 제한 없이 모든 abstract와 받침을 삭제하고 파괴된 링크 뒤에도 계속한다.</summary>
    [Fact]
    public void RejectDeletesAllMatchingAbstractIncludingReservedAndServerSids()
    {
        var scene = new Scene(); scene.Node(50, 100, 1); scene.Node(51, 157, 1); scene.Node(52, 101, 1); scene.Node(53, 100, 0); int server = scene.Pool.ServerFirstValue + 4; scene.Node(server, 100, 1); scene.Node(1, 100, 1); var destroyed = new List<int>();
        RawConstructionFailurePackets.ReceiveReject(Packet(), scene.World(), (sid, flags) => { Assert.Equal(8u, flags); destroyed.Add(sid); scene.Pool.RawSlot(sid).Clear(); });
        Assert.Equal(new[] { 1, server, 51, 50 }, destroyed); Assert.Equal((byte)101, scene.Pool.Slot(52)[10]); Assert.Equal((byte)100, scene.Pool.Slot(53)[10]);
    }

    /// <summary>요청 TYPE는 고정하고 삭제 뒤의 현재 받침 TYPE로 다음 후보를 다시 비교한다.</summary>
    [Fact]
    public void RejectKeepsRequestTypeButRechecksNoIslandAfterDeletion()
    {
        var scene = new Scene(); scene.Node(53, 100, 1); scene.Node(52, 159, 1); scene.Node(51, 157, 1); scene.Node(50, 100, 1); byte[] packet = Packet(); int reads = 0; var destroyed = new List<int>();
        RawConstructionFailurePackets.ReceiveReject(packet, scene.World(() => { reads++; return scene.NoIsland.Value; }), (sid, _) => { destroyed.Add(sid); scene.NoIsland.Value = 159; packet[12] = 101; scene.Pool.RawSlot(sid).Clear(); });
        Assert.Equal(new[] { 50, 52, 53 }, destroyed); Assert.Equal(2, reads); Assert.Equal((byte)157, scene.Pool.Slot(51)[10]);
    }

    /// <summary>삭제가 선택되지 않으면 장치가 없어도 되고 첫 matching 위치에서만 누락을 진단한다.</summary>
    [Fact]
    public void MissingDestroyIsCheckedOnlyForSelectedCandidate()
    {
        var scene = new Scene(); var world = scene.World(() => throw new InvalidOperationException("같은 TYPE 비교는 받침을 읽지 않는다")); RawConstructionFailurePackets.ReceiveReject(Packet(), world, null); scene.Node(50, 100, 1);
        Assert.Contains("삭제", Assert.Throws<InvalidOperationException>(() => RawConstructionFailurePackets.ReceiveReject(Packet(), world, null)).Message);
    }

    /// <summary>판본/물리/TYPE 검사는 효과 전에 끝나고 실제 삭제 예외는 앞선 쓰기를 남긴 채 전파한다.</summary>
    [Fact]
    public void PhysicalGuardsAndDestroyExceptionKeepOriginalPrefix()
    {
        var scene = new Scene(); var world = scene.World(); byte[] packet = Packet(); int calls = 0;
        Assert.Throws<ArgumentException>(() => RawConstructionFailurePackets.ReceiveReject(packet.AsSpan(0, 14), world, (_, _) => calls++)); byte[] invalid = packet.ToArray(); invalid[12] = 255; Assert.Throws<ArgumentOutOfRangeException>(() => RawConstructionFailurePackets.ReceiveReject(invalid, world, (_, _) => calls++));
        var cd = new Scene(OriginalEdition.Cd1072); Assert.Throws<ArgumentException>(() => RawConstructionFailurePackets.ReceiveReject(packet, cd.World(), (_, _) => calls++)); Assert.Equal(0, calls);
        Assert.Throws<ArgumentException>(() => new ConstructionFailureWorld(scene.Pool, scene.Hash, scene.Types, scene.Frames, scene.Patterns.AsMemory(0, 7), () => 157));
        scene.Node(51, 100, 1); scene.Node(50, 100, 1); var failure = new IOException("현재 삭제 실패");
        Assert.Same(failure, Assert.Throws<IOException>(() => RawConstructionFailurePackets.ReceiveReject(packet, world, (sid, _) => { calls++; Assert.Equal(50, sid); scene.Pool.RawSlot(sid)[40] = 0; throw failure; }))); Assert.Equal(1, calls); Assert.Equal((byte)0, scene.Pool.Slot(50)[40]); Assert.Equal((byte)1, scene.Pool.Slot(51)[40]);
    }

    /// <summary>현재 Canon 진단은 후보 삭제 전에 실행되며 원문 예외를 감추지 않는다.</summary>
    [Fact]
    public void CanonDiagnosticRunsBeforeAnyCandidateDeletion()
    {
        var scene = new Scene(); scene.Node(50, 100, 1); scene.Frames[100] = new() { Frames = new([new((byte)'A', (byte)'P', 0, 0x20)]), DefaultFrame = 0 }; var failure = new IOException("취소 Canon 진단 중단"); int reports = 0;
        var world = scene.World(diagnostics: new() { Checking = new(() => 1), Assertion = (_, _, line) => { Assert.Equal(0x325u, line); reports++; throw failure; } });
        Assert.Same(failure, Assert.Throws<IOException>(() => RawConstructionFailurePackets.ReceiveReject(Packet(), world, (_, _) => throw new InvalidOperationException("진단 뒤 삭제 금지")))); Assert.Equal(1, reports); Assert.Equal((byte)1, scene.Pool.Slot(50)[40]);
    }

    /// <summary>기대 출력과 무관한 한 칸 취소 입력이다.</summary>
    private static byte[] Packet() => RawConstructionFailurePackets.WriteReject(new() { Type = 100, X = 20, Y = 21 });
}
