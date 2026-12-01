using System.Globalization;
using Netstorm.Client.Gump;

// 원본 비용 표시의 필드와 실제 효과 순서를 독립 관측과 비교한다.
namespace Netstorm.Client.Tests;

/// <summary>비용 표시의 생성·부착·이동·수명에 대한 원본 관측 검사다.</summary>
public sealed class FloatingSpGumpTests
{
    /// <summary>관측기의 단일 노드 토큰이다.</summary>
    private const uint Token = 0x12201000;
    /// <summary>관측기의 현재 루트 토큰이다.</summary>
    private const uint Root = 0x12345678;
    /// <summary>생성하지 않은 필드에 유지할 패딩 비트다.</summary>
    private const uint Canary = 0xa7a7a7a7;
    /// <summary>현재 float의 비트를 원본 숫자로 기록한다.</summary>
    private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>관측 숫자를 원본 unsigned DWORD로 읽는다.</summary>
    private static uint U(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>관측 숫자를 현재 signed 정수로 읽는다.</summary>
    private static int I(string value) => int.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>독립 노드와 호출 관측을 한 행 동안 보유한다.</summary>
    private sealed class Scene
    {
        /// <summary>원본과 같은 현재 화면 및 루트다.</summary>
        public GumpCreateState Create { get; } = new() { ScreenWidth = 640, ScreenHeight = 480 };
        /// <summary>현재 원본 파생 필드다.</summary>
        public FloatingSpGumpNode Node { get; } = new();
        /// <summary>현재 게임 시각이다.</summary>
        public double Now = 3.25;
        /// <summary>첫 그리기에서 입력한 변이를 실행한다.</summary>
        public bool Mutate;
        /// <summary>실제 하위 호출의 기록이다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>동일한 원본 초기 필드와 루트를 설정한다.</summary>
        public Scene()
        {
            Create.Collection.Root = Root; Node.Vtable = 0x50688c; Node.Depth = Canary;
            Node.X = Node.Y = Node.Velocity = Node.Acceleration = BitConverter.UInt32BitsToSingle(Canary);
            Node.Padding = Canary; Node.Stamp = BitConverter.UInt64BitsToDouble(0xa7a7a7a7a7a7a7a7);
        }
        /// <summary>원본과 같은 DWORD 및 little-endian double 비트를 출력한다.</summary>
        public string Snapshot() => string.Join(',', Node.Vtable, Node.Depth, Bits(Node.X), Bits(Node.Y), Bits(Node.Velocity), Bits(Node.Acceleration), Node.Padding, Convert.ToHexString(BitConverter.GetBytes(Node.Stamp)).ToLowerInvariant());
        /// <summary>원본 하위 경계 입력만 기록하고 효과는 현재 노드에 적용한다.</summary>
        public FloatingSpGumpHooks Hooks() => new()
        {
            Node = token => { Assert.Equal(Token, token); return Node; }, Now = () => Now,
            Allocate = bytes => { Assert.Equal(0xb8, bytes); Events.Add("N"); return Token; },
            ConstructText = _ => { Node.Vtable = 0x5144d4; Events.Add("T"); }, ClearText = _ => Events.Add("C"), FitText = _ => Events.Add("F"),
            StyledText = (_, text) => Events.Add("S," + text), Idle = (_, enabled) => Events.Add("I," + (enabled ? "1" : "0")),
            Redraw = (_, erase) =>
            {
                Assert.False(erase); bool first = Events.Count == 0; Events.Add("R," + Snapshot());
                if (Mutate && first) { Node.Y = 7.5f; Node.Velocity = -1.25f; Node.Acceleration = 3; }
            },
            Kill = _ => Events.Add("K"),
            Attach = (_, x, y, parent, mode) => { Events.Add($"A,{Bits(x)},{Bits(y)},{parent},{mode}"); Node.X = x; Node.Y = y; },
            Reference = (_, value) => Events.Add("O," + value.ToString(CultureInfo.InvariantCulture)),
            DeleteText = (token, flags) => { Node.Vtable = 0x5144d4; Events.Add("C"); Events.Add("C"); Events.Add("B"); if ((flags & 1) != 0) Events.Add("D"); return token; },
        };
    }

    /// <summary>보호 원본의 426행에서 상태와 호출 순서를 두 정밀도 열과 비교한다.</summary>
    [Fact]
    public void OriginalFloatingCostObservationsMatchBothPrecisionColumns()
    {
        int count = 0;
        // 각 행의 입력만 설치하고 원본 결과는 독립 비교로 사용한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "floating-sp-x86.tsv")))
        {
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("section\t", StringComparison.Ordinal)) continue;
            string[] row = line.Split('\t'); Assert.Equal(6, row.Length); string[] input = row[1].Split(','); var scene = new Scene(); var gump = new FloatingSpGump(scene.Create, scene.Hooks());
            if (row[0] == "construct") gump.Construct(Token, I(input[0]), BitConverter.UInt32BitsToSingle(U(input[1])));
            else if (row[0] == "show") gump.Show(I(input[0]), I(input[1]), I(input[2]), U(input[3]));
            else if (row[0] == "delete") Assert.Equal(Token, gump.DeleteScalar(Token, U(input[0])));
            else
            {
                Assert.Equal("idle", row[0]); Assert.Equal(9, input.Length);
                scene.Node.X = BitConverter.UInt32BitsToSingle(U(input[0])); scene.Node.Y = BitConverter.UInt32BitsToSingle(U(input[1]));
                scene.Node.Velocity = BitConverter.UInt32BitsToSingle(U(input[2])); scene.Node.Acceleration = BitConverter.UInt32BitsToSingle(U(input[3]));
                scene.Node.Stamp = double.Parse(input[4], CultureInfo.InvariantCulture); scene.Now = double.Parse(input[5], CultureInfo.InvariantCulture);
                scene.Create.ScreenWidth = I(input[6]); scene.Create.ScreenHeight = I(input[7]); scene.Mutate = input[8] == "1"; gump.Idle(Token);
            }
            string state = scene.Snapshot(), events = string.Join(';', scene.Events);
            Assert.True(state == row[2] && events == row[3] && state == row[4] && events == row[5], $"입력 {row[0]} {row[1]} / 실제 {state} / {events}"); count++;
        }
        Assert.Equal(426, count);
    }
}
