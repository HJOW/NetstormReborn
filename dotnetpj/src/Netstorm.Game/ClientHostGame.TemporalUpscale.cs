using System.Buffers.Binary;
using System.Diagnostics;

// FSR 3.1에 줄 시간 누적 입력과 그 진단 출력을 담는 Game 부분이다.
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

    /// <summary>진단을 켰을 때 이번 화면의 움직임·깊이·반응 마스크를 만들고 정해진 간격으로 그림을 남긴다.</summary>
    /// <param name="pixels">업로드할 RGBA 화면이다. 바꾸지 않는다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    private void DumpTemporalInputs(byte[] pixels, int width, int height)
    {
        if (Environment.GetEnvironmentVariable(TemporalDumpVariable) is not { Length: > 0 } folder) return;
        _temporalInputs ??= new TemporalUpscaleInputs();
        int cameraX = _gameplay.Camera.Snapshot.Pixels[0], cameraY = _gameplay.Camera.Snapshot.Pixels[1];
        long started = Stopwatch.GetTimestamp();
        _temporalInputs.Build(pixels, width, height, cameraX, cameraY);
        _temporalMilliseconds += Stopwatch.GetElapsedTime(started).TotalMilliseconds; _temporalUnmatched += _temporalInputs.UnmatchedPixels;
        int moveX = cameraX - _temporalCameraX, moveY = cameraY - _temporalCameraY; _temporalCameraX = cameraX; _temporalCameraY = cameraY;
        if (++_temporalFrame % 60 != 0) return;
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
