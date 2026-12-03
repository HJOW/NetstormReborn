using Netstorm.Client.Gump;
using Netstorm.Client.Host;

namespace Netstorm.Client.Tests; // 제품과 같은 자산/트리/TextGump의 메시지 수명 검증 영역이다.

/// <summary>기존 실제 UI 장면을 공유해 메시지의 실제 노드·그림·기한/반납을 확인한다.</summary>
public sealed partial class HostProductionWindowsTests
{
    /// <summary>실제 같은 UI에 현재 이름/모드/번역 입력만 연결한다.</summary>
    private static HostWarningMessages WarningOwner(Scene scene, Action sound, Func<bool>? suppressed = null, Func<string, string>? translate = null)
    {
        return new(scene.Menu.Tree, scene.Text, () => scene.Wall, sound, new()
        {
            Challenge = () => 0, PlayerName = _ => { }, PlayerText = _ => "Player\0"u8.ToArray(),
            Translate = translate ?? (value => value), GameTimeSeconds = () => 3661, Battle = () => true,
        }, suppressed ?? (() => false), () => { });
    }
    /// <summary>참가자 상태는 매번 현재 실제 보드를 찾아 종류5를 제거하고 종류3을 표시한다.</summary>
    [Fact]
    public void MetaParticipantStatusUsesCurrentActualWarningBoard()
    {
        using var scene = new Scene(); using var first = WarningOwner(scene, () => { }); using var second = WarningOwner(scene, () => { });
        HostWarningMessages current = first; int reads = 0;
        // UI 교체 후에도 같은 getter가 현재 보드를 선택한다.
        HostWarningMessages Current() { reads++; return current; }
        ClientMetaParticipantStatus.Set(Current, 5, 2, true);
        var old = Assert.IsType<MessageBoardRecord>(first.Lookup(first.Serials[0]));
        Assert.Equal(5, old.Kind); Assert.Equal(2, old.Player); Assert.Equal(0, old.Parameter);
        current = second; ClientMetaParticipantStatus.Set(Current, 3, 2, true);
        var added = Assert.IsType<MessageBoardRecord>(second.Lookup(second.Serials[0]));
        Assert.Equal(3, added.Kind); Assert.Equal(2, added.Player); Assert.Equal(0, added.Parameter);
        ClientMetaParticipantStatus.Set(Current, 3, 2, false);
        Assert.Null(second.Lookup(added.Serial)); Assert.NotNull(first.Lookup(old.Serial)); Assert.Equal(3, reads);
    }
    /// <summary>같은 기반 노드·글꼴·StyleText로 생성/부착/그리기하고 실제 만료/조각 반납을 실행한다.</summary>
    [Fact]
    public void ActualWarningUsesSharedTextPixelsIdleAndDeferredDeletion()
    {
        using var scene = new Scene(); scene.Wall = 0; var tree = scene.Menu.Tree; int sounds = 0; using var warnings = WarningOwner(scene, () => sounds++);
        uint beforeCount = tree.Create.Count; int beforeFragments = scene.Text.Fragments.Fragments.Count; Assert.Equal(uint.MaxValue, warnings.Serials[0]); Assert.Empty(tree.OwnedNodes(warnings));
        scene.Drawing.Draw(); byte[] before = scene.Pixels(); warnings.Add("Warning"); uint serial = warnings.Serials[0]; MessageBoardRecord record = Assert.IsType<MessageBoardRecord>(warnings.Lookup(serial)); MessageGumpNode node = warnings.Node(record.Token)!;
        Assert.Same(node, tree.Node(record.Token)); Assert.IsAssignableFrom<TextGumpNode>(node); Assert.Equal(MessageGump.PatchVtable, node.Vtable); Assert.Equal(1, sounds); Assert.Equal("Warning", warnings.Source(record.Token)); Assert.NotEqual(0u, node.Head); Assert.Equal(tree.Create.Entries[0], node.Parent); Assert.Equal((float)(tree.Create.ScreenWidth - (int)node.BaseWidth), node.X); Assert.Equal(0f, node.Y); Assert.Equal(10, node.Deadline);
        Assert.True(scene.Text.Fragments.Fragments.Count > beforeFragments); scene.Drawing.Draw(); byte[] after = scene.Pixels(); Assert.NotEqual(before, after);
        scene.Wall = 9.99; tree.Frame.Idle(); Assert.NotNull(warnings.Lookup(serial)); scene.Wall = 10; tree.Frame.Idle(); Assert.Null(warnings.Lookup(serial)); Assert.NotEqual(0u, node.Flags & 0x10000); Assert.Same(node, tree.Node(record.Token)); Assert.Equal(serial, warnings.Serials[0]);
        tree.Lifetime.Cleanup(); Assert.Null(tree.Node(record.Token)); Assert.Equal(beforeCount, tree.Create.Count); Assert.Equal(beforeFragments, scene.Text.Fragments.Fragments.Count);
    }
    /// <summary>같은20칸의 가득 참/중복·기한0/NULL·선택 억제와 stale 재사용을 실제 트리에서 확인한다.</summary>
    [Fact]
    public void ActualWarningBoardKeepsSuppressionCapacityAndStaleSlots()
    {
        using var scene = new Scene(); var tree = scene.Menu.Tree; bool suppressed = true; int sounds = 0; using var warnings = WarningOwner(scene, () => sounds++, () => suppressed);
        warnings.Add("suppressed"); Assert.Equal(uint.MaxValue, warnings.Serials[0]); Assert.Empty(tree.OwnedNodes(warnings));
        warnings.PauseStatus(true); uint pauseSerial = warnings.Serials[0]; uint pause = warnings.Lookup(pauseSerial)!.Value.Token; Assert.Equal(0, warnings.Node(pause)!.Deadline); Assert.Equal(0, sounds);
        warnings.PauseStatus(false); tree.Lifetime.Cleanup(); Assert.Null(tree.Node(pause)); suppressed = false; warnings.AddNull(); uint nullToken = warnings.Lookup(warnings.Serials[0])!.Value.Token; Assert.Equal("(null)", warnings.Source(nullToken)); warnings.Close(); Assert.Empty(tree.OwnedNodes(warnings));
        // 원문17은 중복에서 멈추지 않고 실제20칸을 채우며21번째는 노드를 만들지 않는다.
        for (int index = 0; index < 20; index++) warnings.Add("same");
        Assert.Equal(20, tree.OwnedNodes(warnings).Length); uint count = tree.Create.Count; int beforeSounds = sounds; warnings.Add("overflow"); Assert.Equal(count, tree.Create.Count); Assert.Equal(beforeSounds, sounds); warnings.Remove(12, 0, 0); Assert.Equal(count, tree.Create.Count);
        uint[] oldSerials = warnings.Serials.ToArray(); warnings.Close(); Assert.Empty(tree.OwnedNodes(warnings)); Assert.Equal(oldSerials, warnings.Serials.ToArray()); warnings.Add(""); Assert.Single(tree.OwnedNodes(warnings)); Assert.NotEqual(oldSerials[0], warnings.Serials[0]); Assert.Equal("", warnings.Source(warnings.Lookup(warnings.Serials[0])!.Value.Token));
    }
    /// <summary>생성 중 번역 실패는 같은 Text/노드/조각을 반납하고 다른 UI와 메시지 표 접두를 보존한다.</summary>
    [Fact]
    public void ActualWarningConstructionFailureReleasesSharedText()
    {
        using var scene = new Scene(); var tree = scene.Menu.Tree; uint count = tree.Create.Count; int fragments = scene.Text.Fragments.Fragments.Count;
        using var warnings = WarningOwner(scene, () => { }, translate: _ => throw new IOException("원문 번역 실패"));
        Assert.Throws<IOException>(() => warnings.Add("warning")); Assert.Empty(tree.OwnedNodes(warnings)); Assert.Equal(count, tree.Create.Count); Assert.Equal(fragments, scene.Text.Fragments.Fragments.Count); Assert.All(warnings.Serials.ToArray(), serial => Assert.Equal(0u, serial));
    }
    /// <summary>반납 뒤 생성은 거부하며 현재 다른 Text UI 노드는 보존한다.</summary>
    [Fact]
    public void ActualWarningDisposePreservesOtherUiAndRejectsReuse()
    {
        using var scene = new Scene(); var tree = scene.Menu.Tree; uint[] old = tree.Create.Entries.Where(token => token != 0).ToArray(); var warnings = WarningOwner(scene, () => { }); warnings.GameTimeStatus(); Assert.Single(tree.OwnedNodes(warnings)); warnings.Dispose(); Assert.Empty(tree.OwnedNodes(warnings)); Assert.Throws<ObjectDisposedException>(() => warnings.Add("after")); Assert.All(old, token => Assert.NotNull(tree.Node(token))); warnings.Dispose();
    }
}
