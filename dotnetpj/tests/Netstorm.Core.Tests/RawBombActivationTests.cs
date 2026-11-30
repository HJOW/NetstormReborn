using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 PE434입력의 비용/진단/확보/예약·전체 raw를 두 정밀도와 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 활성화 수신의 자연 관문·현재 owner와 부분 실패를 검사한다.</summary>
public sealed class RawBombActivationTests
{
    /// <summary>fixture의 원문 DWORD를 부호 변환 없이 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>같은 부모50과 독립 원문 입력/효과만 소유하는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>10.78의 실제50BYTE 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>현재 TYPE/genus의 실제 조회 표다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>수신 때 다시 읽는 전체 소유자 DWORD다.</summary>
        public uint LocalOwner;
        /// <summary>원본에 공급된 일곱 DWORD다.</summary>
        private uint[] _input = [];
        /// <summary>하위 호출 순서와 인자 기록이다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>같은 실제 부모의 전체 raw다.</summary>
        public Span<byte> Raw => Pool.RawSlot(50);
        /// <summary>원문 입력만 설치하며 기대 비용/판정을 계산하지 않는다.</summary>
        public void Prepare(string input)
        {
            _input = input.Split(',').Select(N).ToArray(); Assert.Equal(7, _input.Length); Events.Clear(); Raw.Clear();
            Raw[10] = 168; Raw[11] = unchecked((byte)_input[0]); Raw[34] = unchecked((byte)_input[1]); LocalOwner = _input[2];
            Types[168].Flags2 = _input[4]; Types[169].Flags2 = 0;
        }
        /// <summary>효과 인자의 원본 DWORD 비트와 순서를 기록한다.</summary>
        private void Event(string name, params uint[] values) => Events.Add(name + string.Concat(values.Select(value => ":" + value.ToString(CultureInfo.InvariantCulture))));
        /// <summary>원본에 선언된 큰 하위의 명시 입력/재진입만 공급한다.</summary>
        public BombActivationHooks Hooks() => new()
        {
            Cost = type => { Assert.Equal(168u, type); return unchecked((int)_input[3]); },
            Subtract = (owner, amount) => { Event("subtract", owner, BitConverter.SingleToUInt32Bits(amount)); if (_input[6] == 1) Raw[10] = 169; },
            Assertion = line => { Event("assert", line); if (_input[6] == 2) Raw[10] = 169; },
            Allocate = bytes => { Event("allocate", bytes); return _input[5] != 0; },
            Construct = (@event, parent, delay) => Event("construct", @event, (uint)parent, BitConverter.SingleToUInt32Bits(delay)),
        };
        /// <summary>명령/수신자와 무관한 현재 부모50의6BYTE 입력이다.</summary>
        public static byte[] Packet() => [1, 0x5c, 6, 0, 50, 0];
    }

    /// <summary>독립 원본434입력의 효과/전체 raw와 두 x87 정밀도가 모두 일치한다.</summary>
    [Fact]
    public void Native434InputsMatchBothPrecisions()
    {
        var scene = new Scene(); int rows = 0;
        // 동결된 원본5열을 기대값 수정 없이 대조한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-activation-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(5, row.Length);
            scene.Prepare(row[0]); var body = new RawBombActivation(scene.Pool, scene.Types, () => scene.LocalOwner, scene.Hooks());
            Assert.Same(scene.Pool, body.Pool); body.Receive(Scene.Packet());
            Assert.Equal(row[1], scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events)); Assert.Equal(row[2], Convert.ToHexStringLower(scene.Raw));
            Assert.Equal(row[1], row[3]); Assert.Equal(row[2], row[4]); rows++;
        }
        Assert.Equal(434, rows);
    }

    /// <summary>짧은 패킷·선택된 누락만 거부하고 dead/free는 TYPE/owner/하위를 읽지 않는다.</summary>
    [Fact]
    public void PacketBoundsAndDeadLazyBoundaryArePreserved()
    {
        var scene = new Scene(); var body = new RawBombActivation(scene.Pool, scene.Types, () => throw new IOException("dead owner 조회 금지"), new());
        Assert.Throws<ArgumentException>(() => body.Receive(new byte[5])); scene.Raw[10] = 255; scene.Raw[11] = 2; body.Receive(Scene.Packet());
        scene.Raw[11] = 1; body.Receive(Scene.Packet());
        scene.Raw[11] = 0; scene.Raw[10] = 168; scene.Types[168].Flags2 = 0x100;
        var selected = new RawBombActivation(scene.Pool, scene.Types, () => 0, new());
        Assert.Throws<InvalidOperationException>(() => selected.Receive(Scene.Packet()));
    }

    /// <summary>같은 현재 owner DWORD와 비용 경계 뒤 현재 TYPE를 읽으며 확보 실패/진단 예외의 접두를 보존한다.</summary>
    [Fact]
    public void LiveOwnerAndCurrentTypeKeepSelectedPartialEffects()
    {
        var scene = new Scene(); scene.Prepare("0,5,5,2147483648,256,0,0");
        int costs = 0, allocations = 0; var hooks = scene.Hooks();
        hooks.Cost = _ => { costs++; scene.Raw[34] = 9; return int.MinValue; };
        hooks.Subtract = (owner, amount) => { Assert.Equal(5u, owner); Assert.Equal(int.MinValue, amount); scene.Raw[10] = 169; };
        hooks.Assertion = line => { Assert.Equal(0x206u, line); throw new IOException("genus"); };
        hooks.Allocate = _ => { allocations++; return false; };
        var body = new RawBombActivation(scene.Pool, scene.Types, () => scene.LocalOwner, hooks);
        body.Receive(Scene.Packet()); Assert.Equal(0, costs); Assert.Equal(1, allocations);
        scene.LocalOwner = 0x105;
        Assert.Equal("genus", Assert.Throws<IOException>(() => body.Receive(Scene.Packet())).Message);
        Assert.Equal(1, costs); Assert.Equal(1, allocations); Assert.Equal(169, scene.Raw[10]); Assert.Equal(9, scene.Raw[34]);
    }
}
