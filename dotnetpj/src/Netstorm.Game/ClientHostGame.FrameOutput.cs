using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netstorm.Client.Display;

// 출력 프레임 "향상"의 중간·현재 두 표본 표시다. 근거: cpppj Screen.cpp의 PrepareFrameOutput/PresentFrameOutput.
namespace Netstorm.Client.Host;

/// <summary>완성된 논리 화면에서 중간 그림을 만들어 원본 한 프레임을 두 번 나눠 보여 주는 실제 Game 부분이다.</summary>
/// <remarks>
/// 게임 논리·입력·난수·음향은 다시 실행하지 않고 논리 화면도 바꾸지 않는다. 운영체제 커서는 보간 대상이 아니다.
/// 2026-12-19 2.317에서 DN-FR용으로 추가했다.
/// </remarks>
public sealed partial class ClientHostGame
{
    /// <summary>표시 전용 보간 이력이다.</summary>
    private readonly FrameInterpolation _frameInterpolation = new();
    /// <summary>중간 그림을 올리는 텍스처다. 화면 크기가 바뀌면 다시 만든다.</summary>
    private Texture2D? _midpointTexture;
    /// <summary>지금 적용한 출력 모드가 향상인지다. 바뀌면 이력을 버린다.</summary>
    private bool _frameOutputEnhanced;
    /// <summary>지금까지 보여 준 중간·현재 표본 수다. 종료 때 진단 기록에 남긴다.</summary>
    private long _midpointSamples, _currentSamples;
    /// <summary>이력에 담긴 장면이다. 영상 진입/이탈이나 미션 교체가 있으면 앞 장면과 섞지 않는다.</summary>
    private (bool Movie, object? Session) _frameScene;

    /// <summary>현재 설정이 향상 출력인지 읽고, 바뀌었으면 이전 이력을 버린다.</summary>
    /// <returns>향상 출력이면 참이다.</returns>
    private bool ApplyFrameQuality()
    {
        bool enhanced = _startup is not null && FrameQualityOption.Parse(
            _startup.Configuration.Configuration.Get(FrameQualityOption.ConfigKey)) == FrameQualityOption.Enhanced;
        if (enhanced == _frameOutputEnhanced) return enhanced;
        _frameOutputEnhanced = enhanced;
        _frameInterpolation.Reset();
        return enhanced;
    }

    /// <summary>DX12 출력이 준비되면 MonoGame GL 백버퍼 시작을 생략한다.</summary>
    protected override bool BeginDraw()
    {
        // Vulkan·DX12 출력은 직접 스왑체인을 소유하므로 MonoGame GL 시작을 건너뛴다.
        if (_vulkan is not null || _dx12 is not null) return true;
        return base.BeginDraw();
    }

    /// <summary>DX12 OUTPUT이 Present를 마쳤으면 MonoGame GL 스왑을 생략한다.</summary>
    protected override void EndDraw()
    {
        // Vulkan·DX12가 활성인 동안 GL 백버퍼 스왑이 화면을 덮어쓰지 않게 한다.
        if (_vulkan is not null || _dx12 is not null) return;
        base.EndDraw();
    }

    /// <summary>향상 모드에서 중간 그림을 먼저 내보내고 반 프레임을 기다린다. 현재 그림은 뒤이은 일반 출력이 그린다.</summary>
    private void PresentNativeMidpoint()
    {
        if (!ApplyFrameQuality() || _batch is null || _output is null) return;
        var started = Stopwatch.StartNew();
        // 영상 진입/이탈과 장면 교체에서는 앞 그림과 섞지 않는다. 2026-12-19 2.322
        (bool Movie, object? Session) scene = (_nativeMovies?.Active == true, _missionSession);
        if (scene != _frameScene) { _frameScene = scene; _frameInterpolation.Reset(); }
        Netstorm.Client.Display.Screen screen = _driver.Screen;
        byte[] rgba = ScreenTextureConverter.ConvertToRgba(screen, new ScreenRect(0, 0, screen.Width, screen.Height));
        _frameInterpolation.Push(screen.Pixels, screen.Pitch, screen.Width, screen.Height, MemoryMarshal.Cast<byte, uint>(rgba));
        // 「향상된 에셋」을 쓰면 중간 그림도 두 배 층에서 만든다. 그래야 두 표본의 선명도가 같다. 2026-12-25 DN-ENH-2
        if (PresentNativeEnhancedMidpoint())
        {
            if (_vulkan is null && _dx12 is null) GraphicsDevice.Present();
        }
        else if (_vulkan is not null || _dx12 is not null)
        {
            // GPU 출력 장치에서는 GL 중간 텍스처를 만들지 않고 RGBA 바이트를 바로 넘긴다.
            byte[] midpoint = MemoryMarshal.AsBytes(_frameInterpolation.Midpoint.AsSpan()).ToArray();
            DrawNativeOutput(null, midpoint, screen.Width, screen.Height);
        }
        else
        {
            if (_midpointTexture is null || _midpointTexture.Width != screen.Width || _midpointTexture.Height != screen.Height)
            {
                _midpointTexture?.Dispose();
                _midpointTexture = new Texture2D(GraphicsDevice, screen.Width, screen.Height, false, SurfaceFormat.Color);
            }
            _midpointTexture.SetData(_frameInterpolation.Midpoint);
            DrawNativeOutput(_midpointTexture);
            GraphicsDevice.Present();
        }
        _midpointSamples++; _currentSamples++;
        // 고정 시각 검사에서는 기다리지 않는다. 그 밖에는 중간 그림이 반 프레임 보이게 한다.
        if (_options.FixedFrameMs != 0) return;
        TimeSpan half = TargetElapsedTime / 2;
        // 남은 시간이 크면 양보하고 마지막은 짧게 돈다.
        while (started.Elapsed < half)
        {
            if (half - started.Elapsed > TimeSpan.FromMilliseconds(2)) Thread.Sleep(1);
            else Thread.SpinWait(64);
        }
    }

    /// <summary>주 루프 밖의 즉시 출력도 향상 모드에서는 중간 그림을 먼저 내보낸다.</summary>
    /// <remarks>2026-12-19 2.322에서 DN-FR-3용으로 추가했다. 2026-12-22 DN-GFX-2에서 DX12 분기를 추가했다.</remarks>
    private void PresentNativeImmediate()
    {
        PresentNativeMidpoint();
        DrawNativeOutput();
        if (_vulkan is null && _dx12 is null) GraphicsDevice.Present();
    }

    /// <summary>보간 텍스처를 반납하고 향상 출력을 쓴 경우 표본 수를 남긴다.</summary>
    private void ReleaseFrameOutput()
    {
        _midpointTexture?.Dispose(); _midpointTexture = null;
        if (_midpointSamples != 0)
        {
            ErrorLog.Note($"향상 출력 표본 중간={_midpointSamples} 현재={_currentSamples}");
            Console.WriteLine($"향상 출력 표본 중간={_midpointSamples} 현재={_currentSamples}");
            _midpointSamples = 0;
        }
    }
}
