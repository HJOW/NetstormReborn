using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netstorm.Client.Display;

// 18차 「향상된 에셋 사용」의 묶음 읽기와 두 배 층 출력이다. 2026-12-25 DN-ENH-2에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>향상 묶음을 논리 화면의 두 배 층에 연결하고, 논리 크기보다 큰 출력에서 그 층을 내보낸다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>묶음 폴더를 직접 지정하는 개발용 환경 변수다.</summary>
    private const string EnhancedDirectoryVariable = "NETSTORM_ENHANCED_DIR";

    /// <summary>마지막으로 적용한 설정값이다. 처음에는 꺼짐이며 값이 바뀔 때만 묶음을 읽는다.</summary>
    private bool _enhancedWanted;

    /// <summary>이번 실행에서 묶음 검사에 실패했는지다. 실패하면 옵션 행을 고를 수 없게 한다.</summary>
    private bool _enhancedFailed;

    /// <summary>현재·이전 시각과 그 중간의 두 배 화면이다. 매 프레임 새로 할당하지 않고 재사용한다.</summary>
    private uint[] _enhancedColors = [], _enhancedPrevious = [], _enhancedMidpoint = [];

    /// <summary>현재 두 배 화면을 이미 합성했는지다. 중간 그림을 먼저 내보낸 프레임에서만 참이다.</summary>
    private bool _enhancedReady;

    /// <summary>축소하지 않는 출력에서 장치에 넘기는 RGBA 바이트다.</summary>
    private byte[] _enhancedRgba = [];

    /// <summary>두 배보다 작은 출력에 맞춰 줄이는 표본표다.</summary>
    private readonly EnhancedResample _enhancedResample = new();

    /// <summary>GPU 출력 장치가 없는 환경에서 두 배 화면을 올리는 텍스처다.</summary>
    private Texture2D? _enhancedTexture;

    /// <summary>두 배 화면을 만든 횟수와 걸린 시간(틱)이다. 종료 때 진단 기록에 남긴다.</summary>
    private readonly List<long> _enhancedTicks = [];

    /// <summary>묶음 폴더다. 개발용 환경 변수가 있으면 그 폴더를 쓴다.</summary>
    private string EnhancedAssetsDirectory => Environment.GetEnvironmentVariable(EnhancedDirectoryVariable) is { Length: > 0 } chosen
        ? chosen : EnhancedAssets.Directory(_startup!.Files.BaseDirectory);

    /// <summary>「향상된 에셋 사용」을 고를 수 있는지다. 묶음이 있고 검사에 실패한 적이 없어야 한다. 2026-12-25 DN-ENH-4</summary>
    private bool EnhancedAssetsAvailable => !_enhancedFailed && _startup is not null && EnhancedAssets.Exists(EnhancedAssetsDirectory);

    /// <summary>설정이 바뀌었으면 향상 묶음을 켜거나 끄고 화면 전체를 다시 그리게 한다. 묶음이 없거나 손상되면 원본 그림을 쓰고 이유를 로그에 남긴다. 매 프레임 불러도 된다.</summary>
    private void ApplyEnhancedAssets()
    {
        if (_startup is null) return;
        bool wanted = Netstorm.Assets.ConfigNumbers.ParseLong(_startup.Configuration.Configuration.Get(EnhancedAssets.ConfigKey) ?? "") != 0;
        EnhancedLayer layer = _driver.Screen.Enhanced;
        if (wanted == _enhancedWanted) return;
        _enhancedWanted = wanted;
        if (!wanted) { layer.Use(null); _enhancedColors = _enhancedPrevious = _enhancedMidpoint = []; _enhancedRgba = []; _enhancedReady = false; Redraw(); return; }
        EnhancedAssets? assets = EnhancedAssets.Load(EnhancedAssetsDirectory, _startup.Files.TryReadAllBytes, out string reason);
        if (assets is null) ErrorLog.Record(LogLevel.Warning, "assets", "향상된 에셋을 쓸 수 없어 원본 그림을 사용: " + reason);
        else ErrorLog.Note("향상된 에셋 사용: 셰이프 " + assets.Shapes.Count + "개");
        _enhancedFailed = assets is null;
        layer.Use(assets);
        Redraw();

        // 메뉴와 월드를 다음 그리기에서 처음부터 다시 그린다. 두 배 층은 새로 그린 칸부터 채워진다.
        void Redraw() { _menuDirty = true; if (_missionSession is not null) NativeRenderer.InvalidateAll(); }
    }

    /// <summary>
    /// 출력 장치에 넘긴 그림에 FSR을 적용할지 정한다. 논리 크기 그림은 기존 FSR 조건을 따른다.
    /// 두 배 그림은 출력이 정확히 두 배일 때만 그대로 내보낸다. 두 배보다 작게 줄인 그림도 FSR의 선명도 보정을 거쳐야 원본 표시보다 흐려지지 않는다. 2026-12-25 DN-ENH-4에서 바꿨다.
    /// </summary>
    /// <param name="sourceWidth">넘긴 그림의 폭이다.</param>
    /// <param name="output">표시 사각형이다.</param>
    private bool SourceUpscale(int sourceWidth, ScreenRect output) =>
        FsrActive && (sourceWidth == _driver.Screen.Width || output.Right - output.Left != _driver.Screen.Width * EnhancedLayer.Scale);

    /// <summary>두 배 층이 켜져 있고 출력이 논리 크기보다 크면 두 배 화면을 내보낸다.</summary>
    /// <param name="output">클라이언트 좌표의 표시 사각형이다.</param>
    /// <param name="client">현재 클라이언트 영역이다.</param>
    /// <param name="antiAlias">AA 적용 여부다.</param>
    /// <returns>출력을 마쳤으면 참이다. 거짓이면 기존 논리 화면 출력을 계속한다.</returns>
    private bool PresentNativeEnhanced(ScreenRect output, Rectangle client, bool antiAlias)
    {
        Netstorm.Client.Display.Screen screen = _driver.Screen;
        int width = output.Right - output.Left, height = output.Bottom - output.Top;
        if (!screen.Enhanced.Enabled || width <= screen.Width || height <= screen.Height) return false;
        long started = Stopwatch.GetTimestamp();
        // 바로 앞에서 중간 그림을 만들며 합성한 현재 그림은 다시 합성하지 않는다.
        if (!_enhancedReady) ComposeNativeEnhanced();
        _enhancedReady = false;
        return PresentNativeEnhancedPixels(_enhancedColors, output, client, antiAlias, started);
    }

    /// <summary>현재 논리 화면과 두 배 층을 재사용 버퍼에 합성한다.</summary>
    private void ComposeNativeEnhanced()
    {
        Netstorm.Client.Display.Screen screen = _driver.Screen;
        int count = screen.Width * screen.Height * EnhancedLayer.Scale * EnhancedLayer.Scale;
        if (_enhancedColors.Length != count) _enhancedColors = new uint[count];
        screen.Enhanced.Compose(screen, _enhancedColors);
    }

    /// <summary>「출력 프레임 향상」의 중간 그림을 두 배 층에서 만들어 내보낸다. 논리 화면은 먼저 이력에 넣어 둔다.</summary>
    /// <returns>내보냈으면 참이다. 거짓이면 논리 크기의 중간 그림을 쓴다.</returns>
    private bool PresentNativeEnhancedMidpoint()
    {
        Netstorm.Client.Display.Screen screen = _driver.Screen;
        Rectangle client = Window.ClientBounds;
        ScreenRect output = OutputRect(client.Width, client.Height);
        if (!screen.Enhanced.Enabled || output.Right - output.Left <= screen.Width || output.Bottom - output.Top <= screen.Height) return false;
        long started = Stopwatch.GetTimestamp();
        (_enhancedPrevious, _enhancedColors) = (_enhancedColors, _enhancedPrevious);
        ComposeNativeEnhanced();
        if (_enhancedMidpoint.Length != _enhancedColors.Length) _enhancedMidpoint = new uint[_enhancedColors.Length];
        // 켜거나 크기를 바꾼 직후에는 이전 두 배 그림이 없으므로 현재 그림을 그대로 쓴다.
        if (_enhancedPrevious.Length != _enhancedColors.Length) _enhancedPrevious = (uint[])_enhancedColors.Clone();
        _frameInterpolation.ScaledMidpoint(_enhancedPrevious, _enhancedColors, _enhancedMidpoint);
        _enhancedReady = true;
        return PresentNativeEnhancedPixels(_enhancedMidpoint, output, client, NativeAntiAliasing, started);
    }

    /// <summary>두 배 크기의 완성된 그림을 표시 크기에 맞춰 현재 출력 장치로 내보낸다.</summary>
    /// <param name="colors">두 배 크기의 RGBA 그림이다.</param>
    /// <param name="output">클라이언트 좌표의 표시 사각형이다.</param>
    /// <param name="client">현재 클라이언트 영역이다.</param>
    /// <param name="antiAlias">AA 적용 여부다.</param>
    /// <param name="started">합성을 시작한 시각이다. 걸린 시간 기록에 쓴다.</param>
    private bool PresentNativeEnhancedPixels(uint[] colors, ScreenRect output, Rectangle client, bool antiAlias, long started)
    {
        Netstorm.Client.Display.Screen screen = _driver.Screen;
        int width = output.Right - output.Left, height = output.Bottom - output.Top;
        int sourceWidth = screen.Width * EnhancedLayer.Scale, sourceHeight = screen.Height * EnhancedLayer.Scale;
        byte[] pixels;
        // 1920×1080처럼 두 배보다 작은 출력은 넓이 평균으로 정확한 크기를 만든다.
        if (width <= sourceWidth && height <= sourceHeight && (width != sourceWidth || height != sourceHeight))
        {
            pixels = _enhancedResample.Reduce(colors, sourceWidth, sourceHeight, width, height);
            sourceWidth = width; sourceHeight = height;
        }
        else
        {
            int bytes = colors.Length * sizeof(uint);
            if (_enhancedRgba.Length != bytes) _enhancedRgba = new byte[bytes];
            Buffer.BlockCopy(colors, 0, _enhancedRgba, 0, bytes);
            pixels = _enhancedRgba;
        }
        _enhancedTicks.Add(Stopwatch.GetTimestamp() - started);
        if (_vulkan is not null) { PresentNativeVulkan(pixels, sourceWidth, sourceHeight, output, client.Width, client.Height, antiAlias); if (_vulkan is not null) return true; }
        if (_dx12 is not null) { PresentNativeDx12(pixels, sourceWidth, sourceHeight, output, client.Width, client.Height, antiAlias); if (_dx12 is not null) return true; }
        GraphicsDevice.Clear(Color.Black);
        if (_fsr is not null)
        {
            _fsr.Present(pixels, sourceWidth, sourceHeight, output, GraphicsDevice.PresentationParameters.BackBufferHeight, antiAlias, SourceUpscale(sourceWidth, output));
            return true;
        }
        if (_batch is null) return false;
        if (_enhancedTexture is null || _enhancedTexture.Width != sourceWidth || _enhancedTexture.Height != sourceHeight)
        {
            _enhancedTexture?.Dispose();
            _enhancedTexture = new Texture2D(GraphicsDevice, sourceWidth, sourceHeight, false, SurfaceFormat.Color);
        }
        _enhancedTexture.SetData(pixels);
        _batch.Begin(samplerState: SamplerState.LinearClamp);
        _batch.Draw(_enhancedTexture, new Rectangle(output.Left, output.Top, width, height), Color.White);
        _batch.End();
        return true;
    }

    /// <summary>두 배 출력의 텍스처를 반납하고, 쓴 적이 있으면 합성 시간의 중앙값·95백분위를 남긴다.</summary>
    private void ReleaseEnhancedAssets()
    {
        _enhancedTexture?.Dispose(); _enhancedTexture = null;
        if (_enhancedTicks.Count == 0) return;
        _enhancedTicks.Sort();
        // 합성 시간 표본에서 지정한 분위의 값을 밀리초로 돌려준다.
        double Milliseconds(double rank) => _enhancedTicks[(int)((_enhancedTicks.Count - 1) * rank)] * 1000.0 / Stopwatch.Frequency;
        string text = FormattableString.Invariant($"향상된 에셋 합성 {_enhancedTicks.Count}회 p50={Milliseconds(0.5):F2}ms p95={Milliseconds(0.95):F2}ms");
        ErrorLog.Note(text); GraphicsDiagnostic(text);
        _enhancedTicks.Clear();
    }
}
