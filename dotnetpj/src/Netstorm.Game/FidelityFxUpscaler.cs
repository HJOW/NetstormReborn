using System.Runtime.InteropServices;
using Netstorm.Client.Display;

// AMD FidelityFX SDK v1.1.4의 서명된 DLL로 FSR 3.1 시간 누적 업스케일을 부르는 부분이다.
namespace Netstorm.Client.Host;

/// <summary>
/// FSR 3.1 업스케일러 하나를 소유한다. Vulkan과 DirectX 12 출력 장치가 같은 형식으로 쓴다.
/// 사용법: 장치별 <c>Create</c>로 만들고, 명령 목록을 기록하는 중에 <see cref="Dispatch"/>를 부르며, GPU가 쉬는 동안 <see cref="Dispose"/>한다.
/// </summary>
/// <remarks>
/// DLL이 없거나 만들기에 실패하면 null과 원인을 돌려주며 호출자는 FSR 1.0을 계속 쓴다. 구조체 배치는 SDK의 ffx_api.h·ffx_upscale.h와 같다.
/// 2026-12-28 DN-FSR31-3·4(2.491)에서 추가했다.
/// </remarks>
public sealed unsafe class FidelityFxUpscaler : IDisposable
{
    /// <summary>Vulkan용 DLL의 이름이다.</summary>
    public const string VulkanLibrary = "amd_fidelityfx_vk.dll";
    /// <summary>DirectX 12용 DLL의 이름이다.</summary>
    public const string Dx12Library = "amd_fidelityfx_dx12.dll";
    /// <summary>SDK가 정한 가장 큰 확대 배율이다. 이보다 크면 FSR 1.0을 쓴다.</summary>
    public const double MaximumRatio = 3.0;

    /// <summary>FSR 3.1 안에서 하는 선명화의 정도다. 0이면 하지 않는다.</summary>
    /// <remarks>2026-12-28 FSR 1.0과 나란히 비교해 정했다. 진단에서는 NETSTORM_FSR31_SHARPNESS로 바꾼다.</remarks>
    public static readonly float Sharpness = float.TryParse(Environment.GetEnvironmentVariable("NETSTORM_FSR31_SHARPNESS"), System.Globalization.CultureInfo.InvariantCulture, out float value) ? Math.Clamp(value, 0, 1) : 0.8f;

    /// <summary>R8G8B8A8_UNORM의 SDK 형식 번호다.</summary>
    public const uint FormatColor = 10;
    /// <summary>R16G16_FLOAT의 SDK 형식 번호다.</summary>
    public const uint FormatMotion = 18;
    /// <summary>R8_UNORM의 SDK 형식 번호다.</summary>
    public const uint FormatReactive = 25;
    /// <summary>R32_FLOAT의 SDK 형식 번호다.</summary>
    public const uint FormatDepth = 28;

    /// <summary>만들기·장치 연결·실행 구조체의 종류 번호다.</summary>
    private const ulong CreateUpscale = 0x00010000, BackendDx12 = 2, BackendVulkan = 3, DispatchUpscale = 0x00010001;
    /// <summary>자원 상태 번호다. UAV, 계산 셰이더 읽기 순서다.</summary>
    private const uint StateUnordered = 2, StateComputeRead = 4;
    /// <summary>만들기 플래그다. SDK 검사 알림, 감마가 적용된 색 순서다.</summary>
    private const uint FlagDebugChecking = 1 << 7, FlagNonLinearColor = 1 << 8;
    /// <summary>입력 색이 sRGB 감마임을 알리는 실행 플래그다.</summary>
    private const uint DispatchNonLinearSrgb = 1 << 1;

    /// <summary>모든 구조체의 머리다. 종류 번호와 다음 확장 구조체 주소다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    /// <summary>FidelityFX 구조체의 종류 번호와 확장 구조체 주소를 담는 머리다.</summary>
    private struct Header { public ulong Type; public void* Next; }

    /// <summary>업스케일러 만들기 구조체다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct CreateDescription
    {
        /// <summary>컨텍스트 생성 설명의 공통 머리다.</summary>
        public Header Header;
        /// <summary>생성 플래그와 렌더 해상도, 출력 해상도다.</summary>
        public uint Flags, RenderWidth, RenderHeight, OutputWidth, OutputHeight;
        /// <summary>FidelityFX 진단 메시지를 받는 콜백 주소다.</summary>
        public void* Message;
    }

    /// <summary>그래픽 장치 연결 구조체다. DirectX 12는 첫 주소만, Vulkan은 장치·물리 장치·함수 조회 주소를 쓴다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    /// <summary>DirectX 12나 Vulkan 장치를 SDK에 넘기는 구조체다.</summary>
    private struct BackendDescription { public Header Header; public nint Device, PhysicalDevice, ProcAddress; }

    /// <summary>텍스처 하나의 주소·설명·현재 상태다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    /// <summary>SDK에 넘기는 텍스처의 주소, 형식, 크기, 용도, 상태다.</summary>
    private struct Resource { public nint Handle; public uint Type, Format, Width, Height, Depth, MipCount, Flags, Usage, State; }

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

    /// <summary>한 화면의 확대 실행 구조체다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct DispatchDescription
    {
        /// <summary>컨텍스트 생성 설명의 공통 머리다.</summary>
        public Header Header;
        /// <summary>업스케일 명령을 기록할 명령 목록이다.</summary>
        public nint CommandList;
        /// <summary>색, 깊이, 이동 벡터, 노출, 반응 마스크, 출력 텍스처다.</summary>
        public Resource Color, Depth, Motion, Exposure, Reactive, Transparency, Output;
        /// <summary>표본 흔들림과 이동 벡터의 배율이다.</summary>
        public float JitterX, JitterY, MotionScaleX, MotionScaleY;
        /// <summary>입력 렌더 해상도와 출력 해상도다.</summary>
        public uint RenderWidth, RenderHeight, OutputWidth, OutputHeight;
        /// <summary>선명화를 켤지 정하는 값이다.</summary>
        public byte EnableSharpening;
        /// <summary>선명도, 프레임 시간(밀리초), 사전 노출 값이다.</summary>
        public float Sharpness, FrameMilliseconds, PreExposure;
        /// <summary>이전 프레임 누적을 버릴지 나타낸다.</summary>
        public byte Reset;
        /// <summary>카메라 근거리·원거리 평면, 시야각, 미터 환산 계수다.</summary>
        public float CameraNear, CameraFar, CameraFov, ViewToMeters;
        /// <summary>업스케일 실행 옵션 플래그다.</summary>
        public uint Flags;
    }

    /// <summary>이미 읽은 DLL이다. 프로그램이 끝날 때까지 내리지 않는다.</summary>
    private static readonly Dictionary<string, nint> Libraries = [];

    /// <summary>해제·실행 함수의 주소다.</summary>
    private readonly delegate* unmanaged[Cdecl]<void**, void*, uint> _destroy;
    private readonly delegate* unmanaged[Cdecl]<void**, void*, uint> _dispatch;
    /// <summary>SDK가 돌려준 업스케일러다.</summary>
    private void* _context;
    /// <summary>SDK가 해제할 때까지 살아 있어야 하는 만들기 구조체의 메모리다.</summary>
    private void* _descriptions;

    /// <summary>받을 수 있는 가장 큰 원본과 출력 크기다. 다르면 다시 만들어야 한다.</summary>
    public (int RenderWidth, int RenderHeight, int OutputWidth, int OutputHeight) Size { get; }

    /// <summary>지터 순서의 현재 번호와 길이다.</summary>
    private int _phase;
    private readonly int _phases;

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

    /// <summary>만든 업스케일러와 함수 주소를 보관한다.</summary>
    private FidelityFxUpscaler(nint library, void* context, void* descriptions, (int, int, int, int) size)
    {
        _destroy = (delegate* unmanaged[Cdecl]<void**, void*, uint>)NativeLibrary.GetExport(library, "ffxDestroyContext");
        _dispatch = (delegate* unmanaged[Cdecl]<void**, void*, uint>)NativeLibrary.GetExport(library, "ffxDispatch");
        _context = context; _descriptions = descriptions; Size = size;
        _phases = PhaseCount(Size.RenderWidth, Size.OutputWidth);
    }

    /// <summary>게임 폴더에 지정한 DLL이 있고 이 프로세스에서 쓸 수 있는지 본다. 서명 확인은 배포본을 만들 때 한다.</summary>
    /// <param name="name">DLL 이름이다.</param>
    /// <returns>Windows x64이고 파일이 있으면 참이다.</returns>
    public static bool Installed(string name) => OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.X64
        && File.Exists(Path.Combine(AppContext.BaseDirectory, name));

    /// <summary>원본에서 출력으로 가는 배율이 FSR 3.1의 범위인지 본다.</summary>
    /// <returns>가로와 세로 모두 1배 초과 3배 이하이면 참이다.</returns>
    public static bool Fits(int sourceWidth, int sourceHeight, int outputWidth, int outputHeight) =>
        outputWidth > sourceWidth && outputHeight > sourceHeight && outputWidth <= sourceWidth * MaximumRatio && outputHeight <= sourceHeight * MaximumRatio;

    /// <summary>Vulkan 장치에 업스케일러를 만든다.</summary>
    /// <param name="device">논리 장치다.</param><param name="physicalDevice">물리 장치다.</param><param name="procAddress">vkGetDeviceProcAddr의 주소다.</param>
    /// <param name="size">원본과 출력 크기다.</param><param name="reason">실패 원인이다.</param>
    /// <returns>업스케일러, 실패하면 null이다.</returns>
    public static FidelityFxUpscaler? CreateVulkan(nint device, nint physicalDevice, nint procAddress, (int, int, int, int) size, out string reason) =>
        Create(VulkanLibrary, new BackendDescription { Header = { Type = BackendVulkan }, Device = device, PhysicalDevice = physicalDevice, ProcAddress = procAddress }, size, out reason);

    /// <summary>DirectX 12 장치에 업스케일러를 만든다.</summary>
    /// <param name="device">ID3D12Device의 주소다.</param><param name="size">원본과 출력 크기다.</param><param name="reason">실패 원인이다.</param>
    /// <returns>업스케일러, 실패하면 null이다.</returns>
    public static FidelityFxUpscaler? CreateDx12(nint device, (int, int, int, int) size, out string reason) =>
        Create(Dx12Library, new BackendDescription { Header = { Type = BackendDx12 }, Device = device }, size, out reason);

    /// <summary>DLL을 읽고 장치 연결을 붙여 업스케일러를 만든다.</summary>
    private static FidelityFxUpscaler? Create(string name, BackendDescription backend, (int RenderWidth, int RenderHeight, int OutputWidth, int OutputHeight) size, out string reason)
    {
        reason = "";
        if (!Installed(name)) { reason = name + " 없음"; return null; }
        void* descriptions = null;
        try
        {
            if (!Libraries.TryGetValue(name, out nint library)) Libraries[name] = library = NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, name));
            var create = (delegate* unmanaged[Cdecl]<void**, void*, void*, uint>)NativeLibrary.GetExport(library, "ffxCreateContext");
            // SDK는 해제할 때까지 두 구조체의 주소를 쓸 수 있다고 정했으므로 관리되지 않는 메모리에 둔다.
            descriptions = NativeMemory.AllocZeroed((nuint)(sizeof(CreateDescription) + sizeof(BackendDescription)));
            var description = (CreateDescription*)descriptions; var device = (BackendDescription*)(description + 1);
            *device = backend;
            description->Header.Type = CreateUpscale; description->Header.Next = device; description->Flags = FlagNonLinearColor;
            description->RenderWidth = (uint)size.RenderWidth; description->RenderHeight = (uint)size.RenderHeight;
            description->OutputWidth = (uint)size.OutputWidth; description->OutputHeight = (uint)size.OutputHeight;
            if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1")
            {
                description->Flags |= FlagDebugChecking; description->Message = (delegate* unmanaged[Cdecl]<uint, char*, void>)&Report;
            }
            void* context = null;
            uint code = create(&context, description, null);
            if (code != 0 || context == null) { reason = "ffxCreateContext " + code; NativeMemory.Free(descriptions); return null; }
            return new FidelityFxUpscaler(library, context, descriptions, size);
        }
        catch (Exception error) when (error is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            reason = error.Message; NativeMemory.Free(descriptions); return null;
        }
    }

    /// <summary>SDK의 검사 알림을 표준 오류에 남긴다. 진단을 켰을 때만 연결한다.</summary>
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void Report(uint kind, char* message) => Console.Error.WriteLine((kind == 0 ? "FSR 3.1 오류: " : "FSR 3.1 경고: ") + new string(message));

    /// <summary>확대 명령을 기록한다. 입력 네 장은 계산 셰이더가 읽는 상태, 출력은 UAV 상태여야 하며 끝난 뒤에도 그대로다.</summary>
    /// <param name="commandList">기록 중인 명령 목록이다.</param>
    /// <param name="color">원본 크기의 색이다.</param><param name="depth">깊이다.</param><param name="motion">이전 위치까지의 픽셀 이동이다.</param>
    /// <param name="reactive">누적하지 않을 정도다.</param><param name="output">출력 크기의 결과다.</param>
    /// <param name="milliseconds">이전 화면부터 흐른 시간이다.</param><param name="sharpness">0~1의 선명화 정도다.</param><param name="reset">이전 누적을 버리면 참이다.</param>
    /// <returns>SDK 결과 번호다. 0이 성공이며 실패하면 아무 명령도 믿지 말고 다른 경로로 그린다.</returns>
    public uint Dispatch(nint commandList, nint color, nint depth, nint motion, nint reactive, nint output, float milliseconds, float sharpness, bool reset)
    {
        (int width, int height, int outputWidth, int outputHeight) = Size;
        var description = new DispatchDescription
        {
            Header = { Type = DispatchUpscale }, CommandList = commandList,
            Color = Texture(color, FormatColor, width, height, false), Depth = Texture(depth, FormatDepth, width, height, false),
            Motion = Texture(motion, FormatMotion, width, height, false), Reactive = Texture(reactive, FormatReactive, width, height, false),
            Output = Texture(output, FormatColor, outputWidth, outputHeight, true),
            JitterX = Jitter.X, JitterY = Jitter.Y, MotionScaleX = 1, MotionScaleY = 1,
            RenderWidth = (uint)width, RenderHeight = (uint)height, OutputWidth = (uint)outputWidth, OutputHeight = (uint)outputHeight,
            EnableSharpening = (byte)(sharpness > 0 ? 1 : 0), Sharpness = sharpness, FrameMilliseconds = Math.Clamp(milliseconds, 1f, 100f), PreExposure = 1,
            Reset = (byte)(reset ? 1 : 0),
            // 깊이 0.25(고정 표시)와 0.75(월드)가 서로 다른 앞뒤가 되도록 정한 가상의 카메라다.
            CameraNear = 1, CameraFar = 1000, CameraFov = 1, ViewToMeters = 1, Flags = DispatchNonLinearSrgb,
        };
        void* context = _context;
        return _dispatch(&context, &description);
    }

    /// <summary>텍스처 한 장의 설명을 만든다.</summary>
    private static Resource Texture(nint handle, uint format, int width, int height, bool unordered) => new()
    {
        Handle = handle, Type = 2, Format = format, Width = (uint)width, Height = (uint)height, Depth = 1, MipCount = 1,
        Usage = unordered ? 2u : 0u, State = unordered ? StateUnordered : StateComputeRead,
    };

    /// <summary>업스케일러를 해제한다. 호출자가 먼저 GPU 작업이 끝나기를 기다려야 한다.</summary>
    public void Dispose()
    {
        if (_context == null) return;
        void* context = _context; _context = null;
        _destroy(&context, null);
        NativeMemory.Free(_descriptions); _descriptions = null;
    }
}
