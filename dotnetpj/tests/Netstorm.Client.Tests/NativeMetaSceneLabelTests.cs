using Netstorm.Client;
using Netstorm.Client.Gump;

// 구역 이름표의 선택·진단·현재 크기와 실패 접두를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 구역 이름표의 부분 효과 검사다.</summary>
public sealed class NativeMetaSceneLabelTests
{
    /// <summary>할당 실패와 기존 일련번호 진단 뒤의 원본 호출 순서를 보존한다.</summary>
    [Fact]
    public void SelectionPreservesAllocationAndReturningAssertion()
    {
        var events = new List<string>();
        var hooks = new NativeMetaSceneLabelHooks
        {
            CreateText = () => { events.Add("create"); return 0; },
            FindSerial = serial => { events.Add($"find:{serial}"); return 0; },
            Assertion = (expression, file, line) => { Assert.Equal("tg[0] != NULL", expression); Assert.Equal(".\\Metadisplay.cpp", file); Assert.Equal(0x6bfu, line); events.Add("assert"); },
            Push = token => events.Add($"push:{token}"), ClearText = token => events.Add($"clear:{token}"),
        };
        Assert.Equal(0u, NativeMetaSceneLabel.Select(0, "", 0, hooks));
        Assert.Equal(0u, NativeMetaSceneLabel.Select(19, "tg[0] != NULL", 0x6bf, hooks));
        Assert.Equal(new[] { "create", "find:19", "assert", "push:0", "clear:0" }, events);
    }

    /// <summary>참조가 바꾼 노드 크기와 현재 부모를 읽고 부착 복귀 뒤 깊이를 쓴다.</summary>
    [Fact]
    public void AttachmentUsesCurrentNodeAndPreservesFailurePrefix()
    {
        var node = new GumpCreateNode { BaseWidth = 1, BaseHeight = 1, Depth = 7 };
        var events = new List<string>();
        var hooks = new NativeMetaSceneLabelHooks
        {
            FitText = (token, x, y) => { events.Add($"fit:{token}:{x}:{y}"); node.BaseWidth = 20; node.BaseHeight = 8; },
            Gump = token => { events.Add($"gump:{token}"); return node; },
            Reference = (token, sid) => { events.Add($"ref:{token}:{sid}"); Assert.NotEqual(0u, node.Flags & 0x20000); node.BaseWidth = 30; },
            Attach = (token, x, y, parent, mode) => { events.Add($"attach:{token}:{parent}:{mode}"); Assert.Equal(-15, x); Assert.Equal(-4, y); node.Depth = 55; },
        };
        NativeMetaSceneLabel.Attach(4, 9, true, () => { events.Add("parent"); return 11; }, hooks);
        Assert.Equal(19u, node.Depth);
        Assert.Equal(new[] { "fit:4:0:0", "gump:4", "ref:4:9", "parent", "attach:4:11:0" }, events);
        node.Flags = 0; node.Depth = 7;
        var failed = new NativeMetaSceneLabelHooks { FitText = (_, _, _) => { }, Gump = _ => node, Reference = (_, _) => throw new InvalidOperationException("참조 실패") };
        Assert.Throws<InvalidOperationException>(() => NativeMetaSceneLabel.Attach(4, 9, false, () => 0, failed));
        Assert.NotEqual(0u, node.Flags & 0x20000);
        Assert.Equal(7u, node.Depth);
    }
}
