using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Client.Gump;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 원본 메시지20칸의 전체 바이트 입력과 실제 경계 순서 검증 영역이다.

/// <summary>보호 PE254관측과 현재 억제/부분 실패/NULL의 메시지 계약을 확인한다.</summary>
public sealed class MessageBoardTests
{
    /// <summary>관측의 노드 주소 시작이며 실제 신규 주소와 구별한다.</summary>
    private const uint Nodes = 0x12000000;
    /// <summary>원문 생성 경계가 반환한 고정 신규 주소다.</summary>
    private const uint NewNode = Nodes + 0x8000;
    /// <summary>원문 DWORD를 signed 입력으로 해석하며 하위32비트를 보존한다.</summary>
    private static int Signed(string value) => unchecked((int)uint.Parse(value, CultureInfo.InvariantCulture));
    /// <summary>little endian의 실제 double 비트를 십진 반올림 없이 읽는다.</summary>
    private static double Double(string value) => BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(Convert.FromHexString(value)));
    /// <summary>전체154원문 입력의 현재20칸과 생성/삭제/부착 순서를 독립 기대값과 비교한다.</summary>
    [Fact]
    public void Original154BoardsMatchEverySerialAndEffect()
    {
        string[][] rows = X86Fixture.Read("warnings"); int count = 0;
        // 원문 입력만 준비하고 기대 결과 표나 경계 순서를 이 검사에서 다시 계산하지 않는다.
        foreach (string[] row in rows.Where(row => row[0] == "Board"))
        {
            Assert.Equal(11, row.Length); var state = new MessageBoardState { ScreenWidth = 1024, Suppressed = row[5] != "0" };
            uint[] input = row[7].Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(20, input.Length); input.CopyTo(state.Serials, 0);
            List<(MessageBoardRecord Node, bool Dead)> nodes = []; List<string> trace = [];
            if (row[8] != "-")
            {
                // 현재 직계 자식 관측 순서와 dead 상태를 입력으로 복원한다.
                foreach (string encoded in row[8].Split(';'))
                {
                    string[] f = encoded.Split(','); Assert.Equal(5, f.Length);
                    nodes.Add((new(Nodes + checked((uint)(nodes.Count + 1) * 0x100), X86Fixture.UInt(f[0]), Signed(f[1]), Signed(f[2]), Signed(f[3])), f[4] != "0"));
                }
            }
            var board = new MessageBoard(state, new()
            {
                Lookup = serial =>
                {
                    // 원문 조회 경계처럼 입력 자식 순서의 첫 비dead 일치만 반환한다.
                    foreach (var entry in nodes) if (entry.Node.Serial == serial && !entry.Dead) return entry.Node;
                    return null;
                },
                Kill = token => trace.Add($"K,{token}"),
                Create = (kind, player, parameter, text) => { Assert.Equal("warning", text); trace.Add($"C,{NewNode},{kind},{player},{parameter}"); return new(NewNode, 999, kind, player, parameter); },
                Width = token => { Assert.Equal(NewNode, token); return (int)float.Parse(row[6], CultureInfo.InvariantCulture); },
                Attach = (token, x, y) => trace.Add($"A,{token},{x},{y}"),
            });
            board.Show(Signed(row[1]), Signed(row[2]), row[3] != "0", Signed(row[4]), "warning");
            Assert.Equal(row[9], string.Join(',', state.Serials)); Assert.Equal(row[10], trace.Count == 0 ? "-" : string.Join(';', trace)); count++;
        }
        Assert.Equal(154, count);
    }
    /// <summary>원문 기한10관측은 전체64비트, idle90관측은 실제 비교 결과로 대조한다.</summary>
    [Fact]
    public void Original100DeadlineAndIdleCasesMatch()
    {
        int deadlines = 0, expired = 0;
        // 기한0·음수·NaN·무한대를 포함한 원문 double 입력 그대로 비교한다.
        foreach (string[] row in X86Fixture.Read("warnings"))
        {
            if (row[0] == "Deadline") { Assert.Equal(BitConverter.DoubleToUInt64Bits(Double(row[2])), BitConverter.DoubleToUInt64Bits(MessageBoard.WarningDeadline(Double(row[1])))); deadlines++; }
            else if (row[0] == "Expired") { Assert.Equal(row[3] != "0", MessageBoard.WarningExpired(Double(row[1]), Double(row[2]))); expired++; }
        }
        Assert.Equal(10, deadlines); Assert.Equal(90, expired);
    }
    /// <summary>현재 억제 getter는 초기화보다 먼저 한 번 읽고 독립 상태와 구별한다.</summary>
    [Fact]
    public void CurrentSuppressionPrecedesInitializationAndReadsOnlyOnce()
    {
        bool suppressed = true; int reads = 0, creates = 0; var state = new MessageBoardState();
        var board = new MessageBoard(state, new() { Suppressed = () => { reads++; return suppressed; }, Lookup = serial => new(10, serial, 11, 0, 0), Kill = _ => throw new IOException(), CreateText = (kind, player, parameter, text) => { creates++; suppressed = true; return new(10, 20, kind, player, parameter); }, Width = _ => 0, Attach = (_, _, _) => { } });
        board.Show(12, 0, false, 0, ""); Assert.Equal(uint.MaxValue, state.Serials[0]); Assert.Equal(1, reads);
        board.Show(11, 0, true, 0, ""); Assert.Equal(1, creates); Assert.Equal(2, reads); Assert.Equal(20u, state.Serials[0]);
        suppressed = false; board.Show(17, 0, true, 0, ""); Assert.Equal(2, creates); Assert.Equal(3, reads); Assert.Equal(20u, state.Serials[1]);
    }
    /// <summary>NULL과빈문자열의 우선 생성기와 serial 게시 뒤 폭 실패의 접두를 보존한다.</summary>
    [Fact]
    public void NullTextAndCreationPrefixRemainDistinct()
    {
        var state = new MessageBoardState { ScreenWidth = int.MinValue }; List<string?> inputs = []; List<(int X, int Y)> positions = []; bool fail = false;
        var board = new MessageBoard(state, new() { Lookup = _ => null, Kill = _ => throw new IOException(), Create = (_, _, _, _) => throw new IOException("기존 생성기를 선택하면 안 됨"), CreateText = (kind, player, parameter, text) => { inputs.Add(text); return new(10, (uint)inputs.Count, kind, player, parameter); }, Width = _ => fail ? throw new IOException("폭 실패") : 1, Attach = (_, x, y) => positions.Add((x, y)) });
        board.ShowText(17, 0, true, 0, null); Assert.Null(inputs[0]); Assert.Equal((int.MaxValue, 0), positions[0]); board.Show(17, 0, true, 0, ""); Assert.Equal("", inputs[1]); fail = true;
        Assert.Throws<IOException>(() => board.ShowText(17, 0, true, 0, "third")); Assert.Equal(3u, state.Serials[0]); Assert.Equal(2, positions.Count);
        var fallback = new MessageBoard(new(), new() { Lookup = _ => null, Kill = _ => { }, Create = (kind, player, parameter, text) => new(1, 1, kind, player, parameter), Width = _ => 0, Attach = (_, _, _) => { } });
        Assert.Throws<InvalidOperationException>(() => fallback.ShowText(17, 0, true, 0, null));
    }
    /// <summary>검색 중 중복 뒤의 stale을 건드리지 않고 Kill 실패 때 현재 serial을 먼저 지우지 않는다.</summary>
    [Fact]
    public void DuplicateSearchAndKillFailureKeepOriginalPrefix()
    {
        var state = new MessageBoardState(); Array.Clear(state.Serials); state.Serials[0] = 10; state.Serials[1] = 999; List<uint> lookups = [];
        var board = new MessageBoard(state, new() { Lookup = serial => { lookups.Add(serial); return new(20, serial, 12, 0, 0); }, Kill = _ => throw new IOException("실제 지연 삭제 실패"), CreateText = (_, _, _, _) => throw new IOException(), Width = _ => 0, Attach = (_, _, _) => { } });
        Assert.Throws<IOException>(() => board.Show(12, 0, false, 0, "")); Assert.Equal(new uint[] { 10 }, lookups); Assert.Equal(10u, state.Serials[0]); Assert.Equal(999u, state.Serials[1]);
    }
}
