using System.Runtime.Versioning;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 세션의 공통 Host와 현재 TYPE·빔 색 owner에 불꽃 표시를 결합한다.
namespace Netstorm.Client.Tests;

/// <summary>합성 출력 장치로 실제 세션의 소유권과 원문 좌표 분배를 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>빔이 먼저 만든 색 토큰을 Streak가 빌리고 현재 카메라·TYPE을 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void SessionFieryTailSharesLightningOwnerAndUsesCurrentTypeAndCamera()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; scene.Visuals.BindCurrentView(new(0, 0, 1024, 768));
        int parent = session.BuildPlayerWorldHooks().Create!(158, 2), target = session.BuildPlayerWorldHooks().Create!(158, 2); LightningPosition(session, parent, 20, 20); LightningPosition(session, target, 35, 30);
        _ = session.AddWorldLightning((ushort)parent, (ushort)target, null); Assert.Equal(11, scene.Visuals.Lightning.Colors.Length);
        var frame = new FieryTailFrameState { Now = 2 }; var palette = new FieryTailFramePalette { Count = 11, Readable = Enumerable.Range(0, 12).Select(index => (uint)index).ToArray() }; var lines = new List<FieryTailLine>(); int streakPaletteBuilds = 0;
        session.BuildFieryTailWorldDevices(frame, palette, palette, new()
        {
            Lifetime = new() { Reserve = _ => true, CreatePalette = () => 1, BuildPalette = _ => { } }, Frame = new() { Invalidate = _ => { }, Line = lines.Add }, Release = _ => { },
        }, new() { Reserve = _ => true, CreatePalette = () => 2, BuildPalette = _ => streakPaletteBuilds++ });
        FieryTailVisualProcess fiery = Assert.IsType<FieryTailVisualProcess>(session.AddWorldFieryTail(parent)), streak = Assert.IsType<FieryTailVisualProcess>(session.AddWorldStreak(parent));
        Assert.Equal(11, session.Pool.Slot(fiery.Form())[10]); Assert.Equal(12, session.Pool.Slot(streak.Form())[10]); Assert.Equal(1u, fiery.Fields.Palette); Assert.Equal(2u, streak.Fields.Palette); Assert.Equal(0, streakPaletteBuilds); Assert.Same(streak, session.PlayerProcesses.FromForm(streak.Form()));
        session.GameAux.StreakProcessTypeBox.Value = 11; FieryTailVisualProcess changed = Assert.IsType<FieryTailVisualProcess>(session.AddWorldStreak(parent)); Assert.Equal(11, session.Pool.Slot(changed.Form())[10]); session.GameAux.StreakProcessTypeBox.Value = 12;
        RawCameraView.SetPixels(session.Gameplay.Camera.Snapshot, 17, -23); session.Kernel.RunFrame(); session.WorldRendering.DrawToken(streak.Fields.Registration.Token);
        Assert.Equal(10, lines.Count); Assert.All(lines, line => { Assert.Equal(295, line.X2); Assert.Equal(235, line.Y2); });
        FieryTailVisualSystem owner = session.WorldStreak; session.ReleaseLightningWorld(); Assert.Equal(0, session.WorldRendering.Size); Assert.Throws<InvalidOperationException>(() => session.AddWorldStreak(parent)); Assert.Throws<ObjectDisposedException>(() => owner.Add(parent));
    }

    /// <summary>Streak가 먼저 빔 색을 만들면 이후 빔도 같은 owner를 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void SessionStreakFirstInitializesSameLightningPaletteOwner()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; int parent = session.BuildPlayerWorldHooks().Create!(158, 2), target = session.BuildPlayerWorldHooks().Create!(158, 2); LightningPosition(session, parent, 20, 20); LightningPosition(session, target, 35, 30);
        var frame = new FieryTailFrameState(); var palette = new FieryTailFramePalette { Count = 11, Readable = new uint[12] }; int paletteBuilds = 0;
        session.BuildFieryTailWorldDevices(frame, palette, palette, new() { Lifetime = new() { Reserve = _ => true }, Frame = new() { Invalidate = _ => { }, Line = _ => { } }, Release = _ => { } }, new() { Reserve = _ => true, CreatePalette = () => 2, BuildPalette = token => { Assert.Equal(2u, token); paletteBuilds++; } });
        FieryTailVisualProcess streak = Assert.IsType<FieryTailVisualProcess>(session.AddWorldStreak(parent)); LightningVisualProcess beam = Assert.IsType<LightningVisualProcess>(session.AddWorldLightning((ushort)parent, (ushort)target, null).Process);
        Assert.Equal(1, paletteBuilds); Assert.Equal(2u, streak.Fields.Palette); Assert.Equal(streak.Fields.Palette, beam.Fields.Palette); Assert.Empty(scene.Visuals.Lightning.Colors.ToArray());
    }
}
