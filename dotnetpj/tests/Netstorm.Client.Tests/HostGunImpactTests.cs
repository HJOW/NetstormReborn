using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 보호 anim 자산·Native 장기 정기·공간/장부·종속 삭제를 함께 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 실제 Session 시각 효과의 생산부터 마지막 프레임 삭제까지 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>공통 삭제 장치를 갖춘 공유 Native에서 실제22프레임과 Regular/자산 반납·통계/해시 제거를 확인한다.</summary>
    [Fact]
    public void GunImpactUsesActualFactoryFramesAndNativeDeletion()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            session.BuildWorldDeletionRootDevices(); uint free = session.Pool.FreeCount, random = session.Game.State(); int baseline = session.Kernel.Size();
            session.BuildGunImpactDevices(); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(baseline, session.Kernel.Size());
            Assert.Same(session.WorldLoginEnd, session.WorldGunImpactState.SharedSuppressedTime); Assert.Throws<InvalidOperationException>(() => session.BuildGunImpactDevices());
            session.WorldLoginEnd.Value = 17.25; session.EmitGunImpact(50.5f, 50.5f, 3, .02f); Assert.Equal(free, session.Pool.FreeCount);
            session.WorldLoginEnd.Value = 0; int anim = session.Pool.FirstFree(true); uint count = session.TotalMade.GlobalCounts[160];
            session.PlayerProcessClock.Now = 10; session.EmitGunImpact(50.5f, 50.5f, 3, .02f);
            Assert.Equal(160, session.Pool.Slot(anim)[10]); Assert.Equal(0x509758u, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(anim)));
            Assert.Equal(baseline + 1, session.Kernel.Size()); Assert.Equal(count + 1, session.TotalMade.GlobalCounts[160]);
            RegularProcess? regular = session.PlayerProcesses.FindEvent(anim, 3); Assert.NotNull(regular); int form = regular.Form();
            var run = session.WorldFrames[160].Run((byte)'D'); Assert.Equal(66, run.First); Assert.Equal(22, run.Count);
            // 실제 Kernel과 같은 double 시계로 현재22프레임의 예약을 순서대로 실행한다.
            for (int index = 0; index < run.Count; index++)
            {
                session.PlayerProcessClock.Now = regular.Time(); session.Kernel.RunFrame();
                Assert.Equal((uint)index + 1, regular.Count()); Assert.Equal(run.First + index, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(anim)[36..]));
            }
            session.PlayerProcessClock.Now = regular.Time(); session.Kernel.RunFrame();
            Assert.Equal(baseline, session.Kernel.Size()); Assert.Null(session.PlayerProcesses.FromForm(form));
            Assert.NotEqual(0, session.Pool.Slot(anim)[11] & 3); Assert.NotEqual(0, session.Pool.Slot(form)[11] & 3); Assert.Equal(count, session.TotalMade.GlobalCounts[160]);
            // 삭제된 부모와 종속 Form이 실제 네 해시에 남지 않아야 한다.
            for (int level = 0; level < 4; level++) Assert.DoesNotContain(surface.Storage.Hash.Entries(level).ToArray(), sid => sid == anim || sid == form);
            Assert.Equal(random, session.Game.State());
        }
        finally { session.ReleasePlayerRecordViews(); }
        Assert.Throws<ObjectDisposedException>(() => session.EmitGunImpact(50, 50, 3, .02f)); Assert.Throws<ObjectDisposedException>(() => session.WorldGunImpactState);
    }
}
