using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 보호 원본 세 실행 파일의 커서 내려놓기 관측을 재생한다.
namespace Netstorm.Client.Tests;

/// <summary>월드·GUI 분기의 원본 효과 순서와 현재 상태를 비교한다.</summary>
public sealed class CursorDropTests
{
    /// <summary>원문 unsigned DWORD 목록을 읽는다.</summary>
    private static uint[] Numbers(string value) => value.Split(',').Select(cell => uint.Parse(cell, CultureInfo.InvariantCulture)).ToArray();
    /// <summary>원문 단정도 비트를 그대로 읽는다.</summary>
    private static float Float(uint value) => BitConverter.UInt32BitsToSingle(value);
    /// <summary>단정도의 원문 DWORD 비트를 읽는다.</summary>
    private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>각 판본의 686행을 독립 초기화해 원본 사건과 최종 상태에 대조한다.</summary>
    [Theory]
    [InlineData("originals", OriginalEdition.Patch1078)]
    [InlineData("originalCD", OriginalEdition.Cd1072)]
    [InlineData("original1037", OriginalEdition.Cd1072)]
    public void DropMatchesOriginalRows(string editionName, OriginalEdition edition)
    {
        string[][] rows = X86Fixture.Read("cursordrop").Where(row => row[0] == editionName).ToArray(); Assert.Equal(686, rows.Length);
        var pool = new RawSidPool(24000, false, edition: edition); int preview = 0;
        // 원문과 같은 실제 미리보기 SID 50을 확보한다.
        while (preview < 50) preview = pool.Allocate(SidAllocation.Client);
        // 각 입력 행은 상태와 raw Form을 새로 준비하되 같은 실제 풀을 사용한다.
        foreach (string[] row in rows)
        {
            Assert.Equal(4, row.Length); uint[] v = Numbers(row[1]); Assert.Equal(30, v.Length);
            var types = Enumerable.Range(0, edition == OriginalEdition.Patch1078 ? 188 : 171).Select(_ => new OriginalTypeRecord()).ToArray();
            types[100].Cost = Float(v[16]); types[100].FootX = unchecked((int)v[17]); types[100].Name = "cursorType";
            var state = new CursorDropState
            {
                LockDepth = v[0], Legal = v[1], Preview = 50, X = Float(v[2]), Y = Float(v[3]), InputFlags = v[4], CostFlags = v[5],
                LegalGump = v[6] != 0 ? 1u : 0u, CursorGump = v[7] != 0 ? 2u : 0u, Recording = v[8], Recorder = 27, Type = 100,
                Argument = v[9], Direction = v[10], ScreenX = unchecked((int)v[18]), ScreenY = unchecked((int)v[19]), CursorWidth = unchecked((int)v[20]), Battle = v[21], Blocked = v[22],
            };
            Span<byte> raw = pool.AllocatedBytes(preview); raw.Clear(); BinaryPrimitives.WriteUInt16LittleEndian(raw[20..], unchecked((ushort)v[11])); raw[edition == OriginalEdition.Patch1078 ? 30 : 26] = unchecked((byte)v[12]);
            int prepared = 0, sources = 0; var events = new List<string>();
            // 원본 경계의 각 DWORD를 원본 출력 형식 그대로 기록한다.
            void Event(string name, params uint[] values) => events.Add(name + string.Concat(values.Select(value => ":" + value.ToString(CultureInfo.InvariantCulture))));
            var hooks = new CursorDropHooks
            {
                QueryCursor = () => { Event("Q", 0); if (v[23] == 1) state.Legal ^= 1; if (v[23] == 2) state.LockDepth = 7; },
                PrepareCursor = () => { Event("P", unchecked((uint)++prepared), Bits(state.X), Bits(state.Y), state.Preview); if (v[24] == 1 && prepared == 1) { state.X = -0.500001f; state.Y = 0.499999f; } if (v[24] == 2 && prepared == 2) { state.X = 20.25f; state.Y = 21.75f; state.Preview = 51; } },
                Highlight = value => Event("H", value), PlayDrop = () => events.Add("S:droppiece.wav:0:0:0:0:0"),
                PreviewSource = sid => { uint result = v[++sources == 1 ? 14 : 15]; Event("U", (uint)sid, result); if (v[25] != 0 && sources == 2) { Span<byte> bytes = pool.AllocatedBytes(sid); BinaryPrimitives.WriteUInt16LittleEndian(bytes[20..], unchecked((ushort)(v[11] ^ 0x108))); bytes[edition == OriginalEdition.Patch1078 ? 30 : 26] = unchecked((byte)(v[12] ^ 3)); } return result; },
                Destroy = (sid, flags) => Event("D", (uint)sid, flags), Pop = (sid, x, y, flags) => Event("O", (uint)sid, Bits(x), Bits(y), flags),
                Record = (recorder, name, x, y, argument, direction) => Event("R:" + recorder.ToString(CultureInfo.InvariantCulture) + ":" + name, Bits(x), Bits(y), argument, direction),
                PlaceLocal = request => { Event("L", (uint)request.Preview, Bits(request.X), Bits(request.Y), request.Argument, request.Direction); if (v[28] == 1) state.LockDepth = 0; if (v[28] == 2) state.CostFlags ^= 0x40; },
                AddLocalSp = delta => { Event("A", Bits(delta)); if (v[29] != 0) { types[100].Cost = 9.75f; state.ScreenX = -17; state.CursorWidth = -3; } },
                ShowSp = (amount, x, y, flags) => Event("V", unchecked((uint)amount), unchecked((uint)x), unchecked((uint)y), flags),
                BattleRefresh = () => Event("B", 0), InvalidGui = () => Event("I", 0), GuiFlags = gump => { Event("G", gump, 901, 0, 0); return v[13]; }, GuiParent = _ => 123,
                Detach = (sid, flags) => { Event("N", (uint)sid, flags); if (v[26] != 0) { Span<byte> bytes = pool.AllocatedBytes(sid); BinaryPrimitives.WriteUInt16LittleEndian(bytes[20..], 0xffff); bytes[edition == OriginalEdition.Patch1078 ? 30 : 26] = 0xfe; } },
                Attach = (sid, parent, flags) => Event("J", (uint)sid, parent, flags), GuiReceive = (gump, sid) => { Event("G", gump, 902, (uint)sid, 0); if (v[27] != 0) state.InputFlags ^= 0x80; },
                ReturnPiece = (flags, source, quality) => Event("T", flags, source, quality), ActivatePreview = value => Event("E", value), SelectCursor = value => Event("C", value),
                Refresh = (a, b, c) => Event("F", a, b, c), CloseGump = (gump, a, b, c) => Event("X", gump, a, b, c),
            };
            var body = new RawCursorDrop(pool, types, state, hooks); body.Drop();
            string trace = events.Count == 0 ? "-" : string.Join(';', events); Assert.Equal(row[2], trace);
            ReadOnlySpan<byte> resultRaw = pool.Slot(preview);
            uint[] actual = [state.LockDepth, state.Legal, state.Preview, Bits(state.X), Bits(state.Y), state.InputFlags, state.CostFlags, state.LegalGump != 0 ? 1u : 0u, state.CursorGump != 0 ? 1u : 0u, state.Argument, state.Direction, Bits(types[100].Cost), BinaryPrimitives.ReadUInt16LittleEndian(resultRaw[20..]), resultRaw[edition == OriginalEdition.Patch1078 ? 30 : 26]];
            Assert.Equal(Numbers(row[3]), actual);
        }
    }
    /// <summary>독립 실패 검사에서 선택되지 않은 모든 필수 효과를 명시적으로 제공한다.</summary>
    private static CursorDropHooks CompleteHooks() => new()
    {
        QueryCursor = () => { }, PrepareCursor = () => { }, Highlight = _ => { }, PlayDrop = () => { }, PreviewSource = _ => 0,
        Destroy = (_, _) => { }, Pop = (_, _, _, _) => { }, Record = (_, _, _, _, _, _) => { }, PlaceLocal = _ => { }, AddLocalSp = _ => { }, ShowSp = (_, _, _, _) => { },
        BattleRefresh = () => { }, InvalidGui = () => { }, GuiFlags = _ => 0, GuiParent = _ => 123, Detach = (_, _) => { }, Attach = (_, _, _) => { }, GuiReceive = (_, _) => { },
        ReturnPiece = (_, _, _) => { }, ActivatePreview = _ => { }, SelectCursor = _ => { }, Refresh = (_, _, _) => { }, CloseGump = (_, _, _, _) => { },
    };
    /// <summary>큰 미리보기 DWORD는 로컬 배치 소비 위치에서 거부하며 앞선 효과와 잠금은 유지한다.</summary>
    [Fact]
    public void InvalidPreviewPreservesPreparationAndLockPrefix()
    {
        var pool = new RawSidPool(24000, false); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var state = new CursorDropState { Legal = 1, Preview = 0x10032, Type = 100, X = 1.2f, Y = 2.2f }; var events = new List<string>();
        var hooks = CompleteHooks(); hooks.QueryCursor = () => events.Add("query"); hooks.PrepareCursor = () => events.Add("prepare"); hooks.Highlight = _ => events.Add("highlight"); hooks.PlayDrop = () => events.Add("sound"); hooks.ActivatePreview = _ => events.Add("activate"); hooks.SelectCursor = _ => events.Add("cursor"); hooks.PlaceLocal = _ => events.Add("place");
        var body = new RawCursorDrop(pool, types, state, hooks);
        Assert.Throws<ArgumentOutOfRangeException>(body.Drop); Assert.Equal(new[] { "query", "prepare", "prepare", "highlight", "sound", "activate", "cursor" }, events);
        Assert.Equal(1u, state.LockDepth); Assert.Equal(0x10032u, state.Preview); Assert.Equal(1f, state.X); Assert.Equal(2f, state.Y);
    }
    /// <summary>GUI 플래그가 겹치면 실제 Form을 분리하지 않고 미리보기와 잠금을 보존한다.</summary>
    [Fact]
    public void RejectedGuiPreservesPreviewAndDoesNotDetach()
    {
        var pool = new RawSidPool(24000, false); int sid = 0;
        // 실제 원본 미리보기 번호까지 같은 물리 슬롯을 확보한다.
        while (sid < 50) sid = pool.Allocate(SidAllocation.Client);
        BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(sid)[20..], 8);
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); var state = new CursorDropState { Legal = 1, Preview = 50, LegalGump = 1, CursorGump = 2, Type = 100 };
        int invalid = 0, detach = 0; var hooks = CompleteHooks(); hooks.GuiFlags = _ => 8; hooks.InvalidGui = () => invalid++; hooks.Detach = (_, _) => detach++;
        new RawCursorDrop(pool, types, state, hooks).Drop();
        Assert.Equal(1, invalid); Assert.Equal(0, detach); Assert.Equal(0u, state.LockDepth); Assert.Equal(50u, state.Preview); Assert.Equal(2u, state.CursorGump);
    }

}
