using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원본 표시 키의 관측과 도달한 실제 효과 순서를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>표시 키의 입력·FIFO·현재 전역과 F8 편집 관문을 대조한다.</summary>
public sealed class ViewKeyInputTests
{
    /// <summary>원본 관측 중 이 본체가 호출하는 네 장치의 순서만 선택한다.</summary>
    private static string SelectedTrace(string trace) => string.Join(';', trace.Split(';').Where(item =>
        item.StartsWith("readInt:") || item.StartsWith("tell:") || item.StartsWith("paused:") || item.StartsWith("queue:")));

    /// <summary>원본 실행 310행의 표시 전역·FIFO·도달 순서를 그대로 비교한다.</summary>
    [Fact]
    public void ViewKeysMatchOriginal310Rows()
    {
        string[][] rows = X86Fixture.Read("view-key-input").Skip(1).ToArray(); Assert.Equal(310, rows.Length);
        // 각 독립 관측은 별도의 입력 고리와 원본 초기 전역을 사용한다.
        foreach (string[] row in rows)
        {
            Assert.Equal(23, row.Length); var hide = new UIntBox { Value = X86Fixture.UInt(row[9]) }; var redraw = new UIntBox { Value = X86Fixture.UInt(row[10]) };
            var queue = new InputQueue(); var trace = new List<string>(); uint read = X86Fixture.UInt(row[7]), filled = X86Fixture.UInt(row[8]);
            // 공개 큐 API로 원본의 현재 읽기 커서를 복원한다.
            for (uint index = 0; index < read; index++) { queue.Push(1, 0, 0); _ = queue.Pop(false); }
            // 원본의 이미 활성인 슬롯을 같은 물리 순서에 넣는다.
            for (uint index = 0; index < filled; index++)
            {
                uint physical = (read + index) % 40; queue.Push(0x02000300 + physical, (int)(100 + physical), (int)(200 + physical));
            }
            var hooks = new ViewKeyInputHooks
            {
                Paused = () => { trace.Add("paused:" + row[4]); return unchecked((int)X86Fixture.UInt(row[4])) > 0; },
                ReadInt = (string key, ref int value) => { trace.Add($"readInt:{key}:{unchecked((uint)value)}"); if (X86Fixture.UInt(row[11]) != 0) value = unchecked((int)X86Fixture.UInt(row[12])); return X86Fixture.UInt(row[11]) != 0; },
                Tell = text => trace.Add("tell:" + text),
                Queue = (command, first, second) => { trace.Add($"queue:{command}:{unchecked((uint)first)}:{unchecked((uint)second)}"); queue.PushCommand(command, first, second); },
            };
            // Guide·Gump·콘솔이 먼저 소비한 관측은 표시 키 본체에 전달하지 않는다.
            foreach (string text in row[1].Split(';'))
            {
                string[] fields = text.Split(':'); Assert.Equal(3, fields.Length);
                if (X86Fixture.UInt(row[2]) != 0 || X86Fixture.UInt(row[3]) != 0 || X86Fixture.UInt(row[5]) != 0) continue;
                _ = ViewKeyInput.Dispatch(new(X86Fixture.UInt(fields[0]), unchecked((int)X86Fixture.UInt(fields[1])), unchecked((int)X86Fixture.UInt(fields[2]))), hide, redraw, hooks);
            }
            var active = new List<string>();
            // 공개 Pop으로 남은 실제 FIFO 순서를 읽는다.
            while (!queue.Empty) { InputEvent item = queue.Pop(false); active.Add($"{item.Code}:{unchecked((uint)item.X)}:{unchecked((uint)item.Y)}"); }
            Assert.Equal(X86Fixture.UInt(row[21]), hide.Value); Assert.Equal(X86Fixture.UInt(row[22]), redraw.Value);
            Assert.Equal(SelectedTrace(row[18]), string.Join(';', trace)); Assert.Equal(active.Count == 0 ? "-" : string.Join(';', active), row[16]);
            Assert.Equal("1", row[13]); Assert.True(X86Fixture.UInt(row[20]) > 0);
        }
    }

    /// <summary>정지 확인 전 F8이 Fort 예약 뒤 현재 편집 모드를 읽고 실제 강조를 호출한다.</summary>
    [Fact]
    public void F8ReadsCurrentEditorAfterFortAndBeforePause()
    {
        var hide = new UIntBox(); var redraw = new UIntBox(); var events = new List<string>(); uint editor = 0;
        var hooks = new ViewKeyInputHooks
        {
            Fort = () => { events.Add("fort"); return 1; }, Queue = (code, first, second) => { events.Add($"queue:{code}:{first}:{second}"); editor = 1; },
            Editor = () => { events.Add("editor"); return editor; }, Highlight = mode => events.Add("highlight:" + mode),
            Paused = () => { events.Add("paused"); return true; },
        };
        Assert.True(ViewKeyInput.Dispatch(new(0x770000, 0, 0), hide, redraw, hooks));
        Assert.Equal(new[] { "fort", "queue:33554577:0:0", "editor", "highlight:1", "paused" }, events);
        events.Clear(); Assert.False(ViewKeyInput.Dispatch(new(0x770000 | InputCode.Release, 0, 0), hide, redraw, hooks)); Assert.Empty(events);
    }

    /// <summary>도달하지 않은 장치는 요구하지 않으며 Tell 뒤 새 정지 상태를 조회한다.</summary>
    [Fact]
    public void ShiftTellPrecedesCurrentPause()
    {
        var events = new List<string>(); bool paused = false; var hooks = new ViewKeyInputHooks
        {
            ReadInt = (string key, ref int value) => { events.Add("read:" + key); return false; },
            Tell = text => { events.Add(text); paused = true; }, Paused = () => { events.Add("paused"); return paused; },
        };
        Assert.True(ViewKeyInput.Dispatch(new(0x720000 | InputCode.Shift, 0, 0), new(), new(), hooks));
        Assert.Equal(new[] { "read:theammode", "SetIslands(1)", "paused" }, events);
    }
}
