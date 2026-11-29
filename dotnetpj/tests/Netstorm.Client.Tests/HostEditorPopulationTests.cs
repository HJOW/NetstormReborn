using Netstorm.Client.Host;
using Netstorm.Core.Original;

// Native 섬 채우기의 실제 현재 임시TYPE·원문 로그와 준비/경계 실패의 부분 상태를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 장기 Surface/지형/단일 배치를 사용하며 아직 자동 checkpoint 완료로 확대하지 않는다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 임시TYPE가0/FFFFFFFF이면 실제 AddRandom의 로그 위치에 도달하고 후속 population·생산·삭제는 앞당기지 않는다.</summary>
    [Theory]
    [InlineData(0u)] [InlineData(uint.MaxValue)]
    public void EditorPopulationUsesCurrentTemporaryRoleAndPreservesLogFailure(uint role)
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            EditorObjectModes(session); PrepareEditorWorldTerrain(session, types, surface);
            _ = session.BuildEditorFortObjects(surface);
            session.GameAux.SecondTimerFactoryTypeBox.Value = role;
            uint random = session.Game.State(), crt = session.Crt.State(), free = session.Pool.FreeCount;
            int logs = 0;
            var error = Assert.Throws<IOException>(() => session.PopulateAlternateEditorFortIsland(surface, new(),
                () => throw new IOException("로그 뒤 생산 통지 선택 금지"), (level, text) =>
                {
                    Assert.Equal(0x1du, level); Assert.Equal("AddRandom: Invalid Type\n", text); logs++;
                    throw new IOException("선택된 실제 로그 중단");
                }));
            Assert.Equal("선택된 실제 로그 중단", error.Message); Assert.Equal(1, logs);
            Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(crt, session.Crt.State());
            Assert.False(session.EditorWorldLoaded); Assert.False(session.NativeLoaded); Assert.Equal(0u, surface.Storage.LoadingDepth);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>builder의원문-1진단과미준비실제지형은시계·배치/생성·World완료전에실패한다.</summary>
    [Fact]
    public void EditorPopulationRejectsInvalidBoundsAndUnpreparedTerrain()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            EditorObjectModes(session); uint random = session.Game.State();
            Assert.Contains("cRect.isValid()", Assert.Throws<InvalidOperationException>(() => session.PopulateAlternateEditorFortIsland(surface,
                new(new ChunkRect(-1, 1, 15, 15), 1), null, null)).Message);
            Assert.Contains("지형 바인딩", Assert.Throws<InvalidOperationException>(() => session.PopulateAlternateEditorFortIsland(surface, new(), null, null)).Message);
            Assert.Throws<ArgumentNullException>(() => session.PopulateAlternateEditorFortIsland(surface, null!, null, null));
            Assert.Equal(random, session.Game.State()); Assert.False(session.NativeLoaded); Assert.False(session.EditorWorldLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
