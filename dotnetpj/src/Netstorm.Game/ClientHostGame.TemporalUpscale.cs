using System.Buffers.Binary;
using System.Diagnostics;
using Netstorm.Client.Display;

// FSR 3.1과 DLSS에 줄 시간 누적 입력과 그 진단 출력을 담는 Game 부분이다.
namespace Netstorm.Client.Host;

// 최종 화면이 정해진 뒤, 그래픽 장치에 올리기 전에 입력을 만든다.
public sealed partial class ClientHostGame
{
    /// <summary>진단 그림을 남길 폴더의 환경 변수다. 지정하지 않으면 입력을 만들지 않는다.</summary>
    /// <remarks>2026-12-27 DN-FSR31-2(2.490)에서 추가했다. 60프레임마다 BMP 한 장과 걸린 시간을 남긴다.</remarks>
    private const string TemporalDumpVariable = "NETSTORM_TEMPORAL_DUMP";

    /// <summary>연속 화면을 맞춰 보는 계산이다. 처음 쓸 때 만든다.</summary>
    private TemporalUpscaleInputs? _temporalInputs;
    private int _temporalFrame, _temporalCameraX, _temporalCameraY;
    private double _temporalMilliseconds;
    private long _temporalUnmatched;
    /// <summary>이번 화면을 FSR 3.1이나 DLSS로 확대할 때 출력 장치에 넘길 입력이다. 없으면 FSR 1.0이나 확대 없는 출력이다.</summary>
    private TemporalUpscaleInputs? _temporalPresent;
    /// <summary>마지막으로 입력을 만든 시각과 그 사이에 흐른 밀리초다.</summary>
    private long _temporalStamp;
    private float _temporalElapsed;

    /// <summary>현재 출력 장치에서 쓸 수 있는 방법인지다. DLL이나 GPU가 맞지 않거나 한 번 실패한 장치에서는 거짓이다. FSR 1.0은 늘 쓸 수 있다.</summary>
    /// <param name="method">확대 방법이다.</param>
    private bool UpscalerAvailable(Upscaler method) => method == Upscaler.Fsr1 || (_vulkan is not null ? _vulkan.SupportsTemporal(method) : _dx12 is not null && _dx12.SupportsTemporal(method));

    /// <summary>옵션 메뉴에 보일 방법이다. 쓸 수 없는 방법은 넣지 않는다.</summary>
    private IReadOnlyList<Upscaler> AvailableUpscalers() => [.. UpscalerOption.Choices.Where(UpscalerAvailable)];

    /// <summary>옵션에 저장된 업스케일링 방법이다. 느리다고 게임이 스스로 바꾸지 않는다.</summary>
    private Upscaler SelectedUpscaler => UpscalerOption.Parse(_startup?.Configuration.Configuration.Get(UpscalerOption.ConfigKey));

    /// <summary><c>Patch1101.SetUpscaler(fsr31|dlss|fsr1)</c> Tell을 처리한다. 저장하고 다음 화면부터 바로 적용한다.</summary>
    /// <param name="target">Tell 대상 문자열이다.</param>
    /// <returns>업스케일링 명령을 처리했으면 참이다.</returns>
    /// <remarks>2026-12-28 DN-FSR31-5(2.491)에서 사용자 지시로 추가했다.</remarks>
    private bool DispatchUpscalerTell(string target)
    {
        if (UpscalerOption.ParseTarget(target) is not { } upscaler) return false;
        if (_startup is null || !UpscalerAvailable(upscaler)) return true;
        _htmlWindows?.RequestCloseAll(); _menuDirty = true;
        _startup.Configuration.Set(UpscalerOption.ConfigKey, UpscalerOption.ToConfig(upscaler));
        _startup.SaveOptions();
        return true;
    }

    /// <summary>저장된 FSR 3.1이나 DLSS를 지금 쓸 수 없으면 저장값을 FSR 1.0으로 바꾼다. 매 프레임 설정 저장 바로 앞에서 부른다.</summary>
    /// <remarks>
    /// 시작할 때 DLL이나 장치가 맞지 않는 경우와 실행 중 실패·장치 손실로 출력 장치가 바뀐 경우를 모두 여기서 본다.
    /// 화면은 전부터 FSR 1.0으로 그렸고 저장값만 남아 있었다. 2027-01-01 DN-FSR31-6(2.521)에서 추가했다. DLSS는 2027-01-02 2.527
    /// </remarks>
    private void ReplaceUnavailableUpscaler()
    {
        if (_startup is null || !_fsrPrepared) return;
        string? stored = _startup.Configuration.Configuration.Get(UpscalerOption.ConfigKey);
        if (UpscalerOption.ReplaceUnavailable(stored, UpscalerAvailable) is not { } value) return;
        _startup.Configuration.Set(UpscalerOption.ConfigKey, value);
        ErrorLog.Note($"{UpscalerOption.Name(UpscalerOption.Parse(stored))} 사용 불가: 업스케일링 방법을 FSR 1.0으로 바꿔 저장한다");
        GraphicsDiagnostic("업스케일링 방법 변경: fsr1");
    }

    /// <summary>FSR 3.1이나 DLSS로 확대할 화면이면 입력을 만들어 출력 장치에 넘긴다.</summary>
    /// <param name="pixels">업로드할 RGBA 화면이다. 바꾸지 않는다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <remarks>「출력 프레임 향상」의 중간 그림은 두 화면을 섞은 것이라 이전 화면과 맞지 않는다. 그 설정에서는 FSR 1.0을 쓴다. 2026-12-28 DN-FSR31-3·4(2.491)</remarks>
    private void PrepareTemporalInputs(byte[] pixels, int width, int height)
    {
        bool wanted = FsrActive && !_frameOutputEnhanced && SelectedUpscaler is var method and not Upscaler.Fsr1 && UpscalerAvailable(method);
        if (wanted || Environment.GetEnvironmentVariable(TemporalDumpVariable) is { Length: > 0 }) BuildTemporalInputs(pixels, width, height);
        if (wanted) _temporalPresent = _temporalInputs;
    }

    /// <summary>이번 화면의 움직임·깊이·반응 마스크를 만든다. 진단을 켰으면 정해진 간격으로 그림을 남긴다.</summary>
    /// <param name="pixels">업로드할 RGBA 화면이다. 바꾸지 않는다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    private void BuildTemporalInputs(byte[] pixels, int width, int height)
    {
        _temporalInputs ??= new TemporalUpscaleInputs();
        int cameraX = _gameplay.Camera.Snapshot.Pixels[0], cameraY = _gameplay.Camera.Snapshot.Pixels[1];
        long started = Stopwatch.GetTimestamp();
        _temporalElapsed = (float)Stopwatch.GetElapsedTime(_temporalStamp, started).TotalMilliseconds; _temporalStamp = started;
        _temporalInputs.Build(pixels, width, height, cameraX, cameraY);
        _temporalMilliseconds += Stopwatch.GetElapsedTime(started).TotalMilliseconds; _temporalUnmatched += _temporalInputs.UnmatchedPixels;
        int moveX = cameraX - _temporalCameraX, moveY = cameraY - _temporalCameraY; _temporalCameraX = cameraX; _temporalCameraY = cameraY;
        if (Environment.GetEnvironmentVariable(TemporalDumpVariable) is not { Length: > 0 } folder || ++_temporalFrame % 60 != 0) return;
        Directory.CreateDirectory(folder);
        WriteBmp(Path.Combine(folder, $"temporal-{_temporalFrame:d5}.bmp"), _temporalInputs.Visualize(pixels, moveX, moveY), width, height);
        Console.Error.WriteLine($"시간 누적 입력: 프레임 {_temporalFrame}, 평균 {_temporalMilliseconds / 60:f2}ms, 설명 안 된 픽셀 {100.0 * _temporalUnmatched / 60 / (width * height):f2}%, 카메라 이동 {moveX},{moveY}, 초기화 {_temporalInputs.Reset}");
        _temporalMilliseconds = 0; _temporalUnmatched = 0;
    }

    /// <summary>RGBA 화면을 위에서 아래로 놓인 32비트 BMP로 쓴다.</summary>
    /// <param name="path">쓸 파일이다.</param><param name="rgba">화면 바이트다.</param><param name="width">폭이다.</param><param name="height">높이다.</param>
    private static void WriteBmp(string path, byte[] rgba, int width, int height)
    {
        byte[] file = new byte[54 + rgba.Length];
        file[0] = (byte)'B'; file[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(2), file.Length); BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(10), 54);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(14), 40); BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(18), width);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(22), -height); file[26] = 1; file[28] = 32;
        // BMP의 색 순서(파랑, 초록, 빨강)로 바꾼다.
        for (int at = 0; at < rgba.Length; at += 4)
        {
            file[54 + at] = rgba[at + 2]; file[55 + at] = rgba[at + 1]; file[56 + at] = rgba[at]; file[57 + at] = 255;
        }
        File.WriteAllBytes(path, file);
    }
}
