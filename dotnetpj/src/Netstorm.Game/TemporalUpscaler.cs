using Netstorm.Client.Display;

// 여러 화면을 모아 확대하는 방법(FSR 3.1, DLSS)의 공통 부분이다.
namespace Netstorm.Client.Host;

/// <summary>출력 장치가 만든 텍스처 한 장의 주소다.</summary>
/// <param name="Resource">ID3D12Resource 또는 VkImage다.</param>
/// <param name="View">VkImageView다. DirectX 12에서는 0이다.</param>
/// <remarks>2027-01-02 DN-DLSS-2(2.527)에서 추가했다. DLSS는 Vulkan 이미지와 함께 뷰도 요구한다.</remarks>
public readonly record struct TemporalTexture(nint Resource, nint View = 0);

/// <summary>한 화면의 확대 입력과 결과다.</summary>
/// <param name="Color">지터만큼 옮긴 원본 크기의 색이다.</param>
/// <param name="Depth">깊이다.</param>
/// <param name="Motion">이전 위치까지의 픽셀 이동이다.</param>
/// <param name="Reactive">누적하지 않을 정도다. FSR 3.1만 쓴다.</param>
/// <param name="Output">출력 크기의 결과다.</param>
/// <param name="Milliseconds">이전 화면부터 흐른 시간이다.</param>
/// <param name="Reset">이전 누적을 버리면 참이다.</param>
/// <remarks>2027-01-02 DN-DLSS-2(2.527)에서 추가했다.</remarks>
public readonly record struct TemporalFrame(TemporalTexture Color, TemporalTexture Depth, TemporalTexture Motion, TemporalTexture Reactive, TemporalTexture Output, float Milliseconds, bool Reset);

/// <summary>
/// 시간 누적 업스케일러 하나다. Vulkan과 DirectX 12 출력 장치가 방법과 관계없이 같은 형식으로 쓴다.
/// 사용법: 화면마다 <see cref="NextJitter"/>로 표본 위치를 정하고 색을 <see cref="Jitter"/>만큼 옮긴 뒤 <see cref="Dispatch"/>를 부르며, GPU가 쉬는 동안 해제한다.
/// </summary>
/// <param name="size">원본과 출력 크기다.</param>
/// <remarks>2027-01-02 DN-DLSS-2(2.527)에서 DLSS와 함께 쓰려고 <see cref="FidelityFxUpscaler"/>에서 나눴다.</remarks>
public abstract class TemporalUpscaler((int RenderWidth, int RenderHeight, int OutputWidth, int OutputHeight) size) : IDisposable
{
    /// <summary>두 SDK가 함께 정한 가장 큰 확대 배율이다. 이보다 크면 FSR 1.0을 쓴다.</summary>
    public const double MaximumRatio = 3.0;


    /// <summary>색을 지터만큼 옮겨 다시 표본화하는 Catmull-Rom 식이다. Vulkan(GLSL)과 DirectX 12(HLSL)가 이름만 바꿔 함께 쓴다.</summary>
    /// <remarks>Load(정수 좌표)는 각 장치의 셰이더가 정의하고 가장자리에서 좌표를 자른다.</remarks>
    public const string ResampleSource = """
        vec4 Weights(float t)
        {
            return vec4(((-0.5 * t + 1.0) * t - 0.5) * t, (1.5 * t - 2.5) * t * t + 1.0, ((-1.5 * t + 2.0) * t + 0.5) * t, (0.5 * t - 0.5) * t * t);
        }
        vec3 Resample(vec2 position)
        {
            vec2 base = floor(position - 0.5); vec2 rest = position - 0.5 - base;
            vec4 across = Weights(rest.x), down = Weights(rest.y);
            vec3 sum = vec3(0.0, 0.0, 0.0), low = vec3(1.0, 1.0, 1.0), high = vec3(0.0, 0.0, 0.0);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                {
                    vec3 color = Load(ivec2(base) + ivec2(x - 1, y - 1));
                    sum += color * across[x] * down[y];
                    if (x > 0 && x < 3 && y > 0 && y < 3) { low = min(low, color); high = max(high, color); }
                }
            return clamp(sum, low, high);
        }
        """;

    /// <summary>어떤 확대를 쓰는지 활동 기록에 남긴다. NETSTORM_GFX_DIAG=1이면 표준 오류에도 쓴다.</summary>
    /// <param name="text">남길 문장이다.</param>
    public static void Report(string text)
    {
        ErrorLog.Note(text);
        if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1") Console.Error.WriteLine(text);
    }

    /// <summary>받을 수 있는 가장 큰 원본과 출력 크기다. 다르면 다시 만들어야 한다.</summary>
    public (int RenderWidth, int RenderHeight, int OutputWidth, int OutputHeight) Size { get; } = size;

    /// <summary>지터 순서의 현재 번호와 길이다.</summary>
    private int _phase;
    private readonly int _phases = PhaseCount(size.RenderWidth, size.OutputWidth);

    /// <summary>이번 화면의 표본을 옮길 픽셀 거리다. <see cref="NextJitter"/>가 바꾼다.</summary>
    /// <remarks>원본은 정수 격자의 그림이라 옮기지 않으면 누적할 새 표본이 없어 격자 무늬가 남는다. 색을 이 거리만큼 옮겨 다시 표본화한 뒤 넘긴다.</remarks>
    public (float X, float Y) Jitter { get; private set; }

    /// <summary>다음 화면의 표본 위치로 넘어간다. SDK와 같은 Halton(2, 3) 순서다.</summary>
    public void NextJitter()
    {
        _phase = _phase % _phases + 1;
        Jitter = JitterAt(_phase);
    }

    /// <summary>지터 순서의 한 자리에서 옮길 거리다. 두 축 모두 -0.5보다 크거나 같고 0.5보다 작다.</summary>
    /// <param name="phase">1부터 시작하는 순서 번호다.</param>
    public static (float X, float Y) JitterAt(int phase) => (Halton(phase, 2) - 0.5f, Halton(phase, 3) - 0.5f);

    /// <summary>한 바퀴의 지터 개수다. SDK와 같이 8에 폭 배율의 제곱을 곱해 올림한다.</summary>
    /// <param name="renderWidth">확대 전 폭이다.</param><param name="outputWidth">출력 폭이다.</param>
    public static int PhaseCount(int renderWidth, int outputWidth)
    {
        double ratio = (double)outputWidth / renderWidth;
        return (int)Math.Ceiling(8 * ratio * ratio);
    }

    /// <summary>한 밑수의 Halton 수열 값이다.</summary>
    private static float Halton(int index, int radix)
    {
        float fraction = 1, result = 0;
        // 자릿수를 소수점 아래로 뒤집어 더한다.
        for (; index > 0; index /= radix) { fraction /= radix; result += fraction * (index % radix); }
        return result;
    }

    /// <summary>원본에서 출력으로 가는 배율이 시간 누적 확대의 범위인지 본다.</summary>
    /// <returns>가로와 세로 모두 1배 초과 3배 이하이면 참이다.</returns>
    public static bool Fits(int sourceWidth, int sourceHeight, int outputWidth, int outputHeight) =>
        outputWidth > sourceWidth && outputHeight > sourceHeight && outputWidth <= sourceWidth * MaximumRatio && outputHeight <= sourceHeight * MaximumRatio;

    /// <summary>확대 명령을 기록한다. 입력은 계산 셰이더가 읽는 상태, 결과는 UAV(Vulkan은 GENERAL) 상태여야 하며 끝난 뒤에도 그대로다.</summary>
    /// <param name="commandList">기록 중인 명령 목록이다. 셰이더와 디스크립터 상태는 바뀌므로 부른 쪽이 다시 정한다.</param>
    /// <param name="frame">이번 화면의 텍스처와 시간이다.</param>
    /// <returns>성공하면 빈 문자열, 실패하면 원인이다. 실패하면 결과를 믿지 말고 다른 경로로 그린다.</returns>
    public abstract string Dispatch(nint commandList, in TemporalFrame frame);

    /// <summary>업스케일러를 해제한다. 호출자가 먼저 GPU 작업이 끝나기를 기다려야 한다.</summary>
    public abstract void Dispose();
}

/// <summary>
/// 출력 장치 하나에서 쓸 수 없는 확대 방법과 그 이유다.
/// 사용법: 장치를 만들 때와 실행에 실패했을 때 <see cref="Add"/>나 <see cref="Exclude"/>를 부르고, 확대하기 전에 <see cref="Has"/>로 확인한다.
/// </summary>
/// <param name="api">기록에 남길 그래픽 API 이름이다.</param>
/// <remarks>한 번 적힌 방법은 그 장치에서 다시 시도하지 않는다. 2027-01-02 DN-DLSS-2(2.527)에서 방법이 둘이 되어 추가했다.</remarks>
internal sealed class TemporalFailures(string api)
{
    /// <summary>방법별 이유다.</summary>
    private readonly Dictionary<Upscaler, string> _reasons = [];

    /// <summary>쓸 수 없는 방법인지다.</summary>
    /// <param name="method">확대 방법이다.</param>
    public bool Has(Upscaler method) => _reasons.ContainsKey(method);

    /// <summary>장치를 만들 때 이미 쓸 수 없는 방법을 적는다. 고르지 않은 방법일 수도 있으므로 대신 무엇을 쓰는지는 남기지 않는다.</summary>
    /// <param name="method">확대 방법이다.</param><param name="reason">원인이다.</param>
    public void Exclude(Upscaler method, string reason)
    {
        _reasons[method] = reason;
        TemporalUpscaler.Report($"{UpscalerOption.Name(method)} 선택 불가({api}): {reason}");
    }

    /// <summary>만들거나 실행하다 실패한 방법을 적는다. 이 화면부터 FSR 1.0으로 그린다.</summary>
    /// <param name="method">확대 방법이다.</param><param name="reason">원인이다.</param>
    public void Add(Upscaler method, string reason)
    {
        _reasons[method] = reason;
        TemporalUpscaler.Report($"{UpscalerOption.Name(method)} 대신 FSR 1.0 사용({api}): {reason}");
    }
}
