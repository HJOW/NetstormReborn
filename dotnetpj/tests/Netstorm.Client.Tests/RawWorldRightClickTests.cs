// 원문 우클릭 월드 객체 메뉴 관문의 순수 판정을 검사한다.
using Netstorm.Client.Input;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawWorldRightClickTests, Calls 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj UserInput 오른쪽 갈래의 DN 순수 판정을 확인한다.</summary>
/// <remarks>2026-12-14 R6-G5c1에서 추가했다. 근거: cpppj src/client/UserInput.cpp 64~70행이다. 제품 호출자 결선과 실제 창 확인은 단위 문서에 둔다.</remarks>
public sealed class RawWorldRightClickTests
{
    /// <summary>관측한 호출 순서를 기록한다.</summary>
    private sealed class Calls
    {
        /// <summary>호출 기록이다.</summary>
        public readonly List<string> Items = new();
    }

    /// <summary>기본 갈고리를 만든다.</summary>
    private static (RawWorldRightClickHooks Hooks, Calls Calls, Func<uint> Picked) Basic(
        uint inputMode = 0, uint special = 0, uint editor = 0, uint challenge = 0, uint known = 1, uint pick = 0)
    {
        var calls = new Calls();
        uint picked = pick;
        var hooks = new RawWorldRightClickHooks
        {
            InputMode = () => { calls.Items.Add("mode"); return inputMode; },
            Special = () => { calls.Items.Add("special"); return special; },
            Editor = () => { calls.Items.Add("editor"); return editor; },
            Challenge = () => { calls.Items.Add("challenge"); return challenge; },
            PlayerKnown = () => { calls.Items.Add("known"); return known; },
            Pick = (x, y, force) => { calls.Items.Add($"pick:{x},{y},{force}"); return picked; },
            Highlight = mode => calls.Items.Add($"highlight:{mode}"),
            Select = (sid, force, activate) => { calls.Items.Add($"select:{sid},{force},{activate}"); return sid; },
            Follow = sid => calls.Items.Add($"follow:{sid}"),
        };
        return (hooks, calls, () => picked);
    }

    /// <summary>뗌과 오른쪽이 아닌 입력은 0을 돌려주고 하위를 부르지 않는다.</summary>
    [Fact]
    public void NonRightPressReturnsZeroWithoutHooks()
    {
        var (hooks, calls, _) = Basic();
        Assert.Equal(0u, RawWorldRightClick.Dispatch(new(InputCode.LeftButton, 10, 20), hooks));
        Assert.Equal(0u, RawWorldRightClick.Dispatch(new(InputCode.RightButton | InputCode.Release, 10, 20), hooks));
        Assert.Empty(calls.Items);
    }

    /// <summary>입력 모드가 0이 아니면 강조 초기화와 선택 초기화를 수행하고 메뉴를 열지 않는다.</summary>
    [Fact]
    public void NonZeroInputModeHighlightsAndResets()
    {
        var (hooks, calls, _) = Basic(inputMode: 2);
        Assert.Equal(0u, RawWorldRightClick.Dispatch(new(InputCode.RightButton, 5, 6), hooks));
        Assert.Equal(new[] { "mode", "highlight:0", "select:0,0,0" }, calls.Items);
    }

    /// <summary>Ctrl과 특수·편집 조합으로 강제 Pick 값을 계산한다.</summary>
    [Fact]
    public void ForceUsesControlWithSpecialOrEditor()
    {
        var (plain, plainCalls, _) = Basic(pick: 7);
        Assert.Equal(7u, RawWorldRightClick.Dispatch(new(InputCode.RightButton, 1, 2), plain));
        Assert.Contains("pick:1,2,0", plainCalls.Items);
        var (special, specialCalls, _) = Basic(special: 1, pick: 7);
        Assert.Equal(7u, RawWorldRightClick.Dispatch(new(InputCode.RightButton | InputCode.Control, 1, 2), special));
        Assert.Contains("pick:1,2,1", specialCalls.Items);
        var (editor, editorCalls, _) = Basic(editor: 1, pick: 9);
        Assert.Equal(9u, RawWorldRightClick.Dispatch(new(InputCode.RightButton | InputCode.Control, 3, 4), editor));
        Assert.Contains("pick:3,4,1", editorCalls.Items);
        Assert.Contains("select:9,0,0", editorCalls.Items);
        Assert.Contains("follow:9", editorCalls.Items);
        var (controlOnly, controlCalls, _) = Basic(pick: 7);
        Assert.Equal(7u, RawWorldRightClick.Dispatch(new(InputCode.RightButton | InputCode.Control, 1, 2), controlOnly));
        Assert.Contains("pick:1,2,0", controlCalls.Items);
    }

    /// <summary>편집 취득은 선택과 따라가기를 수행하고 SID를 돌려준다.</summary>
    [Fact]
    public void EditorPickSelectsAndFollows()
    {
        var (hooks, calls, _) = Basic(editor: 1, pick: 12);
        Assert.Equal(12u, RawWorldRightClick.Dispatch(new(InputCode.RightButton, 8, 9), hooks));
        Assert.Equal(new[] { "mode", "pick:8,9,0", "editor", "select:12,0,0", "follow:12" }, calls.Items);
    }

    /// <summary>일반 취득은 초기화 없이 SID를 돌려준다.</summary>
    [Fact]
    public void WorldPickReturnsWithoutReset()
    {
        var (hooks, calls, _) = Basic(pick: 34);
        Assert.Equal(34u, RawWorldRightClick.Dispatch(new(InputCode.RightButton, 8, 9), hooks));
        Assert.DoesNotContain(calls.Items, item => item.StartsWith("select:"));
        Assert.DoesNotContain(calls.Items, item => item.StartsWith("highlight:"));
    }

    /// <summary>빈 곳 우클릭은 도전이 아니거나 PlayerKnown이 0일 때 선택을 초기화한다.</summary>
    [Fact]
    public void EmptyPickResetsUnlessChallengeKnown()
    {
        var (battle, battleCalls, _) = Basic(challenge: 0, known: 1, pick: 0);
        Assert.Equal(0u, RawWorldRightClick.Dispatch(new(InputCode.RightButton, 8, 9), battle));
        Assert.Contains("select:0,0,0", battleCalls.Items);
        var (unknown, unknownCalls, _) = Basic(challenge: 1, known: 0, pick: 0);
        Assert.Equal(0u, RawWorldRightClick.Dispatch(new(InputCode.RightButton, 8, 9), unknown));
        Assert.Contains("select:0,0,0", unknownCalls.Items);
        var (known, knownCalls, _) = Basic(challenge: 1, known: 1, pick: 0);
        Assert.Equal(0u, RawWorldRightClick.Dispatch(new(InputCode.RightButton, 8, 9), known));
        Assert.DoesNotContain(knownCalls.Items, item => item.StartsWith("select:"));
    }
}
