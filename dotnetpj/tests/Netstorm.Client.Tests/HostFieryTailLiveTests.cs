using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 세션·공유 COL과 8비트 화면에 불꽃과 Streak를 결합한다.
namespace Netstorm.Client.Tests;

/// <summary>제품의 공통 Host·색 메모리·현재 카메라·화면 출력을 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>빔이 먼저 만든 실제 색을 Streak가 빌리고 현재 TYPE과 화면에 반영한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void SessionFieryTailSharesLightningOwnerAndUsesCurrentTypeAndCamera()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; scene.Visuals.SetView(17, -23, new(0, 0, 1024, 768)); scene.Visuals.PrepareFrame(2, 1);
        int parent = session.BuildPlayerWorldHooks().Create!(158, 2), target = session.BuildPlayerWorldHooks().Create!(158, 2); LightningPosition(session, parent, 20, 20); LightningPosition(session, target, 35, 30);
        _ = session.AddWorldLightning((ushort)parent, (ushort)target, null); Assert.Equal(11, scene.Visuals.Lightning.Colors.Length);
        FieryTailVisualProcess fiery = Assert.IsType<FieryTailVisualProcess>(session.AddWorldFieryTail(parent)), streak = Assert.IsType<FieryTailVisualProcess>(session.AddWorldStreak(parent));
        Assert.Equal(11, session.Pool.Slot(fiery.Form())[10]); Assert.Equal(12, session.Pool.Slot(streak.Form())[10]); Assert.Equal(1u, fiery.Fields.Palette); Assert.Equal(2u, streak.Fields.Palette); Assert.Same(streak, session.PlayerProcesses.FromForm(streak.Form()));
        session.GameAux.StreakProcessTypeBox.Value = 11; FieryTailVisualProcess changed = Assert.IsType<FieryTailVisualProcess>(session.AddWorldStreak(parent)); Assert.Equal(11, session.Pool.Slot(changed.Form())[10]); session.GameAux.StreakProcessTypeBox.Value = 12;
        session.Kernel.RunFrame(); Assert.Equal(10, streak.Fields.Total); byte fill = unchecked((byte)(scene.Visuals.Lightning.StreakPalette.Readable.Span[11] + 1)); byte[] pixels = scene.Screen.Lock(); pixels.AsSpan().Fill(fill); byte[] before = pixels.ToArray(); scene.Screen.Unlock(); scene.Visuals.DrawCollected(streak.Fields.Registration.Token, new(0, 0, 1024, 768)); byte[] after = scene.Screen.Lock().ToArray(); scene.Screen.Unlock(); Assert.NotEqual(before, after);
        FieryTailVisualSystem owner = session.WorldStreak; session.ReleaseLightningWorld(); Assert.Equal(0, session.WorldRendering.Size); Assert.Throws<InvalidOperationException>(() => session.AddWorldStreak(parent)); Assert.Throws<ObjectDisposedException>(() => owner.Add(parent));
    }

    /// <summary>Streak가 먼저 실제 빔 색을 만들면 이후 빔도 같은 저장소를 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void SessionStreakFirstInitializesSameLightningPaletteOwner()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; int parent = session.BuildPlayerWorldHooks().Create!(158, 2), target = session.BuildPlayerWorldHooks().Create!(158, 2); LightningPosition(session, parent, 20, 20); LightningPosition(session, target, 35, 30);
        FieryTailVisualProcess streak = Assert.IsType<FieryTailVisualProcess>(session.AddWorldStreak(parent)); Assert.Equal(11, scene.Visuals.Lightning.Colors.Length); LightningVisualProcess beam = Assert.IsType<LightningVisualProcess>(session.AddWorldLightning((ushort)parent, (ushort)target, null).Process);
        Assert.Equal(2u, streak.Fields.Palette); Assert.Equal(streak.Fields.Palette, beam.Fields.Palette); Assert.Equal(11, scene.Visuals.Lightning.StreakPalette.Count); Assert.Equal(12, scene.Visuals.Lightning.StreakPalette.Readable.Length);
    }
}
