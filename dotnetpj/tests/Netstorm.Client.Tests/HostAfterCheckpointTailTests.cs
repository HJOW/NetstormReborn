using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// H-1f1a 관문 뒤 기존 AfterCheckpoint tail의 실제 분기를 검증한다.
namespace Netstorm.Client.Tests;

// H-1f1c1 UI/tail 묶음을 검사한다. 2026-12-02 H-1f1c에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>4x2 화면으로 입력과 프레임 구동기만 갖춘 최소 게임 객체를 만든다.</summary>
    private static ClientHostGame MinimalGame()
    {
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        var options = HostOptions.Parse([]);
        return new ClientHostGame(driver, options);
    }

    /// <summary>제품 꼬리 묶음은 여섯 장치를 모두 채우고 미연결은 명시 실패로 둔다. 2026-12-02 H-1f1c에서 추가됐다.</summary>
    [Fact]
    public void ProductTailDevicesExposeRealLookupAndExplicitFallbacks()
    {
        using var game = MinimalGame();
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        ExistingEditorAfterCheckpointEffects devices = game.NativeAfterCheckpointTailEffects(startup);
        Assert.NotNull(devices.Hud);
        Assert.NotNull(devices.WallSeconds);
        Assert.NotNull(devices.RequestMusic);
        Assert.NotNull(devices.FortPalette);
        Assert.NotNull(devices.IslandCount);
        Assert.NotNull(devices.BattleOver);
        var battleOver = Assert.Throws<InvalidOperationException>(() => devices.BattleOver!());
        Assert.Contains("R6", battleOver.Message);
        var islands = Assert.Throws<InvalidOperationException>(() => devices.IslandCount!());
        Assert.Contains("미션 Session", islands.Message);
    }

    /// <summary>제품 꼬리 처리 시험에 쓸 장면, 전역 상태, 입력 큐, 호출 기록을 만든다.</summary>
    [SupportedOSPlatform("windows")]
    private static (BombStrikeContext Scene, ClientLocalStateGlobals Globals, InputQueue Input, List<string> Calls) TailScene(uint current)
    {
        var scene = new BombStrikeContext();
        var globals = scene.Session.LocalState;
        BinaryPrimitives.WriteUInt32LittleEndian(globals.State.Current.Span, current);
        var input = new InputQueue();
        return (scene, globals, input, []);
    }

    /// <summary>현재3이면 섬 조회·AddIsland 없이 HUD·음악·팔레트를 실행하고 다음을 4로 둔다. 2026-12-02 H-1f1c에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void TailReturnsAfterHudMusicPaletteOnState3()
    {
        if (!OperatingSystem.IsWindows()) return;
        var context = TailScene(3);
        using var scene = context.Scene; var (globals, input, calls) = (context.Globals, context.Input, context.Calls);
        scene.Session.BuildTerrainBinding(scene.Types, scene.Session.TerrainDiagnostics, new IslandRuntimeHooks { SetResidenceOwner = (_, _) => { }, Assertion = _ => { } });
        ExistingEditorAfterCheckpoint.Apply(globals, input, new()
        {
            Hud = command => calls.Add($"hud:{command}"),
            WallSeconds = () => 0,
            RequestMusic = name => calls.Add($"music:{name}"),
            FortPalette = () => calls.Add("palette"),
            IslandCount = static () => throw new InvalidOperationException("현재3에서 섬 조회 금지"),
            BattleOver = static () => throw new InvalidOperationException("현재3에서 전투 종료 금지"),
        });
        Assert.Contains($"hud:{globals.HudModeCommand.Value}", calls);
        Assert.Contains("music:ser22.mus", calls);
        Assert.Contains("palette", calls);
        Assert.Equal(4u, BinaryPrimitives.ReadUInt32LittleEndian(globals.State.Next.Span));
        Assert.True(input.Empty);
    }

    /// <summary>빈 섬이면 AddIsland를 예약하고 섬이 있으면 조용히 돌아간다. 2026-12-02 H-1f1c에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void TailPushesAddIslandOnlyWhenNoIslands()
    {
        if (!OperatingSystem.IsWindows()) return;
        var context = TailScene(1);
        using var scene = context.Scene; var (globals, input, calls) = (context.Globals, context.Input, context.Calls);
        scene.Session.BuildTerrainBinding(scene.Types, scene.Session.TerrainDiagnostics, new IslandRuntimeHooks { SetResidenceOwner = (_, _) => { }, Assertion = _ => { } });
        uint real = scene.Session.TerrainBinding!.Islands.Count();
        ExistingEditorAfterCheckpoint.Apply(globals, input, new()
        {
            Hud = command => calls.Add($"hud:{command}"),
            WallSeconds = () => 0,
            RequestMusic = name => calls.Add($"music:{name}"),
            FortPalette = () => calls.Add("palette"),
            IslandCount = () => scene.Session.TerrainBinding!.Islands.Count(),
            BattleOver = static () => throw new InvalidOperationException("현재1에서 전투 종료 금지"),
        });
        Assert.Equal(real, scene.Session.TerrainBinding!.Islands.Count());
        if (real == 0)
        {
            Assert.False(input.Empty);
            var queued = input.Pop(false);
            Assert.Equal(globals.AddIslandCommand.Value, queued.Code);
            Assert.True(input.Empty);
        }
        else Assert.True(input.Empty);
    }

    /// <summary>현재6이면 전투 종료 안내를 실행하고 음악 뒤 팔레트·섬 예약을 생략한다. 2026-12-02 H-1f1c에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void TailRunsOnlyBattleOverOnState6()
    {
        if (!OperatingSystem.IsWindows()) return;
        var context = TailScene(6);
        using var scene = context.Scene; var (globals, input, calls) = (context.Globals, context.Input, context.Calls);
        ExistingEditorAfterCheckpoint.Apply(globals, input, new()
        {
            Hud = command => calls.Add($"hud:{command}"),
            WallSeconds = () => 0,
            RequestMusic = name => calls.Add($"music:{name}"),
            FortPalette = static () => throw new InvalidOperationException("현재6에서 팔레트 금지"),
            IslandCount = static () => throw new InvalidOperationException("현재6에서 섬 조회 금지"),
            BattleOver = () => calls.Add("over"),
        });
        Assert.Contains($"hud:{globals.HudModeCommand.Value}", calls);
        Assert.Contains("music:ser22.mus", calls);
        Assert.Contains("over", calls);
        Assert.DoesNotContain(calls, call => call.StartsWith("palette", StringComparison.Ordinal));
        Assert.True(input.Empty);
    }
}
