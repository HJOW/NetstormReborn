using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Scripting;

// Edit 목록의 이전·다음 창 이동 행 소비를 입력 분배와 실제 선택기에서 검증한다.
// 2026-11-26 1.043에서 WP-5c Edit 목록 스크롤 확인용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>스크롤 이동 행의 창 이동·캐시 유지·재표시를 대조한다.</summary>
public sealed class FortScrollRootTests
{
    /// <summary>이름 owner에서 무효화한 캐시를 실제 목록이 다시 만들고 HTML의 키 선택도 같은 9BYTE에 전달한다.</summary>
    [Fact]
    public void EditorCatalogUsesNameOwnersDirtyCacheAndFileSpec()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        using var temp = new EditorTempRoot(); var startup = new HostStartupScene(data); var names = new ClientFortGlobals();
        startup.Configuration.Set("fortSpec", "missing-owner-test/{local.1}.fort");
        using var selection = new HostEditorSelection(startup, new ScriptStringRing(), _ => { },
            workspace: new EditorCatalogWorkspace(startup.Files, temp.Work), fortNames: names);
        Assert.Same(names.Catalog, selection.Catalog.State); Assert.Same(names.FileSpec, selection.Catalog.FileSpec);
        names.Catalog.Names[0] = "Cached"; names.Catalog.Count = 1; names.Catalog.Dirty = 0;
        Assert.Equal(1, selection.Catalog.List.Refresh(2)); Assert.Equal("Cached", names.Catalog.Names[0]);
        // 이름 변경과 같은 장기 dirty 쓰기가 다음 목록 조회에서 오래된 캐시를 제거해야 한다.
        names.Catalog.Dirty++;
        Assert.Equal(0, selection.Catalog.List.Refresh(2)); Assert.Equal(0, names.Catalog.Count); Assert.Equal(0u, names.Catalog.Dirty);
        ReadOnlyMemory<byte> key = names.FileSpec.Buffer;
        selection.Catalog.SelectFileSpec(true); Assert.Equal("SOLOSpec", names.SelectedFileSpec());
        selection.Catalog.SelectFileSpec(false); Assert.Equal("fortSpec", names.SelectedFileSpec());
        Assert.Equal(key, selection.Catalog.FileSpec.Buffer); Assert.Equal(int.MaxValue, names.Catalog.Limit);
    }

    /// <summary>기존 Edit 문자열/Native Memory/이름 조회가 같은 장기 UTF-8 할당을 양방향으로 공유한다.</summary>
    [Fact]
    public void EditorNamesBorrowNativeMemoryAndPreserveTails()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        using var temp = new EditorTempRoot(); var startup = new HostStartupScene(data); var strings = new ScriptStringRing(); var names = new ClientFortGlobals();
        using (var selection = new HostEditorSelection(startup, strings, _ => { }, workspace: new EditorCatalogWorkspace(startup.Files, temp.Work), fortNames: names))
        {
            Assert.Same(names, selection.FortNames); selection.CurrentName = "한글";
            Assert.Equal("한글", names.Current()); byte[] before = names.CurrentMemory.ToArray();
            selection.CurrentName = "x"; Assert.Equal((byte)'x', names.CurrentBytes()[0]); Assert.Equal(0, names.CurrentBytes()[1]);
            Assert.Equal(before[2..], names.CurrentMemory.Span[2..].ToArray());
            names.CurrentMemory.Span[0] = 0; Assert.Equal("", selection.CurrentName);
            selection.State.Mode = 2; uint token = strings.Store("MapName");
            Assert.True(selection.Dispatch(new(FortSelection.ReadFort, unchecked((int)token), unchecked((int)token))));
            Assert.Equal("MapName", names.Pending()); names.PendingMemory.Span[0] = 0; Assert.Equal("", selection.PendingName);
            before = names.CurrentMemory.ToArray();
            Assert.Throws<ArgumentOutOfRangeException>(() => selection.CurrentName = new string('한', 86)); Assert.Equal(before, names.CurrentMemory.ToArray());
            selection.CurrentName = "한\0무시"; Assert.Equal("한", names.Current());
        }
        Assert.Equal("한", names.Current());
    }
    /// <summary>이동 행 인자를 돌려주는 해석 장치와 기록한 이동량을 만든다.</summary>
    private static (FortSelectionHooks Hooks, List<int> Deltas) ScrollHooks(string resolved)
    {
        var deltas = new List<int>();
        return (new FortSelectionHooks { ResolveString = _ => resolved, ScrollMapList = delta => deltas.Add(delta) }, deltas);
    }

    /// <summary>이전·다음 이동량은 목록 창에 그대로 전달된다.</summary>
    [Theory]
    [InlineData("-50", -50)]
    [InlineData("50", 50)]
    public void ScrollMapListForwardsDeltaToListWindow(string text, int expected)
    {
        var (hooks, deltas) = ScrollHooks(text);
        Assert.True(FortSelection.Dispatch(new(FortSelection.ScrollMapList, 0, 7), new FortSelectionGlobals(), hooks));
        Assert.Equal([expected], deltas);
    }

    /// <summary>숫자가 아닌 이동 인자와 떼기 입력은 소비하지 않는다.</summary>
    [Fact]
    public void ScrollMapListRejectsNonNumericAndRelease()
    {
        var (hooks, deltas) = ScrollHooks("다음");
        Assert.False(FortSelection.Dispatch(new(FortSelection.ScrollMapList, 0, 7), new FortSelectionGlobals(), hooks));
        Assert.False(FortSelection.Dispatch(new(FortSelection.ScrollMapList | InputCode.Release, 0, 7), new FortSelectionGlobals(), hooks));
        Assert.Empty(deltas);
    }

    /// <summary>이동 효과 미연결은 명시 실패한다.</summary>
    [Fact]
    public void ScrollMapListWithoutHookFailsExplicitly()
    {
        var hooks = new FortSelectionHooks { ResolveString = _ => "50" };
        Assert.Throws<InvalidOperationException>(() => FortSelection.Dispatch(new(FortSelection.ScrollMapList, 0, 7), new FortSelectionGlobals(), hooks));
    }

    /// <summary>실제 선택기의 이동 행은 목록 창을 옮기고 같은 캐시로 다시 표시한다.</summary>
    [Fact]
    public void EditorScrollMovesWindowAndKeepsCache()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        using var temp = new EditorTempRoot();
        Directory.CreateDirectory(temp.Source);
        var customMaps = Path.Combine(temp.Root, "CustomMaps");
        using var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), customMaps);
        var startup = new HostStartupScene(data);
        var strings = new ScriptStringRing();
        var tells = new List<string>();
        using var selection = new HostEditorSelection(startup, strings, tells.Add, workspace: workspace);
        uint forward = strings.Store("50");
        Assert.True(selection.Dispatch(new(FortSelection.ScrollMapList, 0, unchecked((int)forward))));
        Assert.Equal(50, selection.Catalog.State.WindowFirst);
        Assert.True(selection.Catalog.State.KeepCache);
        Assert.Equal(["LoadEditable"], tells);
        uint backward = strings.Store("-50");
        Assert.True(selection.Dispatch(new(FortSelection.ScrollMapList, 0, unchecked((int)backward))));
        Assert.Equal(0, selection.Catalog.State.WindowFirst);
        Assert.True(selection.Catalog.State.KeepCache);
        Assert.Equal(["LoadEditable", "LoadEditable"], tells);
        // 0 아래로는 내려가지 않는다.
        uint underflow = strings.Store("-50");
        Assert.True(selection.Dispatch(new(FortSelection.ScrollMapList, 0, unchecked((int)underflow))));
        Assert.Equal(0, selection.Catalog.State.WindowFirst);
    }
}
