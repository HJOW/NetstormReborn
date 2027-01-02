using System.Runtime.InteropServices;

// NVIDIA DLSS SDK(NGX)를 감싼 연결 DLL로 DLSS 화면 확대를 부르는 부분이다.
namespace Netstorm.Client.Host;

/// <summary>
/// DLSS 업스케일러 하나를 소유한다. Windows x64의 Vulkan과 DirectX 12 출력 장치가 쓴다.
/// 사용법: 장치를 고른 뒤 <c>Requirement…</c>로 지원 여부를 묻고, 명령 목록을 기록하는 중에 <c>Create…</c>로 만들어 그 목록을 제출해 끝낸 다음
/// 화면마다 <see cref="Dispatch"/>를 부르며, GPU가 쉬는 동안 <see cref="Dispose"/>한다.
/// </summary>
/// <remarks>
/// 화면 확대만 쓴다. 프레임 보간과 Ray Reconstruction은 연결 DLL에도 없다. 모델을 내려받는 기능도 부르지 않는다.
/// 구조체 배치는 native/dlss/NetstormDlss.cpp와 같다. 2027-01-02 DN-DLSS-2(2.527)에서 추가했다. 리눅스는 사용자 지시로 미뤘다.
/// </remarks>
public sealed unsafe class DlssUpscaler : TemporalUpscaler
{
    /// <summary>C# 호출을 SDK로 잇는 연결 DLL의 이름이다.</summary>
    public const string BridgeLibrary = "NetstormDlss.dll";
    /// <summary>NVIDIA가 서명한 DLSS 본체의 이름이다.</summary>
    public const string ModelLibrary = "nvngx_dlss.dll";
    /// <summary>NVIDIA 라이선스가 요구하는 표기다. 시작 로딩 화면과 패치 크레딧에 쓴다. 로고는 쓰지 않는다(사용자 결정).</summary>
    public const string Notice = "NVIDIA DLSS Library - Copyright NVIDIA Corporation";
    /// <summary>모델을 바꿔 비교하는 진단 환경 변수다. 값은 J, K, L, M 중 하나다.</summary>
    private const string PresetVariable = "NETSTORM_DLSS_PRESET";

    /// <summary>만들 크기와 모델이다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct CreateInfo
    {
        /// <summary>확대 전 크기와 확대한 크기다.</summary>
        public uint RenderWidth, RenderHeight, OutputWidth, OutputHeight;
        /// <summary>SDK의 확대 방식 번호다.</summary>
        public int Quality;
        /// <summary>SDK의 모델 번호다.</summary>
        public uint Preset;
    }

    /// <summary>텍스처 한 장의 주소다. 형식과 크기는 Vulkan만 쓴다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Texture
    {
        /// <summary>자원과 Vulkan 이미지 뷰의 주소다.</summary>
        public nint Resource, View;
        /// <summary>VkFormat, 크기, 정렬을 맞추는 0이다.</summary>
        public uint Format, Width, Height, Reserved;
    }

    /// <summary>한 화면의 확대 입력이다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct EvaluateInfo
    {
        /// <summary>색, 깊이, 이전 위치까지의 이동, 결과다.</summary>
        public Texture Color, Depth, Motion, Output;
        /// <summary>색을 옮긴 픽셀 거리와 이전 화면부터 흐른 밀리초다.</summary>
        public float JitterX, JitterY, Milliseconds;
        /// <summary>1이면 이전 누적을 버린다.</summary>
        public int Reset;
    }

    /// <summary>읽은 연결 DLL이다. 프로그램이 끝날 때까지 내리지 않는다.</summary>
    private static nint _library;
    /// <summary>이 프로세스에서 DLSS를 한 번이라도 만들었는지다.</summary>
    private static bool _created;
    /// <summary>만든 DLSS를 모두 해제한 뒤 지원 여부를 다시 물으면 SDK가 돌려주는 "구현되지 않음"이다.</summary>
    private const int NotImplemented = unchecked((int)0xBAD00012);
    /// <summary>연결 DLL 안의 핸들이다. 해제하면 0이다.</summary>
    private nint _handle;

    /// <summary>SDK가 쓸 수 있는 폴더다. 쓸 수 없는 폴더를 주면 SDK가 이유 없이 실패할 수 있다.</summary>
    /// <remarks>시험은 사용자 폴더를 건드리지 않도록 임시 폴더로 바꾼다.</remarks>
    public static string? DataFolder { get; set; }

    /// <summary>DLSS에 필요한 두 DLL이 게임 폴더에 있고 이 프로세스에서 쓸 수 있는지다. GPU 지원은 따로 묻는다.</summary>
    public static bool FilesInstalled => FidelityFxUpscaler.Installed(BridgeLibrary) && FidelityFxUpscaler.Installed(ModelLibrary);

    /// <summary>만든 핸들을 보관한다.</summary>
    /// <param name="handle">연결 DLL의 핸들이다.</param><param name="size">원본과 출력 크기다.</param>
    private DlssUpscaler(nint handle, (int, int, int, int) size) : base(size) { _handle = handle; _created = true; }

    /// <summary>쓰는 모델의 SDK 번호다. DLSS 4.5에서 들어온 M이다.</summary>
    /// <remarks>
    /// SDK는 1.5배에 K, 2배에 M, 3배에 L을 권하지만 이 게임의 점 무늬 그림에서는 세 배율 모두 M이 가장 또렷하고 번짐이 적었다.
    /// 직접 정해 두면 드라이버 설정과 관계없이 같은 그림이 나온다. 2027-01-02 DN-DLSS-2(2.527)
    /// </remarks>
    public const uint Model = 13;

    /// <summary>배율에 맞는 SDK의 확대 방식 번호다.</summary>
    /// <param name="renderWidth">확대 전 폭이다.</param><param name="outputWidth">출력 폭이다.</param>
    /// <returns>1.5배 부근은 2(Quality), 2배 부근은 0(Performance), 3배 부근은 3(Ultra Performance)이다.</returns>
    public static int QualityFor(int renderWidth, int outputWidth) => ((double)outputWidth / renderWidth) switch { < 1.75 => 2, < 2.5 => 0, _ => 3 };

    /// <summary>DirectX 12 어댑터가 DLSS를 지원하는지 묻는다. 장치를 만들지 않는다.</summary>
    /// <param name="adapter">IDXGIAdapter의 주소다.</param>
    /// <returns>지원하면 빈 문자열, 아니면 원인이다.</returns>
    public static string RequirementDx12(nint adapter) => adapter == 0 ? "어댑터 없음" : Query((library, data, models) =>
        Supported(((delegate* unmanaged[Cdecl]<nint, nint, nint, nint, int>)NativeLibrary.GetExport(library, "NetstormDlssDx12Requirements"))(adapter, data, models, LogAddress)));

    /// <summary>Vulkan 물리 장치가 DLSS를 지원하는지 묻는다.</summary>
    /// <param name="instance">인스턴스다.</param><param name="physicalDevice">물리 장치다.</param>
    /// <returns>지원하면 빈 문자열, 아니면 원인이다.</returns>
    public static string RequirementVulkan(nint instance, nint physicalDevice) => Query((library, data, models) =>
        Supported(((delegate* unmanaged[Cdecl]<nint, nint, nint, nint, nint, int>)NativeLibrary.GetExport(library, "NetstormDlssVulkanRequirements"))(instance, physicalDevice, data, models, LogAddress)));

    /// <summary>이 프로세스에서 이미 만들어 본 뒤의 "구현되지 않음"은 지원하는 것으로 본다.</summary>
    /// <param name="code">SDK 결과다.</param>
    /// <remarks>장치를 다시 만들 때 DLSS를 잃지 않게 한다. 실제로 쓸 수 없으면 만들 때 실패해 FSR 1.0으로 넘어간다.</remarks>
    private static int Supported(int code) => code == NotImplemented && _created ? 0 : code;

    /// <summary>DLSS가 요구하는 Vulkan 확장 이름을 구한다.</summary>
    /// <param name="instance">인스턴스다. 인스턴스 확장을 물을 때는 0이다.</param><param name="physicalDevice">물리 장치다. 0이면 인스턴스 확장을 묻는다.</param>
    /// <returns>확장 이름이다. 파일이 없거나 물을 수 없으면 비어 있다.</returns>
    public static IReadOnlyList<string> VulkanExtensions(nint instance = 0, nint physicalDevice = 0)
    {
        // VkExtensionProperties는 이름 256바이트와 판 4바이트다.
        const int stride = 260, capacity = 64;
        byte* target = stackalloc byte[stride * capacity]; nint address = (nint)target; int count = 0;
        string failure = Query((library, data, models) =>
        {
            count = ((delegate* unmanaged[Cdecl]<nint, nint, nint, nint, nint, int, int>)NativeLibrary.GetExport(library, "NetstormDlssVulkanExtensions"))(instance, physicalDevice, data, models, address, capacity);
            return Math.Min(count, 0);
        });
        if (failure.Length != 0) return [];
        var names = new List<string>();
        // 고정 길이 이름을 문자열로 바꾼다.
        for (int index = 0; index < Math.Min(count, capacity); index++) names.Add(Marshal.PtrToStringUTF8(address + index * stride) ?? "");
        return names;
    }

    /// <summary>DirectX 12 장치에 DLSS를 만든다.</summary>
    /// <param name="device">ID3D12Device의 주소다.</param><param name="commandList">기록 중인 명령 목록이다. 성공하면 제출해 끝낸 뒤 쓴다.</param>
    /// <param name="size">원본과 출력 크기다.</param><param name="reason">실패 원인이다.</param>
    /// <returns>업스케일러, 실패하면 null이다.</returns>
    public static DlssUpscaler? CreateDx12(nint device, nint commandList, (int RenderWidth, int RenderHeight, int OutputWidth, int OutputHeight) size, out string reason)
    {
        CreateInfo info = Describe(size); nint handle = 0;
        reason = Query((library, data, models) =>
        {
            nint created = 0; CreateInfo copy = info;
            int code = ((delegate* unmanaged[Cdecl]<nint, nint, CreateInfo*, nint, nint, nint, nint*, int>)NativeLibrary.GetExport(library, "NetstormDlssCreateDx12"))(device, commandList, &copy, data, models, LogAddress, &created);
            handle = created; return code;
        });
        return handle == 0 ? null : new DlssUpscaler(handle, size);
    }

    /// <summary>Vulkan 장치에 DLSS를 만든다. 장치는 <see cref="VulkanExtensions"/>의 확장을 켜고 만들었어야 한다.</summary>
    /// <param name="instance">인스턴스다.</param><param name="physicalDevice">물리 장치다.</param><param name="device">논리 장치다.</param>
    /// <param name="instanceProc">vkGetInstanceProcAddr의 주소다.</param><param name="deviceProc">vkGetDeviceProcAddr의 주소다.</param>
    /// <param name="commandBuffer">기록 중인 명령 버퍼다. 성공하면 제출해 끝낸 뒤 쓴다.</param><param name="size">원본과 출력 크기다.</param><param name="reason">실패 원인이다.</param>
    /// <returns>업스케일러, 실패하면 null이다.</returns>
    public static DlssUpscaler? CreateVulkan(nint instance, nint physicalDevice, nint device, nint instanceProc, nint deviceProc, nint commandBuffer,
        (int RenderWidth, int RenderHeight, int OutputWidth, int OutputHeight) size, out string reason)
    {
        CreateInfo info = Describe(size); nint handle = 0;
        reason = Query((library, data, models) =>
        {
            nint created = 0; CreateInfo copy = info;
            int code = ((delegate* unmanaged[Cdecl]<nint, nint, nint, nint, nint, nint, CreateInfo*, nint, nint, nint, nint*, int>)NativeLibrary.GetExport(library, "NetstormDlssCreateVulkan"))(
                instance, physicalDevice, device, instanceProc, deviceProc, commandBuffer, &copy, data, models, LogAddress, &created);
            handle = created; return code;
        });
        return handle == 0 ? null : new DlssUpscaler(handle, size);
    }

    /// <inheritdoc/>
    /// <remarks>반응 마스크는 새 모델에서 쓰지 말라고 SDK 안내서가 정했으므로 넘기지 않는다.</remarks>
    public override string Dispatch(nint commandList, in TemporalFrame frame)
    {
        (int width, int height, int outputWidth, int outputHeight) = Size;
        // 형식 번호는 출력 장치가 만드는 R8G8B8A8_UNORM(37), R32_SFLOAT(100), R16G16_SFLOAT(83)의 VkFormat이다.
        var info = new EvaluateInfo
        {
            Color = Wrap(frame.Color, 37, width, height), Depth = Wrap(frame.Depth, 100, width, height), Motion = Wrap(frame.Motion, 83, width, height),
            Output = Wrap(frame.Output, 37, outputWidth, outputHeight), JitterX = Jitter.X, JitterY = Jitter.Y,
            Milliseconds = Math.Clamp(frame.Milliseconds, 1f, 100f), Reset = frame.Reset ? 1 : 0,
        };
        int code = ((delegate* unmanaged[Cdecl]<nint, nint, EvaluateInfo*, int>)NativeLibrary.GetExport(_library, "NetstormDlssEvaluate"))(_handle, commandList, &info);
        return code == 0 ? "" : "DLSS 실행 " + Describe(code);
    }

    /// <inheritdoc/>
    public override void Dispose()
    {
        if (_handle == 0) return;
        nint handle = _handle; _handle = 0;
        ((delegate* unmanaged[Cdecl]<nint, void>)NativeLibrary.GetExport(_library, "NetstormDlssDestroy"))(handle);
    }

    /// <summary>텍스처 주소에 형식과 크기를 붙인다.</summary>
    private static Texture Wrap(TemporalTexture texture, uint format, int width, int height) =>
        new() { Resource = texture.Resource, View = texture.View, Format = format, Width = (uint)width, Height = (uint)height };

    /// <summary>만들 크기와 모델을 채운다. 진단 환경 변수가 있으면 그 모델을 쓴다.</summary>
    private static CreateInfo Describe((int RenderWidth, int RenderHeight, int OutputWidth, int OutputHeight) size)
    {
        uint preset = Model;
        if (Environment.GetEnvironmentVariable(PresetVariable) is { Length: 1 } name && name[0] is >= 'J' and <= 'M') preset = (uint)(name[0] - 'A' + 1);
        return new()
        {
            RenderWidth = (uint)size.RenderWidth, RenderHeight = (uint)size.RenderHeight, OutputWidth = (uint)size.OutputWidth, OutputHeight = (uint)size.OutputHeight,
            Quality = QualityFor(size.RenderWidth, size.OutputWidth), Preset = preset,
        };
    }

    /// <summary>연결 DLL을 읽고 데이터 폴더와 DLSS DLL의 폴더를 넘겨 함수를 부른다.</summary>
    /// <param name="call">DLL, 데이터 폴더, DLSS DLL 폴더를 받아 SDK 결과를 돌려주는 동작이다.</param>
    /// <returns>성공하면 빈 문자열, 실패하면 원인이다.</returns>
    private static string Query(Func<nint, nint, nint, int> call)
    {
        if (!FilesInstalled) return BridgeLibrary + " 또는 " + ModelLibrary + " 없음";
        nint data = 0, models = 0;
        try
        {
            string folder = DataFolder ??= UserDataRoot.Resolve().Cache();
            Directory.CreateDirectory(folder);
            if (_library == 0) _library = NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, BridgeLibrary));
            data = Marshal.StringToHGlobalUni(folder); models = Marshal.StringToHGlobalUni(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
            int code = call(_library, data, models);
            return code == 0 ? "" : Describe(code);
        }
        catch (Exception error) when (error is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return error.Message;
        }
        finally { Marshal.FreeHGlobal(data); Marshal.FreeHGlobal(models); }
    }

    /// <summary>연결 DLL의 결과 번호를 읽을 수 있는 원인으로 바꾼다. 양수는 지원하지 않는 이유 비트, 음수는 SDK 오류다.</summary>
    private static string Describe(int code)
    {
        if (code < 0) return $"NGX 0x{code:X8}";
        var reasons = new List<string>();
        if ((code & 1) != 0) reasons.Add("SDK가 확인하지 못함");
        if ((code & 2) != 0) reasons.Add("드라이버가 오래됨");
        if ((code & 4) != 0) reasons.Add("GPU 미지원");
        if ((code & 8) != 0) reasons.Add("Windows가 오래됨");
        if ((code & 16) != 0) reasons.Add("이 플랫폼에 구현되지 않음");
        return reasons.Count == 0 ? $"NGX 미지원 {code}" : string.Join(", ", reasons);
    }

    /// <summary>SDK 기록을 받을 함수의 주소다. 진단을 켰을 때만 연결하며 아니면 0이다.</summary>
    private static nint LogAddress => Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1" ? (nint)(delegate* unmanaged[Cdecl]<byte*, int, int, void>)&Log : 0;

    /// <summary>SDK 기록 한 줄을 표준 오류에 남긴다. 여러 스레드에서 불릴 수 있다.</summary>
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void Log(byte* message, int level, int component) => Console.Error.WriteLine("DLSS: " + Marshal.PtrToStringUTF8((nint)message)?.TrimEnd());
}
