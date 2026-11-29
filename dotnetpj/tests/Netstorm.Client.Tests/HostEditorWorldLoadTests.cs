using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 실제 Session의 World 적재 시작/기존 Fort 호출/Graph 뒤 종료와 부분 실패를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>독립 callback 입력으로 실제 RawFortWorldLoad의 순서를 실행하며 NativeLoaded는 공개하지 않는다.</summary>
public sealed partial class HostSharedSurfaceStorageTests
{
    /// <summary>같은 Pool/지도/섬과120BYTE 입력을 쓰는 원문 Fort 부모다. 선택된 순서/실패만 관측한다.</summary>
    internal static RawFortWorldLoad EditorLoadParent(HostSession session, List<string> order, string? fail = null)
    {
        var islands = session.BuildIslands(new()
        {
            Assertion = reason => throw new IOException($"독립 적재의 예상 밖 섬 진단:{reason}"),
            SetResidenceOwner = (_, _) => throw new IOException("독립 적재에서 거주 구역 선택 금지"),
        });
        return new(session.Pool, session.World, islands, session.WorldFrames, () => 87, () => 1, () => 127,
            () => session.Templates.SerializationGlobals.LoadingDepth, value => session.Templates.SerializationGlobals.LoadingDepth = value,
            new()
            {
                TemplatePresent = _ => true,
                Territory = _ => { var stream = new FortTerritoryStream(); stream.Set(new byte[120], 0, 120); return stream; },
                CurrentTemplate = _ => new FortTemplate(),
                Assertion = reason => throw new IOException($"독립 적재의 예상 밖 Territory 진단:{reason}"),
                LoadingDepthChanged = session.SetWorldLoadingDepth,
                BuilderAssertion = reason => throw new IOException($"독립 적재의 예상 밖 Builder 진단:{reason}"),
                Generate = (_, _) => { order.Add("generate"); if (fail == "fort") throw new IOException("선택된 Fort 실패"); },
                Objects = (_, _) => order.Add("objects"), Money = (_, _) => order.Add("money"),
                Badges = (_, _) => order.Add("badges"), Technology = (_, _) => order.Add("technology"),
                PopulateIsland = (_, _) => order.Add("populate"),
                RebuildGraph = mode => { Assert.False(mode); order.Add("graph"); if (fail == "graph") throw new IOException("선택된 Graph 실패"); },
            });
    }

    /// <summary>같은 장기 깊이/장부에서 전체 Fort의 네 자식과 Graph를 실행한 뒤 World만 완료한다.</summary>
    [Fact]
    public void EditorWorldRunsActualParentBetweenBeginAndFinishWithoutPublishingSource()
    {
        var (surface, templates) = Owner(true);
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        try
        {
            List<string> order = []; var parent = EditorLoadParent(session, order);
            Assert.True(session.TakeEditorWorldChanged()); Assert.False(session.TakeEditorWorldChanged());
            session.LoadExistingEditorWorld(parent, () =>
            {
                Assert.True(session.EditorWorldLoading); Assert.False(session.EditorWorldLoaded);
                Assert.True(surface.Storage.PostPopState.GraphsEnabled); Assert.Equal(1u, templates.SerializationGlobals.LoadingDepth);
                order.Add("before"); templates.SerializationGlobals.LoadingDepth = 23;
            });
            Assert.Equal(new[] { "before", "generate", "objects", "money", "badges", "technology", "graph" }, order);
            Assert.False(session.EditorWorldLoading); Assert.True(session.EditorWorldLoaded); Assert.True(session.TakeEditorWorldChanged());
            Assert.Equal(0u, surface.Storage.LoadingDepth); Assert.Equal(17u, session.Game.State()); Assert.Equal(23u, session.Crt.State()); Assert.False(session.NativeLoaded);
            Assert.Throws<InvalidOperationException>(() => session.LoadExistingEditorWorld(parent, () => throw new IOException("중복 준비 선택 금지")));
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>외곽·Fort·Graph 중단은 현재 깊이와 선행 효과를 남기고 같은 World의 중복 시도를 막는다.</summary>
    [Theory]
    [InlineData("before")] [InlineData("fort")] [InlineData("graph")]
    public void EditorWorldFailurePreservesStartedStateAndCurrentDepth(string fail)
    {
        var (surface, templates) = Owner(true);
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        try
        {
            List<string> order = []; var parent = EditorLoadParent(session, order, fail);
            Assert.True(session.TakeEditorWorldChanged());
            Assert.Throws<IOException>(() => session.LoadExistingEditorWorld(parent, () =>
            {
                order.Add("before"); templates.SerializationGlobals.LoadingDepth = 23;
                if (fail == "before") throw new IOException("선택된 외곽 실패");
            }));
            Assert.True(session.EditorWorldLoading); Assert.False(session.EditorWorldLoaded); Assert.False(session.TakeEditorWorldChanged());
            Assert.True(surface.Storage.PostPopState.GraphsEnabled); Assert.Equal(23u, surface.Storage.LoadingDepth); Assert.False(session.NativeLoaded);
            Assert.Equal(fail == "before" ? "before" : fail == "fort" ? "generate" : "graph", order[^1]);
            Assert.Throws<InvalidOperationException>(() => session.LoadExistingEditorWorld(parent, () => throw new IOException("실패 재시도 준비 선택 금지")));
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>다른 Pool/누락 준비는 시작 latch·깊이 쓰기 전에 거부한다.</summary>
    [Fact]
    public void EditorWorldRejectsForeignParentAndMissingPreparationBeforeBegin()
    {
        var (surface, templates) = Owner(true);
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        var other = new HostSession(new(), new(31), new(37));
        try
        {
            var foreign = EditorLoadParent(other, []); var parent = EditorLoadParent(session, []);
            Assert.Throws<ArgumentException>(() => session.LoadExistingEditorWorld(foreign, () => throw new IOException("다른 Pool의 준비 선택 금지")));
            Assert.Throws<ArgumentNullException>(() => session.LoadExistingEditorWorld(parent, null!));
            Assert.False(session.EditorWorldLoading); Assert.False(session.EditorWorldLoaded); Assert.Equal(0u, surface.Storage.LoadingDepth);
            session.LoadExistingEditorWorld(parent, () => Assert.Equal(1u, surface.Storage.LoadingDepth)); Assert.True(session.EditorWorldLoaded);
        }
        finally { other.ReleasePlayerRecordViews(); session.ReleasePlayerRecordViews(); }
    }
}
