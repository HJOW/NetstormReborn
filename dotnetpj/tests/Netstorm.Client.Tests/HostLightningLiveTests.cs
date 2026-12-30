using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 보호 TYPE/실제 Session·COL·8비트 선·음소거 위치 음향을 창 없이 결합한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 실제 장기 표시 목록과 빔/화면 생성·반납의 제품 장치 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>선택한 실제 생성물의 위치만 명시 검사 입력으로 지정한다.</summary>
    private static void LightningPosition(HostSession session, int sid, float x, float y)
    {
        Span<byte> raw = session.Pool.AllocatedBytes(sid); BinaryPrimitives.WriteSingleLittleEndian(raw[14..], x); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], y);
    }
    /// <summary>제품 연소 factory가 같은 Host/Kernel 목록에 빔 장치를 준비하며 실제 선과 자연 소진을 실행한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void ProductLightningUsesActualPalettePixelsHostAndLifetime()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; LightningVisualSystem system = session.WorldLightning;
        Assert.Same(session.WorldRendering, system.Rendering); Assert.Same(session.PlayerProcesses, system.Rendering.Host); Assert.Same(session.Pool, system.Rendering.Pool); Assert.Empty(scene.Visuals.Lightning.Colors.ToArray());
        uint random = session.Game.State(), free = session.Pool.FreeCount;
        Assert.Throws<InvalidOperationException>(() => session.BuildLightningWorldDevices(new(), new())); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount);
        Assert.Throws<InvalidOperationException>(() => scene.Visuals.Lightning.Draw(0, 0, 1, 1, 195));
        int parent = session.BuildPlayerWorldHooks().Create!(158, 2), target = session.BuildPlayerWorldHooks().Create!(158, 2); LightningPosition(session, parent, 20, 20); LightningPosition(session, target, 35, 30);
        scene.Visuals.BindCurrentView(new(0, 0, scene.Screen.Width, scene.Screen.Height)); scene.Visuals.PrepareFrame(2, 1);
        LightningCreateResult<LightningVisualProcess> result = session.AddWorldLightning((ushort)parent, (ushort)target, "shortZap.wav"); Assert.Equal(LightningCreateStatus.Created, result.Status); LightningVisualProcess process = Assert.IsType<LightningVisualProcess>(result.Process); int form = process.Form();
        Assert.Same(process, session.PlayerProcesses.FromForm(form)); Assert.Equal(19, session.Pool.Slot(form)[10]); Assert.Equal(11, scene.Visuals.Lightning.Colors.Length); Assert.Equal(2u, process.Fields.Palette);
        session.Kernel.RunFrame(); Assert.True(process.Fields.First); scene.Visuals.PrepareFrame(2.025, 2); session.Kernel.RunFrame(); session.WorldRendering.Draw();
        byte[] pixels = scene.Screen.Lock().ToArray(); scene.Screen.Unlock(); Assert.Contains((byte)195, pixels); Assert.Contains((byte)85, pixels);
        scene.Visuals.PrepareFrame(2.6, 3); session.Kernel.RunFrame(); Assert.Equal(0, system.Size); Assert.Equal(1, session.Pool.Slot(form)[11] & 1); Assert.Equal(11, scene.Visuals.Lightning.Colors.Length);
    }
    /// <summary>실제 빔은 현재 이웃 TYPE의 0×0 중심을 쓰고 손상된 발자국은 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void ProductLightningUsesCurrentNeighborCenterForZeroFootprint()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session;
        int parent = session.BuildPlayerWorldHooks().Create!(158, 2), target = session.BuildPlayerWorldHooks().Create!(70, 2);
        // 번개 시험에서 대상 객체를 놓을 맵 좌표다.
        const float x = 169.4014892578125f, y = 115.5985107421875f;
        scene.Types[70].FootX = 0; scene.Types[70].FootY = 0;
        LightningPosition(session, parent, 20, 20); LightningPosition(session, target, x, y);
        LightningVisualProcess beam = Assert.IsType<LightningVisualProcess>(session.AddWorldLightning((ushort)parent, (ushort)target, null).Process);
        Assert.Equal((float)((double)session.WorldRendering.State.ScaleX * x), beam.Fields.Path.Float(8));
        Assert.Equal((float)((double)session.WorldRendering.State.ScaleY * y - 16), beam.Fields.Path.Float(12));
        scene.Types[70].FootX = -1;
        Assert.Throws<ArgumentOutOfRangeException>(() => session.AddWorldLightning((ushort)parent, (ushort)target, null));
        Assert.Equal(1, session.WorldLightning.Size);
    }

    /// <summary>죽은 표적의 원문 반환은 생성/색/난수를 읽지 않고 화면빔은 같은 현재 카메라를 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void ProductLightningDeadTargetAndCurrentScreenCameraRemainDistinct()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; int parent = session.BuildPlayerWorldHooks().Create!(158, 2), target = session.BuildPlayerWorldHooks().Create!(158, 2); LightningPosition(session, parent, 20, 20);
        byte old = session.Pool.Slot(target)[11]; session.Pool.AllocatedBytes(target)[11] |= 2; uint random = session.Game.State(), free = session.Pool.FreeCount;
        LightningCreateResult<LightningVisualProcess> result = session.AddWorldLightning((ushort)parent, (ushort)target, "shortZap.wav"); Assert.Equal(LightningCreateStatus.TargetUnavailable, result.Status); Assert.Equal((ushort)target, result.SkippedTarget); Assert.Null(result.Process); Assert.Equal(0, session.WorldLightning.Size); Assert.Empty(scene.Visuals.Lightning.Colors.ToArray()); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); session.Pool.AllocatedBytes(target)[11] = old;
        RawCameraView.SetPixels(session.Gameplay.Camera.Snapshot, 17, -23); scene.Visuals.BindCurrentView(new(0, 0, 1024, 768));
        LightningVisualProcess process = Assert.IsType<LightningVisualProcess>(session.AddWorldScreenBolt((ushort)parent, (10, 20), (30, 40), 5));
        Assert.Equal(27f, process.Fields.Path.Float(0)); Assert.Equal(-3f, process.Fields.Path.Float(4)); Assert.Equal(47f, process.Fields.Path.Float(8)); Assert.Equal(17f, process.Fields.Path.Float(12)); Assert.Equal(5f, process.Fields.Path.Float(32)); Assert.Equal("shortZap.wav", process.Fields.Sound); Assert.Same(process, session.PlayerProcesses.FromForm(process.Form()));
    }
    /// <summary>Host/Player 반납 뒤 저장된 장치와 공개 생성이 첫 raw 쓰기/난수/픽셀 출력 전에 거부된다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false)]
    [InlineData(true)]
    public void ProductLightningRejectsRetiredHostOrPlayers(bool players)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; LightningVisualSystem system = session.WorldLightning; int parent = session.BuildPlayerWorldHooks().Create!(158, 2), target = session.BuildPlayerWorldHooks().Create!(158, 2); LightningPosition(session, parent, 20, 20); LightningPosition(session, target, 35, 30);
        scene.Visuals.BindCurrentView(new(0, 0, 1024, 768)); _ = session.AddWorldLightning((ushort)parent, (ushort)target, null);
        if (players) session.ReleasePlayerRecordViews(); else session.ReleasePlayerProcesses();
        Assert.Equal(0, system.Size); byte[] raw = session.Pool.Slot(parent).ToArray(); uint random = session.Game.State();
        Assert.Throws<ObjectDisposedException>(() => session.AddWorldLightning((ushort)parent, (ushort)target, null)); Assert.Throws<ObjectDisposedException>(() => session.AddWorldScreenBolt((ushort)parent, (0, 0), (1, 1), 5)); Assert.Throws<ObjectDisposedException>(() => scene.Visuals.Lightning.Draw(0, 0, 1, 1, 195)); Assert.Throws<ObjectDisposedException>(() => system.Add(parent, target, null)); Assert.Equal(raw, session.Pool.Slot(parent).ToArray()); Assert.Equal(random, session.Game.State());
    }
}
