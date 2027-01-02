using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Netstorm.Client.Display;
using Vortice.ShaderCompiler;
using Vortice.Vulkan;

// Vulkan 1.1 Windows 출력 장치·스왑체인·GLSL→SPIR-V FSR 1.0/AA 경로다.
namespace Netstorm.Client.Host;

/// <summary>
/// Vulkan으로 8비트 논리 화면의 RGBA를 표면에 올리고 AA·FSR 1.0 EASU/RCAS·레터박스를 실행한다.
/// 사용법: <see cref="Create"/>로 창 소유 시점에 만들고 매 프레임 <see cref="Present"/>에 RGBA 픽셀과 출력 사각형을 넘긴다.
/// </summary>
/// <remarks>2026-12-22 DN-GFX-5에서 Windows Vulkan 우선 출력 경로로 추가했다. 기존 DirectX 12 presenter와 같은 공개 계약을 따른다.</remarks>
public sealed unsafe partial class VulkanScreenPresenter : IDisposable
{
    /// <summary>중간 텍스처와 CPU RGBA의 공통 픽셀 형식이다.</summary>
    private const VkFormat ColorFormat = VkFormat.R8G8B8A8Unorm;
    /// <summary>셰이더가 읽는 두 번째 이후 패스의 공통 레이아웃이다.</summary>
    private const VkImageLayout SampledLayout = VkImageLayout.ShaderReadOnlyOptimal;
    /// <summary>Vulkan에서 큐 패밀리 미지정을 뜻하는 값이다.</summary>
    private const uint QueueFamilyIgnored = 0xFFFFFFFF;
    /// <summary>정점 셰이더가 사용하는 유일한 진입점이다.</summary>
    private static readonly byte[] MainEntryPoint = Encoding.ASCII.GetBytes("main\0");
    /// <summary>Vulkan 장치 손실을 나타내는 결과들이다.</summary>
    private static readonly VkResult[] DeviceLostResults =
    [
        VkResult.ErrorDeviceLost, VkResult.ErrorInitializationFailed, VkResult.ErrorSurfaceLostKHR,
        VkResult.ErrorOutOfDeviceMemory, VkResult.ErrorOutOfHostMemory,
    ];
    /// <summary>MSVC C 런타임의 DLL 로드 요청을 거부하는 실패 원인들이다.</summary>
    private static readonly string VulkanLibrary = OperatingSystem.IsWindows() ? "vulkan-1.dll" : "libvulkan.so.1";

    /// <summary>SDL 창에서 얻은 Windows HWND다. 표면과 스왑체인을 이 창에 묶는다.</summary>
    private readonly nint _windowHandle;
    /// <summary>Vulkan 인스턴스다.</summary>
    private VkInstance _instance;
    /// <summary>현재 HWND에 만든 표면이다.</summary>
    private VkSurfaceKHR _surface;
    /// <summary>선택한 물리 장치다.</summary>
    private VkPhysicalDevice _physicalDevice;
    /// <summary>논리 장치다.</summary>
    private VkDevice _device;
    /// <summary>그래픽과 표시를 함께 지원하는 큐다.</summary>
    private VkQueue _queue;
    /// <summary>선택한 큐 패밀리 번호다.</summary>
    private uint _queueFamily;
    /// <summary>인스턴스 수준 함수 표다.</summary>
    private VkInstanceApi _instanceApi = null!;
    /// <summary>장치 수준 함수 표다.</summary>
    private VkDeviceApi _deviceApi = null!;
    /// <summary>현재 스왑체인이다.</summary>
    private VkSwapchainKHR _swapChain;
    /// <summary>스왑체인의 픽셀 형식이다.</summary>
    private VkFormat _swapchainFormat;
    /// <summary>스왑체인의 현재 크기다.</summary>
    private VkExtent2D _swapExtent;
    /// <summary>스왑체인 이미지 목록이다.</summary>
    private VkImage[] _swapImages = [];
    /// <summary>스왑체인 이미지 뷰 목록이다.</summary>
    private VkImageView[] _swapViews = [];
    /// <summary>스왑체인 프레임버퍼 목록이다.</summary>
    private VkFramebuffer[] _swapFramebuffers = [];
    /// <summary>스왑체인 이미지별 현재 이미지 레이아웃이다.</summary>
    private VkImageLayout[] _swapLayouts = [];
    /// <summary>스왑체인 이미지가 표면의 최신 크기와 달라졌는지다.</summary>
    private bool _swapchainOutOfDate;
    /// <summary>최종 출력 패스의 렌더패스다.</summary>
    private VkRenderPass _swapRenderPass;
    /// <summary>중간 AA/FSR 대상의 렌더패스다.</summary>
    private VkRenderPass _internalRenderPass;
    /// <summary>명령 버퍼를 할당한 풀이다.</summary>
    private VkCommandPool _commandPool;
    /// <summary>프레임마다 기록하는 주 명령 버퍼다.</summary>
    private VkCommandBuffer _commandBuffer;
    /// <summary>이미지 획득 대기 세마포어다.</summary>
    private VkSemaphore _imageAvailable;
    /// <summary>제출 완료 후 표시 대기 세마포어다.</summary>
    private VkSemaphore _renderFinished;
    /// <summary>픽셀 복사에 쓰는 선형 텍스처 샘플러다.</summary>
    private VkSampler _sampler;
    /// <summary>한 샘플러 테이블을 가진 디스크립터 셋 레이아웃이다.</summary>
    private VkDescriptorSetLayout _descriptorSetLayout;
    /// <summary>디스크립터 셋을 할당한 풀이다.</summary>
    private VkDescriptorPool _descriptorPool;
    /// <summary>공통 푸시 상수와 디스크립터 레이아웃을 쓰는 파이프라인 레이아웃이다.</summary>
    private VkPipelineLayout _pipelineLayout;
    /// <summary>최종 출력 파이프라인이다.</summary>
    private VkPipeline _outputPipeline;
    /// <summary>안티앨리어싱 파이프라인이다.</summary>
    private VkPipeline _aaPipeline;
    /// <summary>FSR EASU 확대 파이프라인이다.</summary>
    private VkPipeline _easuPipeline;
    /// <summary>FSR RCAS 선명화 파이프라인이다.</summary>
    private VkPipeline _rcasPipeline;
    /// <summary>원본·AA·EASU·RCAS 결과를 바인딩하는 디스크립터 셋이다.</summary>
    private VkDescriptorSet _sourceSet, _smoothedSet, _scaledSet, _finalSet;
    /// <summary>원본 업로드 스테이징 버퍼다.</summary>
    private VkBuffer _uploadBuffer;
    /// <summary>업로드 버퍼 메모리다.</summary>
    private VkDeviceMemory _uploadMemory;
    /// <summary>업로드 버퍼의 매핑 주소다.</summary>
    private byte* _uploadMapped;
    /// <summary>업로드 버퍼 용량이다.</summary>
    private ulong _uploadCapacity;
    /// <summary>원본 RGBA 텍스처다.</summary>
    private VkImage _sourceTexture;
    /// <summary>원본 텍스처 뷰다.</summary>
    private VkImageView _sourceView;
    /// <summary>원본 텍스처 메모리다.</summary>
    private VkDeviceMemory _sourceMemory;
    /// <summary>원본 텍스처의 현재 레이아웃이다.</summary>
    private VkImageLayout _sourceLayout;
    /// <summary>AA 출력 텍스처다.</summary>
    private VkImage _smoothedTexture;
    /// <summary>AA 결과 뷰다.</summary>
    private VkImageView _smoothedView;
    /// <summary>AA 결과 프레임버퍼다.</summary>
    private VkFramebuffer _smoothedFramebuffer;
    /// <summary>AA 결과 메모리다.</summary>
    private VkDeviceMemory _smoothedMemory;
    /// <summary>AA 결과 레이아웃이다.</summary>
    private VkImageLayout _smoothedLayout;
    /// <summary>EASU 확대 결과 텍스처다.</summary>
    private VkImage _scaledTexture;
    /// <summary>EASU 결과 뷰다.</summary>
    private VkImageView _scaledView;
    /// <summary>EASU 결과 프레임버퍼다.</summary>
    private VkFramebuffer _scaledFramebuffer;
    /// <summary>EASU 결과 메모리다.</summary>
    private VkDeviceMemory _scaledMemory;
    /// <summary>EASU 결과 레이아웃이다.</summary>
    private VkImageLayout _scaledLayout;
    /// <summary>RCAS 최종 결과 텍스처다.</summary>
    private VkImage _finalTexture;
    /// <summary>RCAS 결과 뷰다.</summary>
    private VkImageView _finalView;
    /// <summary>RCAS 결과 프레임버퍼다.</summary>
    private VkFramebuffer _finalFramebuffer;
    /// <summary>RCAS 결과 메모리다.</summary>
    private VkDeviceMemory _finalMemory;
    /// <summary>RCAS 결과 레이아웃이다.</summary>
    private VkImageLayout _finalLayout;
    /// <summary>현재 원본 텍스처 폭이다.</summary>
    private int _sourceWidth;
    /// <summary>현재 원본 텍스처 높이다.</summary>
    private int _sourceHeight;
    /// <summary>현재 확대 대상 폭이다.</summary>
    private int _destWidth;
    /// <summary>현재 확대 대상 높이다.</summary>
    private int _destHeight;
    /// <summary>해제 여부다.</summary>
    private bool _disposed;

    /// <summary>창을 만들지 않고 이 PC에 Vulkan 로더와 GPU가 있는지 확인한다.</summary>
    /// <returns>인스턴스를 만들고 물리 장치를 하나라도 찾으면 참이다.</returns>
    /// <remarks>2026-12-22 DN-GFX-7에서 옵션 메뉴의 지원 판정용으로 추가했다.</remarks>
    public static bool IsSupported()
    {
        VulkanScreenPresenter? probe = null;
        try
        {
            // 인스턴스와 장치 열거만 하고 표면·스왑체인은 만들지 않는다.
            if (Vulkan.vkInitialize(VulkanLibrary) != VkResult.Success) return false;
            probe = new VulkanScreenPresenter(0);
            probe.CreateInstance();
            uint count = 0;
            return probe._instanceApi.vkEnumeratePhysicalDevices(&count, null) == VkResult.Success && count > 0;
        }
        catch (Exception) { return false; }
        finally { probe?.Dispose(); }
    }

    /// <summary>같은 창에 Vulkan 장치·표면·스왑체인·셰이더를 준비한다. 실패하면 만든 자원을 모두 반납한다.</summary>
    /// <param name="windowHandle">SDL 창의 실제 Windows HWND다.</param>
    /// <param name="reason">성공하면 빈 문자열, 실패하면 원인이다.</param>
    /// <returns>준비된 presenter, 실패하면 null이다.</returns>
    public static VulkanScreenPresenter? Create(nint windowHandle, out string reason)
    {
        reason = "";
        // Linux는 SDL의 X11 창에만 표면을 만든다. 다른 표시 서버는 OpenGL 경로를 쓴다. 2026-12-27 R10-06(2.489)
        if (!OperatingSystem.IsWindows() && SdlLibrary.NativeWindow(windowHandle).Kind != SdlLibrary.X11) { reason = "X11 창이 아니다"; return null; }
        if (windowHandle == 0) { reason = "SDL 창 HWND가 없다"; return null; }
        VulkanScreenPresenter? presenter = null;
        try
        {
            // 생성 도중 예외가 나면 부분 자원을 정리하고 원인을 호출자에게 돌려준다.
            presenter = new VulkanScreenPresenter(windowHandle);
            presenter.Initialize();
            return presenter;
        }
        catch (Exception error)
        {
            reason = error.Message;
            // 진단 환경 변수에서만 실패 호출 위치를 표준 오류에 남긴다.
            if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1") Console.Error.WriteLine(error);
            presenter?.Dispose();
            return null;
        }
    }

    /// <summary>창 핸들을 보관한다. 실제 장치와 표면 생성은 Initialize에서 한다.</summary>
    private VulkanScreenPresenter(nint windowHandle)
    {
        _windowHandle = windowHandle;
    }

    /// <summary>인스턴스·표면·장치·스왑체인·셰이더·파이프라인·디스크립터·동기화 개체를 순서대로 만든다.</summary>
    private void Initialize()
    {
        VkResult initResult = Vulkan.vkInitialize(VulkanLibrary);
        Check(initResult, "Vulkan 로더 초기화");
        CreateInstance();
        CreateSurface();
        PickPhysicalDevice();
        CreateDevice();
        CreateCommandResources();
        CreateShaderResources();
        // 렌더패스는 표면 형식에 맞아야 하므로 스왑체인(첫 Present에서 생성)보다 먼저 형식을 정한다.
        _swapchainFormat = ChooseSurfaceFormat();
        CreateDescriptors();
        CreatePipelines();
    }

    /// <summary>창 표면 확장과 시간 누적 확대가 요구하는 확장을 켠 인스턴스를 만든다.</summary>
    private void CreateInstance()
    {
        nint appName = Marshal.StringToHGlobalAnsi("NetstormReborn");
        nint engineName = Marshal.StringToHGlobalAnsi("NetstormReborn");
        string[] names = ["VK_KHR_surface", OperatingSystem.IsWindows() ? "VK_KHR_win32_surface" : "VK_KHR_xlib_surface"];
        nint[] extensions = [.. names.Union(TemporalInstanceExtensions()).Select(Marshal.StringToHGlobalAnsi)];
        try
        {
            var application = new VkApplicationInfo
            {
                sType = VkStructureType.ApplicationInfo,
                pApplicationName = (byte*)appName,
                applicationVersion = new VkVersion(1),
                pEngineName = (byte*)engineName,
                engineVersion = new VkVersion(1),
                // FSR 3.1과 DLSS의 셰이더는 1.2 이상이 필요하다. DLL이 없으면 전과 같은 1.1을 쓴다. 2026-12-28 DN-FSR31-3(2.491)
                apiVersion = FidelityFxUpscaler.Installed(FidelityFxUpscaler.VulkanLibrary) || DlssUpscaler.FilesInstalled ? VkVersion.Version_1_3 : VkVersion.Version_1_1,
            };
            fixed (nint* first = extensions)
            {
                var createInfo = new VkInstanceCreateInfo
                {
                    sType = VkStructureType.InstanceCreateInfo,
                    pApplicationInfo = &application,
                    enabledExtensionCount = (uint)extensions.Length,
                    ppEnabledExtensionNames = (byte**)first,
                };
                VkInstance instance = _instance;
                Check(Vulkan.vkCreateInstance(&createInfo, &instance), "Vulkan 인스턴스 생성");
                _instance = instance;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(appName);
            Marshal.FreeHGlobal(engineName);
            Array.ForEach(extensions, Marshal.FreeHGlobal);
        }
        _instanceApi = Vulkan.GetApi(_instance);
    }

    /// <summary>SDL HWND에 Windows 표면을 만든다.</summary>
    private void CreateSurface()
    {
        if (!OperatingSystem.IsWindows())
        {
            // Xlib 표면은 SDL이 가진 Display와 창 번호를 빌린다.
            (_, nint display, nint window) = SdlLibrary.NativeWindow(_windowHandle);
            var xlib = new VkXlibSurfaceCreateInfoKHR { sType = VkStructureType.XlibSurfaceCreateInfoKHR, dpy = display, window = (nuint)window };
            VkSurfaceKHR linux = _surface;
            Check(_instanceApi.vkCreateXlibSurfaceKHR(&xlib, &linux), "Vulkan X11 표면 생성");
            _surface = linux; return;
        }
        var createInfo = new VkWin32SurfaceCreateInfoKHR
        {
            sType = VkStructureType.Win32SurfaceCreateInfoKHR,
            hinstance = GetModuleHandleW(0),
            hwnd = SurfaceWindow,
        };
        VkSurfaceKHR surface = _surface;
        Check(_instanceApi.vkCreateWin32SurfaceKHR(&createInfo, &surface), "Vulkan Win32 표면 생성");
        _surface = surface;
    }

    /// <summary>그래픽 큐와 표면 표시를 지원하는 물리 장치와 큐 패밀리를 고른다.</summary>
    private void PickPhysicalDevice()
    {
        uint count = 0;
        Check(_instanceApi.vkEnumeratePhysicalDevices(&count, null), "Vulkan 물리 장치 수 조회");
        if (count == 0) throw new InvalidOperationException("Vulkan을 지원하는 GPU가 없다");
        var devices = new VkPhysicalDevice[count];
        fixed (VkPhysicalDevice* pointer = devices)
            Check(_instanceApi.vkEnumeratePhysicalDevices(&count, pointer), "Vulkan 물리 장치 열거");
        string lastReason = "Vulkan 장치를 찾지 못했다";
        // 물리 장치를 돌며 요구 조건을 만족하는 것을 고른다.
        for (int index = 0; index < (int)count; index++)
        {
            VkPhysicalDevice candidate = devices[index];
            uint familyCount = 0;
            _instanceApi.vkGetPhysicalDeviceQueueFamilyProperties(candidate, &familyCount, null);
            if (familyCount == 0) continue;
            var families = new VkQueueFamilyProperties[familyCount];
            fixed (VkQueueFamilyProperties* pointer = families)
                _instanceApi.vkGetPhysicalDeviceQueueFamilyProperties(candidate, &familyCount, pointer);
            for (uint family = 0; family < familyCount; family++)
            {
                // 그래픽 명령과 창 표시를 모두 지원하는 큐 패밀리만 고른다.
                if ((families[family].queueFlags & VkQueueFlags.Graphics) == 0 || families[family].queueCount == 0) continue;
                VkBool32 supported = false;
                if (_instanceApi.vkGetPhysicalDeviceSurfaceSupportKHR(candidate, family, _surface, &supported) != VkResult.Success) continue;
                if (supported == false) continue;
                // 표면 형식·표시 모드를 하나라도 제공해야 스왑체인을 만들 수 있다.
                if (!SurfaceUsable(candidate)) { lastReason = "표면 형식·표시 모드가 없는 장치"; continue; }
                _physicalDevice = candidate;
                _queueFamily = family;
                return;
            }
        }
        throw new InvalidOperationException(lastReason);
    }

    /// <summary>물리 장치 표면에 사용할 형식과 표시 모드가 있는지 확인한다.</summary>
    private bool SurfaceUsable(VkPhysicalDevice device)
    {
        uint formatCount = 0;
        if (_instanceApi.vkGetPhysicalDeviceSurfaceFormatsKHR(device, _surface, &formatCount, null) != VkResult.Success || formatCount == 0) return false;
        uint modeCount = 0;
        if (_instanceApi.vkGetPhysicalDeviceSurfacePresentModesKHR(device, _surface, &modeCount, null) != VkResult.Success || modeCount == 0) return false;
        return true;
    }

    /// <summary>VK_KHR_swapchain 확장과 큐 하나를 가진 논리 장치를 만들고 장치 함수 표를 얻는다.</summary>
    private void CreateDevice()
    {
        float priority = 1.0f;
        var queueInfo = new VkDeviceQueueCreateInfo
        {
            sType = VkStructureType.DeviceQueueCreateInfo,
            queueFamilyIndex = _queueFamily,
            queueCount = 1,
            pQueuePriorities = &priority,
        };
        nint swapchainExt = Marshal.StringToHGlobalAnsi("VK_KHR_swapchain");
        try
        {
            if (TryCreateTemporalDevice(&queueInfo)) goto Created; // FSR 3.1·DLSS용 기능을 켠 장치를 먼저 시도한다. 2026-12-28 DN-FSR31-3(2.491)
            byte* extension = (byte*)swapchainExt;
            var createInfo = new VkDeviceCreateInfo
            {
                sType = VkStructureType.DeviceCreateInfo,
                queueCreateInfoCount = 1,
                pQueueCreateInfos = &queueInfo,
                enabledExtensionCount = 1,
                ppEnabledExtensionNames = &extension,
            };
            VkDevice device = _device;
            Check(_instanceApi.vkCreateDevice(_physicalDevice, &createInfo, &device), "Vulkan 논리 장치 생성");
            _device = device;
        Created:;
        }
        finally { Marshal.FreeHGlobal(swapchainExt); }
        _deviceApi = Vulkan.GetApi(_instance, _device);
        VkQueue queue = _queue;
        _deviceApi.vkGetDeviceQueue(_queueFamily, 0, &queue);
        _queue = queue;
    }

    /// <summary>명령 풀·주 명령 버퍼·세마포어를 만든다.</summary>
    private void CreateCommandResources()
    {
        var poolInfo = new VkCommandPoolCreateInfo
        {
            sType = VkStructureType.CommandPoolCreateInfo,
            flags = VkCommandPoolCreateFlags.ResetCommandBuffer,
            queueFamilyIndex = _queueFamily,
        };
        VkCommandPool commandPool = _commandPool;
        Check(_deviceApi.vkCreateCommandPool(&poolInfo, &commandPool), "Vulkan 명령 풀 생성");
        _commandPool = commandPool;
        var bufferInfo = new VkCommandBufferAllocateInfo
        {
            sType = VkStructureType.CommandBufferAllocateInfo,
            commandPool = _commandPool,
            level = VkCommandBufferLevel.Primary,
            commandBufferCount = 1,
        };
        VkCommandBuffer commandBuffer = _commandBuffer;
        Check(_deviceApi.vkAllocateCommandBuffers(&bufferInfo, &commandBuffer), "Vulkan 명령 버퍼 할당");
        _commandBuffer = commandBuffer;
        var semaphoreInfo = new VkSemaphoreCreateInfo { sType = VkStructureType.SemaphoreCreateInfo };
        VkSemaphore imageAvailable = _imageAvailable, renderFinished = _renderFinished;
        Check(_deviceApi.vkCreateSemaphore(&semaphoreInfo, &imageAvailable), "Vulkan 이미지 획득 세마포어 생성");
        Check(_deviceApi.vkCreateSemaphore(&semaphoreInfo, &renderFinished), "Vulkan 표시 대기 세마포어 생성");
        _imageAvailable = imageAvailable; _renderFinished = renderFinished;
    }

    /// <summary>셰이더에 쓰는 선형 클램프 샘플러와 디스크립터 레이아웃·파이프라인 레이아웃을 준비한다.</summary>
    private void CreateShaderResources()
    {
        var samplerInfo = new VkSamplerCreateInfo
        {
            sType = VkStructureType.SamplerCreateInfo,
            magFilter = VkFilter.Linear,
            minFilter = VkFilter.Linear,
            mipmapMode = VkSamplerMipmapMode.Nearest,
            addressModeU = VkSamplerAddressMode.ClampToEdge,
            addressModeV = VkSamplerAddressMode.ClampToEdge,
            addressModeW = VkSamplerAddressMode.ClampToEdge,
            mipLodBias = 0,
            anisotropyEnable = false,
            compareEnable = false,
            minLod = 0,
            maxLod = 0,
        };
        VkSampler sampler = _sampler;
        Check(_deviceApi.vkCreateSampler(&samplerInfo, &sampler), "Vulkan 샘플러 생성");
        _sampler = sampler;
        var binding = new VkDescriptorSetLayoutBinding
        {
            binding = 0,
            descriptorType = VkDescriptorType.CombinedImageSampler,
            descriptorCount = 1,
            stageFlags = VkShaderStageFlags.Fragment,
        };
        var layoutInfo = new VkDescriptorSetLayoutCreateInfo
        {
            sType = VkStructureType.DescriptorSetLayoutCreateInfo,
            bindingCount = 1,
            pBindings = &binding,
        };
        VkDescriptorSetLayout setLayout = _descriptorSetLayout;
        Check(_deviceApi.vkCreateDescriptorSetLayout(&layoutInfo, &setLayout), "Vulkan 디스크립터 셋 레이아웃 생성");
        _descriptorSetLayout = setLayout;
        var range = new VkPushConstantRange { stageFlags = VkShaderStageFlags.Fragment, offset = 0, size = 32 };
        VkDescriptorSetLayout setLayoutForPush = _descriptorSetLayout;
        var pipelineLayoutInfo = new VkPipelineLayoutCreateInfo
        {
            sType = VkStructureType.PipelineLayoutCreateInfo,
            setLayoutCount = 1,
            pSetLayouts = &setLayoutForPush,
            pushConstantRangeCount = 1,
            pPushConstantRanges = &range,
        };
        VkPipelineLayout pipelineLayout = _pipelineLayout;
        Check(_deviceApi.vkCreatePipelineLayout(&pipelineLayoutInfo, &pipelineLayout), "Vulkan 파이프라인 레이아웃 생성");
        _pipelineLayout = pipelineLayout;
    }

    /// <summary>다섯 텍스처를 담는 디스크립터 풀과 전용 셋 다섯 개를 만든다.</summary>
    private void CreateDescriptors()
    {
        var poolSize = new VkDescriptorPoolSize(VkDescriptorType.CombinedImageSampler, 5);
        var poolInfo = new VkDescriptorPoolCreateInfo
        {
            sType = VkStructureType.DescriptorPoolCreateInfo,
            maxSets = 5,
            poolSizeCount = 1,
            pPoolSizes = &poolSize,
        };
        VkDescriptorPool pool = _descriptorPool;
        Check(_deviceApi.vkCreateDescriptorPool(&poolInfo, &pool), "Vulkan 디스크립터 풀 생성");
        _descriptorPool = pool;
        var layouts = stackalloc VkDescriptorSetLayout[5];
        // 설명자 집합 5개에 같은 레이아웃을 지정한다.
        for (int index = 0; index < 5; index++) layouts[index] = _descriptorSetLayout;
        var allocateInfo = new VkDescriptorSetAllocateInfo
        {
            sType = VkStructureType.DescriptorSetAllocateInfo,
            descriptorPool = _descriptorPool,
            descriptorSetCount = 5,
            pSetLayouts = layouts,
        };
        var sets = stackalloc VkDescriptorSet[5];
        Check(_deviceApi.vkAllocateDescriptorSets(&allocateInfo, sets), "Vulkan 디스크립터 셋 할당");
        _sourceSet = sets[0];
        _smoothedSet = sets[1];
        _scaledSet = sets[2];
        _finalSet = sets[3];
        _temporalSet = sets[4];
    }

    /// <summary>두 렌더패스와 네 그래픽 파이프라인을 만든다. 표면 형식은 이미 정해져 있어야 한다.</summary>
    private void CreatePipelines()
    {
        _swapRenderPass = CreateRenderPass(_swapchainFormat);
        _internalRenderPass = CreateRenderPass(ColorFormat);
        byte[] vertexSource = ShaderSource("vertex.glsl", OutputVertexSource, ShaderKind.GLSL_VertexShader);
        byte[] outputSource = ShaderSource("output.glsl", OutputFragmentSource, ShaderKind.GLSL_FragmentShader);
        byte[] aaSource = ShaderSource("antialias.glsl", AntiAliasSource, ShaderKind.GLSL_FragmentShader);
        byte[] easuSource = ShaderSource("easu.glsl", BuildEasuSource(), ShaderKind.GLSL_FragmentShader);
        byte[] rcasSource = ShaderSource("rcas.glsl", BuildRcasSource(), ShaderKind.GLSL_FragmentShader);
        VkShaderModule vertexModule = CreateShaderModule(vertexSource);
        try
        {
            _outputPipeline = CreateGraphicsPipeline(_swapRenderPass, vertexModule, CreateShaderModule(outputSource));
            _aaPipeline = CreateGraphicsPipeline(_internalRenderPass, vertexModule, CreateShaderModule(aaSource));
            _easuPipeline = CreateGraphicsPipeline(_internalRenderPass, vertexModule, CreateShaderModule(easuSource));
            _rcasPipeline = CreateGraphicsPipeline(_internalRenderPass, vertexModule, CreateShaderModule(rcasSource));
            if (SupportsTemporal(Upscaler.Fsr31) || SupportsTemporal(Upscaler.Dlss)) _jitterPipeline = CreateGraphicsPipeline(_internalRenderPass, vertexModule, CreateShaderModule(ShaderSource("jitter.glsl", JitterSource, ShaderKind.GLSL_FragmentShader)));
        }
        finally { _deviceApi.vkDestroyShaderModule(vertexModule); }
    }

    /// <summary>
    /// 외부 출력 없는 단일 색 첨부 렌더패스를 만든다. 시작·끝 레이아웃은 모두 색 첨부이며
    /// 앞뒤 전이는 호출자가 명시 배리어로 처리해 추적 값과 실제 레이아웃을 일치시킨다.
    /// </summary>
    private VkRenderPass CreateRenderPass(VkFormat format)
    {
        var attachment = new VkAttachmentDescription
        {
            format = format,
            samples = VkSampleCountFlags.Count1,
            loadOp = VkAttachmentLoadOp.Clear,
            storeOp = VkAttachmentStoreOp.Store,
            stencilLoadOp = VkAttachmentLoadOp.DontCare,
            stencilStoreOp = VkAttachmentStoreOp.DontCare,
            initialLayout = VkImageLayout.ColorAttachmentOptimal,
            finalLayout = VkImageLayout.ColorAttachmentOptimal,
        };
        var reference = new VkAttachmentReference(0, VkImageLayout.ColorAttachmentOptimal);
        var subpass = new VkSubpassDescription
        {
            pipelineBindPoint = VkPipelineBindPoint.Graphics,
            colorAttachmentCount = 1,
            pColorAttachments = &reference,
        };
        var info = new VkRenderPassCreateInfo
        {
            sType = VkStructureType.RenderPassCreateInfo,
            attachmentCount = 1,
            pAttachments = &attachment,
            subpassCount = 1,
            pSubpasses = &subpass,
        };
        VkRenderPass pass;
        Check(_deviceApi.vkCreateRenderPass(&info, &pass), "Vulkan 렌더패스 생성");
        return pass;
    }

    /// <summary>GLSL 원본을 SPIR-V로 컴파일한다. 실패하면 shaderc 진단을 예외에 담는다.</summary>
    private static byte[] ShaderSource(string name, string source, ShaderKind stage)
    {
        using var compiler = new Compiler();
        var options = new CompilerOptions
        {
            ShaderStage = stage,
            TargetEnv = TargetEnvironmentVersion.Vulkan_1_1,
            TargetSpv = SpirVVersion.Version_1_3,
        };
        CompileResult result = compiler.Compile(source, name, options);
        if (result.Status != CompilationStatus.Success || result.Bytecode.Length == 0)
            throw new InvalidOperationException("Vulkan GLSL 컴파일 실패(" + name + "): " + result.ErrorMessage);
        return result.Bytecode;
    }

    /// <summary>SPIR-V 바이트로 셰이더 모듈을 만든다.</summary>
    private VkShaderModule CreateShaderModule(byte[] bytecode)
    {
        fixed (byte* code = bytecode)
        {
            var info = new VkShaderModuleCreateInfo
            {
                sType = VkStructureType.ShaderModuleCreateInfo,
                codeSize = (UIntPtr)bytecode.Length,
                pCode = (uint*)code,
            };
            VkShaderModule module;
            Check(_deviceApi.vkCreateShaderModule(&info, &module), "Vulkan 셰이더 모듈 생성");
            return module;
        }
    }

    /// <summary>한 정점 셰이더와 한 픽셀 셰이더·단일 렌더타깃으로 그래픽 파이프라인을 만든다.</summary>
    private VkPipeline CreateGraphicsPipeline(VkRenderPass pass, VkShaderModule vertex, VkShaderModule pixel)
    {
        // 픽셀 모듈은 파이프라인 생성 뒤 바로 반납한다.
        try
        {
            var stages = stackalloc VkPipelineShaderStageCreateInfo[2];
            fixed (byte* entry = MainEntryPoint)
            {
                stages[0] = new VkPipelineShaderStageCreateInfo
                {
                    sType = VkStructureType.PipelineShaderStageCreateInfo, stage = VkShaderStageFlags.Vertex,
                    module = vertex, pName = entry,
                };
                stages[1] = new VkPipelineShaderStageCreateInfo
                {
                    sType = VkStructureType.PipelineShaderStageCreateInfo, stage = VkShaderStageFlags.Fragment,
                    module = pixel, pName = entry,
                };
                var vertexInput = new VkPipelineVertexInputStateCreateInfo { sType = VkStructureType.PipelineVertexInputStateCreateInfo };
                var assembly = new VkPipelineInputAssemblyStateCreateInfo
                {
                    sType = VkStructureType.PipelineInputAssemblyStateCreateInfo,
                    topology = VkPrimitiveTopology.TriangleList,
                };
                var viewport = new VkPipelineViewportStateCreateInfo
                {
                    sType = VkStructureType.PipelineViewportStateCreateInfo,
                    viewportCount = 1, scissorCount = 1,
                };
                var raster = new VkPipelineRasterizationStateCreateInfo
                {
                    sType = VkStructureType.PipelineRasterizationStateCreateInfo,
                    polygonMode = VkPolygonMode.Fill,
                    cullMode = VkCullModeFlags.None,
                    frontFace = VkFrontFace.Clockwise,
                    lineWidth = 1.0f,
                };
                var multisample = new VkPipelineMultisampleStateCreateInfo
                {
                    sType = VkStructureType.PipelineMultisampleStateCreateInfo,
                    rasterizationSamples = VkSampleCountFlags.Count1,
                };
                var blendAttachment = new VkPipelineColorBlendAttachmentState
                {
                    blendEnable = false,
                    srcColorBlendFactor = VkBlendFactor.One, dstColorBlendFactor = VkBlendFactor.Zero,
                    colorBlendOp = VkBlendOp.Add,
                    srcAlphaBlendFactor = VkBlendFactor.One, dstAlphaBlendFactor = VkBlendFactor.Zero,
                    alphaBlendOp = VkBlendOp.Add,
                    colorWriteMask = VkColorComponentFlags.R | VkColorComponentFlags.G | VkColorComponentFlags.B | VkColorComponentFlags.A,
                };
                var blend = new VkPipelineColorBlendStateCreateInfo
                {
                    sType = VkStructureType.PipelineColorBlendStateCreateInfo,
                    attachmentCount = 1, pAttachments = &blendAttachment,
                };
                var dynamicStates = stackalloc VkDynamicState[2];
                dynamicStates[0] = VkDynamicState.Viewport;
                dynamicStates[1] = VkDynamicState.Scissor;
                var dynamic = new VkPipelineDynamicStateCreateInfo
                {
                    sType = VkStructureType.PipelineDynamicStateCreateInfo,
                    dynamicStateCount = 2, pDynamicStates = dynamicStates,
                };
                var pipelineInfo = new VkGraphicsPipelineCreateInfo
                {
                    sType = VkStructureType.GraphicsPipelineCreateInfo,
                    stageCount = 2, pStages = stages,
                    pVertexInputState = &vertexInput,
                    pInputAssemblyState = &assembly,
                    pViewportState = &viewport,
                    pRasterizationState = &raster,
                    pMultisampleState = &multisample,
                    pColorBlendState = &blend,
                    pDynamicState = &dynamic,
                    layout = _pipelineLayout,
                    renderPass = pass,
                    subpass = 0,
                    basePipelineHandle = VkPipeline.Null,
                    basePipelineIndex = -1,
                };
                VkPipeline pipeline;
                Check(_deviceApi.vkCreateGraphicsPipelines(VkPipelineCache.Null, 1, &pipelineInfo, &pipeline), "Vulkan 그래픽 파이프라인 생성");
                return pipeline;
            }
        }
        finally { _deviceApi.vkDestroyShaderModule(pixel); }
    }

    /// <summary>게임 루프가 화면 주사율을 기다리지 않는 표시 방식을 고른다.</summary>
    /// <returns>찢어짐이 없는 Mailbox, 없으면 Immediate, 둘 다 없으면 항상 있는 Fifo다.</returns>
    /// <remarks>Fifo는 60Hz 화면에서 13.3ms 프레임을 16~32ms로 늘려 움직임이 고르지 않았다. DX12·OpenGL 경로와 cpppj는 처음부터 기다리지 않는다.
    /// 2026-12-27 DN 2.482에서 추가했다.</remarks>
    private VkPresentModeKHR ChoosePresentMode()
    {
        uint count = 0;
        if (_instanceApi.vkGetPhysicalDeviceSurfacePresentModesKHR(_physicalDevice, _surface, &count, null) != VkResult.Success || count == 0) return VkPresentModeKHR.Fifo;
        var modes = new VkPresentModeKHR[count];
        fixed (VkPresentModeKHR* first = modes)
            if (_instanceApi.vkGetPhysicalDeviceSurfacePresentModesKHR(_physicalDevice, _surface, &count, first) != VkResult.Success) return VkPresentModeKHR.Fifo;
        return modes.Contains(VkPresentModeKHR.Mailbox) ? VkPresentModeKHR.Mailbox
            : modes.Contains(VkPresentModeKHR.Immediate) ? VkPresentModeKHR.Immediate : VkPresentModeKHR.Fifo;
    }

    /// <summary>현재 클라이언트 크기에 맞춰 스왑체인과 백버퍼 뷰·프레임버퍼를 만든다.</summary>
    private void CreateSwapChain(int width, int height)
    {
        if (width <= 0 || height <= 0) return;
        FitChildWindow();
        VkSurfaceCapabilitiesKHR capabilities;
        Check(_instanceApi.vkGetPhysicalDeviceSurfaceCapabilitiesKHR(_physicalDevice, _surface, &capabilities), "Vulkan 표면 능력 조회");
        VkExtent2D extent = capabilities.currentExtent;
        if (extent.width == 0 || extent.height == 0 || extent.width == uint.MaxValue)
        {
            extent.width = (uint)Math.Clamp(width, (int)capabilities.minImageExtent.width, (int)capabilities.maxImageExtent.width);
            extent.height = (uint)Math.Clamp(height, (int)capabilities.minImageExtent.height, (int)capabilities.maxImageExtent.height);
        }
        _swapchainFormat = ChooseSurfaceFormat();
        VkPresentModeKHR presentMode = ChoosePresentMode();
        // Mailbox는 표시 중·대기 중 그림 말고 새로 그릴 한 장이 더 있어야 획득이 기다리지 않는다.
        uint imageCount = Math.Max(capabilities.minImageCount, presentMode == VkPresentModeKHR.Mailbox ? 3u : 2u);
        if (capabilities.maxImageCount != 0) imageCount = Math.Min(imageCount, capabilities.maxImageCount);
        VkCompositeAlphaFlagsKHR composite = (capabilities.supportedCompositeAlpha & VkCompositeAlphaFlagsKHR.Opaque) != 0
            ? VkCompositeAlphaFlagsKHR.Opaque : (capabilities.supportedCompositeAlpha & VkCompositeAlphaFlagsKHR.Inherit) != 0
            ? VkCompositeAlphaFlagsKHR.Inherit : capabilities.supportedCompositeAlpha;
        var info = new VkSwapchainCreateInfoKHR
        {
            sType = VkStructureType.SwapchainCreateInfoKHR,
            surface = _surface,
            minImageCount = imageCount,
            imageFormat = _swapchainFormat,
            imageColorSpace = VkColorSpaceKHR.SrgbNonLinear,
            imageExtent = extent,
            imageArrayLayers = 1,
            imageUsage = VkImageUsageFlags.ColorAttachment,
            imageSharingMode = VkSharingMode.Exclusive,
            preTransform = (capabilities.supportedTransforms & VkSurfaceTransformFlagsKHR.Identity) != 0
                ? VkSurfaceTransformFlagsKHR.Identity : capabilities.currentTransform,
            compositeAlpha = composite,
            presentMode = presentMode,
            clipped = true,
            oldSwapchain = VkSwapchainKHR.Null,
        };
        VkSwapchainKHR swapChain = _swapChain;
        VkResult created = _deviceApi.vkCreateSwapchainKHR(&info, &swapChain);
        // 게임 창을 OpenGL이 쓰고 있다고 거절되면 전용 자식 창에서 한 번 더 만든다. 2027-01-02 DN 2.526
        if (created == VkResult.ErrorNativeWindowInUseKHR && MoveSurfaceToChildWindow()) { CreateSwapChain(width, height); return; }
        Check(created, "Vulkan 스왑체인 생성");
        _swapChain = swapChain;
        _swapExtent = extent;
        uint count = 0;
        Check(_deviceApi.vkGetSwapchainImagesKHR(_swapChain, &count, null), "Vulkan 스왑체인 이미지 수 조회");
        _swapImages = new VkImage[count];
        uint fetched = count;
        fixed (VkImage* pointer = _swapImages)
            Check(_deviceApi.vkGetSwapchainImagesKHR(_swapChain, &fetched, pointer), "Vulkan 스왑체인 이미지 열거");
        _swapViews = new VkImageView[count];
        _swapFramebuffers = new VkFramebuffer[count];
        _swapLayouts = new VkImageLayout[count];
        // 스왑체인 이미지마다 뷰와 프레임버퍼를 만든다.
        for (int index = 0; index < (int)count; index++)
        {
            _swapViews[index] = CreateImageView(_swapImages[index], _swapchainFormat);
            _swapFramebuffers[index] = CreateFramebuffer(_swapRenderPass, _swapViews[index], (int)extent.width, (int)extent.height);
            _swapLayouts[index] = VkImageLayout.Undefined;
        }
        _swapchainOutOfDate = false;
    }

    /// <summary>표면이 제공하는 형식 중 내부 형식과 같은 RGBA8을 우선 고르고 없으면 첫 형식을 쓴다.</summary>
    private VkFormat ChooseSurfaceFormat()
    {
        uint count = 0;
        Check(_instanceApi.vkGetPhysicalDeviceSurfaceFormatsKHR(_physicalDevice, _surface, &count, null), "Vulkan 표면 형식 수 조회");
        if (count == 0) throw new InvalidOperationException("Vulkan 표면 형식이 없다");
        var formats = new VkSurfaceFormatKHR[count];
        fixed (VkSurfaceFormatKHR* pointer = formats)
            Check(_instanceApi.vkGetPhysicalDeviceSurfaceFormatsKHR(_physicalDevice, _surface, &count, pointer), "Vulkan 표면 형식 열거");
        // 원하는 색 형식과 sRGB 색 공간을 지원하는지 찾는다.
        for (int index = 0; index < (int)count; index++)
            if (formats[index].format == ColorFormat && formats[index].colorSpace == VkColorSpaceKHR.SrgbNonLinear) return ColorFormat;
        // 차선으로 B8G8R8A8 형식을 찾는다.
        for (int index = 0; index < (int)count; index++)
            if (formats[index].format == VkFormat.B8G8R8A8Unorm && formats[index].colorSpace == VkColorSpaceKHR.SrgbNonLinear) return VkFormat.B8G8R8A8Unorm;
        return formats[0].format;
    }

    /// <summary>서피스 객체를 만든다.</summary>
    private VkImageView CreateImageView(VkImage image, VkFormat format)
    {
        var info = new VkImageViewCreateInfo
        {
            sType = VkStructureType.ImageViewCreateInfo,
            image = image,
            viewType = VkImageViewType.Image2D,
            format = format,
            components = VkComponentMapping.Identity,
            subresourceRange = new VkImageSubresourceRange(VkImageAspectFlags.Color, 0, 1, 0, 1),
        };
        VkImageView view;
        Check(_deviceApi.vkCreateImageView(&info, &view), "Vulkan 이미지 뷰 생성");
        return view;
    }

    /// <summary>단일 색 첨부 프레임버퍼를 만든다.</summary>
    private VkFramebuffer CreateFramebuffer(VkRenderPass pass, VkImageView view, int width, int height)
    {
        var info = new VkFramebufferCreateInfo
        {
            sType = VkStructureType.FramebufferCreateInfo,
            renderPass = pass,
            attachmentCount = 1,
            pAttachments = &view,
            width = (uint)width,
            height = (uint)height,
            layers = 1,
        };
        VkFramebuffer framebuffer;
        Check(_deviceApi.vkCreateFramebuffer(&info, &framebuffer), "Vulkan 프레임버퍼 생성");
        return framebuffer;
    }

    /// <summary>클라이언트 크기와 다른 스왑체인을 GPU 대기 후 다시 만든다.</summary>
    private void ResizeSwapChain(int width, int height)
    {
        if (width <= 0 || height <= 0) return;
        if (!_swapchainOutOfDate && _swapExtent.width == (uint)width && _swapExtent.height == (uint)height && _swapImages.Length != 0) return;
        WaitIdle();
        DestroySwapChain();
        CreateSwapChain(width, height);
    }

    /// <summary>스왑체인의 프레임버퍼·뷰·스왑체인을 해제한다.</summary>
    private void DestroySwapChain()
    {
        // 프레임버퍼와 뷰를 먼저 풀고 마지막에 스왑체인을 해제한다.
        for (int index = 0; index < _swapFramebuffers.Length; index++)
            if (!_swapFramebuffers[index].IsNull) _deviceApi.vkDestroyFramebuffer(_swapFramebuffers[index]);
        // 스왑체인 이미지 뷰를 모두 파괴한다.
        for (int index = 0; index < _swapViews.Length; index++)
            if (!_swapViews[index].IsNull) _deviceApi.vkDestroyImageView(_swapViews[index]);
        if (!_swapChain.IsNull) _deviceApi.vkDestroySwapchainKHR(_swapChain);
        _swapChain = VkSwapchainKHR.Null;
        _swapImages = [];
        _swapViews = [];
        _swapFramebuffers = [];
        _swapLayouts = [];
    }

    /// <summary>장치가 이전 작업을 모두 끝낼 때까지 기다린다. 장치 손실은 예외로 구분한다.</summary>
    private void WaitIdle()
    {
        if (_device.IsNull) return;
        Check(_deviceApi.vkDeviceWaitIdle(), "Vulkan 장치 대기");
    }

    /// <summary>원본·AA·FSR 텍스처를 필요한 크기와 기능에 맞게 준비한다.</summary>
    private void EnsureTextures(int sourceWidth, int sourceHeight, int destWidth, int destHeight, bool needAA, bool needUpscale)
    {
        bool sourceChanged = _sourceWidth != sourceWidth || _sourceHeight != sourceHeight || _sourceTexture.IsNull;
        bool smoothedChanged = needAA && (_smoothedTexture.IsNull || _sourceWidth != sourceWidth || _sourceHeight != sourceHeight);
        bool destChanged = _scaledTexture.IsNull || _finalTexture.IsNull || _destWidth != destWidth || _destHeight != destHeight;
        bool needUpscaleCreate = needUpscale && destChanged;
        // 텍스처를 다시 만들면 이전 프레임이 끝나기를 기다린다.
        if (sourceChanged || smoothedChanged || needUpscaleCreate) WaitIdle();
        if (sourceChanged)
        {
            DestroyTarget(ref _sourceTexture, ref _sourceView, ref _sourceMemory, ref _sourceFramebufferKeep, null);
            _sourceLayout = VkImageLayout.Undefined;
            _sourceWidth = sourceWidth; _sourceHeight = sourceHeight;
            CreateTexture(sourceWidth, sourceHeight, ColorFormat, VkImageUsageFlags.TransferDst | VkImageUsageFlags.Sampled,
                out _sourceTexture, out _sourceView, out _sourceMemory);
            UpdateDescriptor(_sourceSet, _sourceView);
        }
        if (needAA && smoothedChanged)
        {
            DestroyTarget(ref _smoothedTexture, ref _smoothedView, ref _smoothedMemory, ref _smoothedFramebuffer, _internalRenderPass);
            _smoothedLayout = VkImageLayout.Undefined;
            CreateTexture(sourceWidth, sourceHeight, ColorFormat, VkImageUsageFlags.ColorAttachment | VkImageUsageFlags.Sampled,
                out _smoothedTexture, out _smoothedView, out _smoothedMemory);
            _smoothedFramebuffer = CreateFramebuffer(_internalRenderPass, _smoothedView, sourceWidth, sourceHeight);
            UpdateDescriptor(_smoothedSet, _smoothedView);
        }
        if (needUpscaleCreate)
        {
            DestroyTarget(ref _scaledTexture, ref _scaledView, ref _scaledMemory, ref _scaledFramebuffer, _internalRenderPass);
            DestroyTarget(ref _finalTexture, ref _finalView, ref _finalMemory, ref _finalFramebuffer, _internalRenderPass);
            _destWidth = destWidth; _destHeight = destHeight;
            _scaledLayout = VkImageLayout.Undefined; _finalLayout = VkImageLayout.Undefined;
            CreateTexture(destWidth, destHeight, ColorFormat, VkImageUsageFlags.ColorAttachment | VkImageUsageFlags.Sampled,
                out _scaledTexture, out _scaledView, out _scaledMemory);
            CreateTexture(destWidth, destHeight, ColorFormat, VkImageUsageFlags.ColorAttachment | VkImageUsageFlags.Sampled,
                out _finalTexture, out _finalView, out _finalMemory);
            _scaledFramebuffer = CreateFramebuffer(_internalRenderPass, _scaledView, destWidth, destHeight);
            _finalFramebuffer = CreateFramebuffer(_internalRenderPass, _finalView, destWidth, destHeight);
            UpdateDescriptor(_scaledSet, _scaledView);
            UpdateDescriptor(_finalSet, _finalView);
        }
    }

    // 원본은 프레임버퍼를 쓰지 않으므로 파괴할 때 넘기는 빈 프레임버퍼 참조다.
    private VkFramebuffer _sourceFramebufferKeep;

    /// <summary>텍스처·뷰·프레임버퍼·메모리를 함께 해제한다.</summary>
    private void DestroyTarget(ref VkImage image, ref VkImageView view, ref VkDeviceMemory memory, ref VkFramebuffer framebuffer, VkRenderPass? _)
    {
        if (!framebuffer.IsNull) _deviceApi.vkDestroyFramebuffer(framebuffer);
        if (!view.IsNull) _deviceApi.vkDestroyImageView(view);
        if (!image.IsNull) _deviceApi.vkDestroyImage(image);
        if (!memory.IsNull) _deviceApi.vkFreeMemory(memory);
        framebuffer = VkFramebuffer.Null;
        view = VkImageView.Null;
        image = VkImage.Null;
        memory = VkDeviceMemory.Null;
    }

    /// <summary>지정 형식·용도의 2D 텍스처를 장치 메모리에 만들고 뷰까지 만든다.</summary>
    private void CreateTexture(int width, int height, VkFormat format, VkImageUsageFlags usage,
        out VkImage image, out VkImageView view, out VkDeviceMemory memory)
    {
        var info = new VkImageCreateInfo
        {
            sType = VkStructureType.ImageCreateInfo,
            imageType = VkImageType.Image2D,
            format = format,
            extent = new VkExtent3D((uint)width, (uint)height, 1),
            mipLevels = 1,
            arrayLayers = 1,
            samples = VkSampleCountFlags.Count1,
            tiling = VkImageTiling.Optimal,
            usage = usage,
            sharingMode = VkSharingMode.Exclusive,
            initialLayout = VkImageLayout.Undefined,
        };
        VkImage createdImage = VkImage.Null;
        Check(_deviceApi.vkCreateImage(&info, &createdImage), "Vulkan 텍스처 생성");
        image = createdImage;
        VkMemoryRequirements requirements;
        _deviceApi.vkGetImageMemoryRequirements(image, &requirements);
        var allocation = new VkMemoryAllocateInfo
        {
            sType = VkStructureType.MemoryAllocateInfo,
            allocationSize = requirements.size,
            memoryTypeIndex = FindMemoryType(requirements.memoryTypeBits, VkMemoryPropertyFlags.DeviceLocal),
        };
        VkDeviceMemory createdMemory = VkDeviceMemory.Null;
        Check(_deviceApi.vkAllocateMemory(&allocation, &createdMemory), "Vulkan 텍스처 메모리 할당");
        memory = createdMemory;
        Check(_deviceApi.vkBindImageMemory(image, memory, 0), "Vulkan 텍스처 메모리 바인딩");
        view = CreateImageView(image, format);
    }

    /// <summary>요구 비트와 속성을 만족하는 메모리 타입 번호를 찾는다.</summary>
    private uint FindMemoryType(uint typeBits, VkMemoryPropertyFlags required)
    {
        var properties = new VkPhysicalDeviceMemoryProperties();
        _instanceApi.vkGetPhysicalDeviceMemoryProperties(_physicalDevice, &properties);
        VkMemoryType* types = (VkMemoryType*)&properties.memoryTypes;
        // 요구 속성을 모두 가진 메모리 타입 번호를 찾는다.
        for (uint index = 0; index < properties.memoryTypeCount; index++)
            if ((typeBits & (1u << (int)index)) != 0 && (types[index].propertyFlags & required) == required) return index;
        throw new InvalidOperationException("Vulkan 요구 메모리 타입을 찾지 못했다: " + required);
    }

    /// <summary>디스크립터 셋의 샘플러·이미지 뷰를 지정 뷰로 갱신한다.</summary>
    private void UpdateDescriptor(VkDescriptorSet set, VkImageView view)
    {
        var imageInfo = new VkDescriptorImageInfo
        {
            sampler = _sampler,
            imageView = view,
            imageLayout = SampledLayout,
        };
        var write = new VkWriteDescriptorSet
        {
            sType = VkStructureType.WriteDescriptorSet,
            dstSet = set,
            dstBinding = 0,
            dstArrayElement = 0,
            descriptorCount = 1,
            descriptorType = VkDescriptorType.CombinedImageSampler,
            pImageInfo = &imageInfo,
        };
        _deviceApi.vkUpdateDescriptorSets(1, &write, 0, null);
    }

    /// <summary>업로드 버퍼를 필요한 바이트 수 이상으로 준비하고 매핑한다.</summary>
    private void EnsureUploadBuffer(int bytes)
    {
        if (_uploadCapacity >= (ulong)bytes && !_uploadBuffer.IsNull) return;
        WaitIdle();
        DestroyUploadBuffer();
        ulong size = (ulong)Math.Max(bytes, 4);
        var info = new VkBufferCreateInfo
        {
            sType = VkStructureType.BufferCreateInfo,
            size = size,
            usage = VkBufferUsageFlags.TransferSrc,
            sharingMode = VkSharingMode.Exclusive,
        };
        VkBuffer buffer = _uploadBuffer;
        Check(_deviceApi.vkCreateBuffer(&info, &buffer), "Vulkan 업로드 버퍼 생성");
        _uploadBuffer = buffer;
        VkMemoryRequirements requirements;
        _deviceApi.vkGetBufferMemoryRequirements(_uploadBuffer, &requirements);
        var allocation = new VkMemoryAllocateInfo
        {
            sType = VkStructureType.MemoryAllocateInfo,
            allocationSize = requirements.size,
            memoryTypeIndex = FindMemoryType(requirements.memoryTypeBits, VkMemoryPropertyFlags.HostVisible | VkMemoryPropertyFlags.HostCoherent),
        };
        VkDeviceMemory uploadMemory = _uploadMemory;
        Check(_deviceApi.vkAllocateMemory(&allocation, &uploadMemory), "Vulkan 업로드 메모리 할당");
        _uploadMemory = uploadMemory;
        Check(_deviceApi.vkBindBufferMemory(_uploadBuffer, _uploadMemory, 0), "Vulkan 업로드 메모리 바인딩");
        void* mapped = null;
        Check(_deviceApi.vkMapMemory(_uploadMemory, 0, size, VkMemoryMapFlags.None, &mapped), "Vulkan 업로드 메모리 매핑");
        _uploadMapped = (byte*)mapped;
        _uploadCapacity = size;
    }

    /// <summary>업로드 버퍼와 매핑을 해제한다.</summary>
    private void DestroyUploadBuffer()
    {
        if (!_uploadMemory.IsNull && _uploadMapped != null) { _deviceApi.vkUnmapMemory(_uploadMemory); _uploadMapped = null; }
        if (!_uploadBuffer.IsNull) _deviceApi.vkDestroyBuffer(_uploadBuffer);
        if (!_uploadMemory.IsNull) _deviceApi.vkFreeMemory(_uploadMemory);
        _uploadBuffer = VkBuffer.Null;
        _uploadMemory = VkDeviceMemory.Null;
        _uploadCapacity = 0;
    }

    /// <summary>CPU RGBA 픽셀을 Vulkan 텍스처에 올리고 AA·FSR·레터박스 출력을 수행한다.</summary>
    /// <param name="pixels">행 우선 RGBA8 픽셀 배열이다. 길이는 sourceWidth*sourceHeight*4여야 한다.</param>
    /// <param name="sourceWidth">논리 원본 폭이다.</param>
    /// <param name="sourceHeight">논리 원본 높이다.</param>
    /// <param name="output">클라이언트 좌표의 최종 표시 사각형이다.</param>
    /// <param name="clientWidth">현재 창 클라이언트 폭이다.</param>
    /// <param name="clientHeight">현재 창 클라이언트 높이다.</param>
    /// <param name="antiAlias">13탭 AA를 먼저 수행할지 여부다.</param>
    /// <param name="upscale">업스케일을 수행할지 여부다.</param>
    /// <param name="temporal">같은 화면에서 만든 시간 누적 입력이다. 없거나 쓸 수 없으면 FSR 1.0으로 확대한다.</param>
    /// <param name="milliseconds">이전 화면부터 흐른 시간이다. 시간 누적 확대만 쓴다.</param>
    /// <param name="method">시간 누적 입력이 있을 때 쓸 방법이다. FSR 3.1이나 DLSS다.</param>
    public void Present(byte[] pixels, int sourceWidth, int sourceHeight, ScreenRect output, int clientWidth, int clientHeight, bool antiAlias, bool upscale,
        TemporalUpscaleInputs? temporal = null, float milliseconds = 0, Upscaler method = Upscaler.Fsr31)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (clientWidth <= 0 || clientHeight <= 0) return;
        ArgumentNullException.ThrowIfNull(pixels);
        if (pixels.Length != sourceWidth * sourceHeight * 4) throw new ArgumentException("Vulkan 입력 픽셀 길이가 원본 크기와 다르다", nameof(pixels));
        int destWidth = output.Right - output.Left, destHeight = output.Bottom - output.Top;
        if (destWidth <= 0 || destHeight <= 0) throw new ArgumentOutOfRangeException(nameof(output), "Vulkan 출력 사각형의 크기가 양수가 아니다");
        ResizeSwapChain(clientWidth, clientHeight);
        EnsureTextures(sourceWidth, sourceHeight, destWidth, destHeight, antiAlias, upscale);
        bool accumulate = upscale && PrepareTemporal(temporal, method, sourceWidth, sourceHeight, destWidth, destHeight);
        EnsureUploadBuffer(accumulate ? pixels.Length + sourceWidth * sourceHeight * 9 : pixels.Length);
        // 이전 프레임이 끝난 뒤 업로드 버퍼와 명령 버퍼·세마포어를 다시 쓴다.
        WaitIdle();
        uint imageIndex = 0;
        VkResult acquired = _deviceApi.vkAcquireNextImageKHR(_swapChain, ulong.MaxValue, _imageAvailable, VkFence.Null, &imageIndex);
        if (acquired == VkResult.ErrorOutOfDateKHR)
        {
            _swapchainOutOfDate = true;
            WaitIdle();
            DestroySwapChain();
            CreateSwapChain(clientWidth, clientHeight);
            Check(_deviceApi.vkAcquireNextImageKHR(_swapChain, ulong.MaxValue, _imageAvailable, VkFence.Null, &imageIndex), "Vulkan 스왑체인 이미지 획득");
        }
        else Check(acquired, "Vulkan 스왑체인 이미지 획득");
        Check(_deviceApi.vkResetCommandBuffer(_commandBuffer, VkCommandBufferResetFlags.None), "Vulkan 명령 버퍼 초기화");
        var beginInfo = new VkCommandBufferBeginInfo
        {
            sType = VkStructureType.CommandBufferBeginInfo,
            flags = VkCommandBufferUsageFlags.OneTimeSubmit,
        };
        Check(_deviceApi.vkBeginCommandBuffer(_commandBuffer, &beginInfo), "Vulkan 명령 버퍼 시작");
        try
        {
            // 업로드 버퍼에 RGBA 행을 연속으로 복사한다.
            fixed (byte* source = pixels)
                Buffer.MemoryCopy(source, _uploadMapped, (long)_uploadCapacity, pixels.Length);
            Transition(_commandBuffer, _sourceTexture, ref _sourceLayout, VkImageLayout.TransferDstOptimal,
                VkPipelineStageFlags.TopOfPipe, VkAccessFlags.None, VkPipelineStageFlags.Transfer, VkAccessFlags.TransferWrite);
            var region = new VkBufferImageCopy
            {
                bufferOffset = 0,
                bufferRowLength = 0,
                bufferImageHeight = 0,
                imageSubresource = new VkImageSubresourceLayers(VkImageAspectFlags.Color, 0, 0, 1),
                imageOffset = new VkOffset3D(0, 0, 0),
                imageExtent = new VkExtent3D((uint)sourceWidth, (uint)sourceHeight, 1),
            };
            _deviceApi.vkCmdCopyBufferToImage(_commandBuffer, _uploadBuffer, _sourceTexture, VkImageLayout.TransferDstOptimal, 1, &region);
            Transition(_commandBuffer, _sourceTexture, ref _sourceLayout, SampledLayout,
                VkPipelineStageFlags.Transfer, VkAccessFlags.TransferWrite, VkPipelineStageFlags.FragmentShader, VkAccessFlags.ShaderRead);
            VkDescriptorSet currentSet = _sourceSet;
            int currentWidth = sourceWidth, currentHeight = sourceHeight;
            if (antiAlias)
            {
                // AA는 원본과 같은 크기의 smoothed 텍스처로 다운샘플한다.
                TransitionToColorAttachment(_smoothedTexture, ref _smoothedLayout);
                BeginRenderPass(_internalRenderPass, _smoothedFramebuffer, sourceWidth, sourceHeight);
                DrawPass(_aaPipeline, currentSet, sourceWidth, sourceHeight, currentWidth, currentHeight,
                    destWidth, destHeight, output.Left, output.Top);
                _deviceApi.vkCmdEndRenderPass(_commandBuffer);
                TransitionToSampled(_smoothedTexture, ref _smoothedLayout);
                currentSet = _smoothedSet;
            }
            accumulate = accumulate && RecordTemporal(temporal!, currentSet, pixels.Length, milliseconds);
            _temporalContinuous = accumulate;
            if (accumulate) { currentSet = _temporalSet; currentWidth = destWidth; currentHeight = destHeight; }
            else if (upscale)
            {
                // EASU는 선택된 원본을 출력 사각형 크기로 확대한다.
                TransitionToColorAttachment(_scaledTexture, ref _scaledLayout);
                BeginRenderPass(_internalRenderPass, _scaledFramebuffer, destWidth, destHeight);
                DrawPass(_easuPipeline, currentSet, destWidth, destHeight, currentWidth, currentHeight,
                    destWidth, destHeight, output.Left, output.Top);
                _deviceApi.vkCmdEndRenderPass(_commandBuffer);
                TransitionToSampled(_scaledTexture, ref _scaledLayout);
                // RCAS는 EASU 결과를 같은 크기 final 텍스처에 선명화한다.
                TransitionToColorAttachment(_finalTexture, ref _finalLayout);
                BeginRenderPass(_internalRenderPass, _finalFramebuffer, destWidth, destHeight);
                DrawPass(_rcasPipeline, _scaledSet, destWidth, destHeight, destWidth, destHeight,
                    destWidth, destHeight, 0, 0);
                _deviceApi.vkCmdEndRenderPass(_commandBuffer);
                TransitionToSampled(_finalTexture, ref _finalLayout);
                currentSet = _finalSet; currentWidth = destWidth; currentHeight = destHeight;
            }
            // 최종 출력은 백버퍼 전체에 그리되 셰이더에서 output 사각형 밖을 검게 채운다.
            VkImage backBuffer = _swapImages[imageIndex];
            // 획득 세마포어 대기 단계(색 첨부 출력)와 이어지도록 같은 단계에서 전이를 시작한다.
            Transition(_commandBuffer, backBuffer, ref _swapLayouts[imageIndex], VkImageLayout.ColorAttachmentOptimal,
                VkPipelineStageFlags.ColorAttachmentOutput, VkAccessFlags.None,
                VkPipelineStageFlags.ColorAttachmentOutput, VkAccessFlags.ColorAttachmentWrite);
            BeginRenderPass(_swapRenderPass, _swapFramebuffers[imageIndex], (int)_swapExtent.width, (int)_swapExtent.height);
            DrawPass(_outputPipeline, currentSet, (int)_swapExtent.width, (int)_swapExtent.height, currentWidth, currentHeight,
                destWidth, destHeight, output.Left, output.Top);
            _deviceApi.vkCmdEndRenderPass(_commandBuffer);
            // 표시 엔진이 읽는 레이아웃으로 옮긴다. 다음 획득 때는 여기서부터 색 첨부로 되돌린다.
            Transition(_commandBuffer, backBuffer, ref _swapLayouts[imageIndex], VkImageLayout.PresentSrcKHR,
                VkPipelineStageFlags.ColorAttachmentOutput, VkAccessFlags.ColorAttachmentWrite,
                VkPipelineStageFlags.BottomOfPipe, VkAccessFlags.None);
            Check(_deviceApi.vkEndCommandBuffer(_commandBuffer), "Vulkan 명령 버퍼 종료");
        }
        catch
        {
            // 기록 도중 예외가 나면 부분 명령 버퍼를 폐기하고 호출자에게 전달한다.
            _deviceApi.vkEndCommandBuffer(_commandBuffer);
            throw;
        }
        var waitStage = VkPipelineStageFlags.ColorAttachmentOutput;
        var imageAvailable = _imageAvailable;
        var renderFinished = _renderFinished;
        var commandBuffer = _commandBuffer;
        var submit = new VkSubmitInfo
        {
            sType = VkStructureType.SubmitInfo,
            waitSemaphoreCount = 1, pWaitSemaphores = &imageAvailable, pWaitDstStageMask = &waitStage,
            commandBufferCount = 1, pCommandBuffers = &commandBuffer,
            signalSemaphoreCount = 1, pSignalSemaphores = &renderFinished,
        };
        Check(_deviceApi.vkQueueSubmit(_queue, 1, &submit, VkFence.Null), "Vulkan 명령 제출");
        VkSwapchainKHR swapChain = _swapChain;
        var present = new VkPresentInfoKHR
        {
            sType = VkStructureType.PresentInfoKHR,
            waitSemaphoreCount = 1, pWaitSemaphores = &renderFinished,
            swapchainCount = 1, pSwapchains = &swapChain, pImageIndices = &imageIndex,
        };
        VkResult presentResult = _deviceApi.vkQueuePresentKHR(_queue, &present);
        if (presentResult == VkResult.ErrorOutOfDateKHR || presentResult == VkResult.SuboptimalKHR) _swapchainOutOfDate = true;
        else Check(presentResult, "Vulkan 화면 표시");
        Check(_deviceApi.vkQueueWaitIdle(_queue), "Vulkan 표시 완료 대기");
    }

    /// <summary>단일 색 첨부 렌더패스를 시작한다.</summary>
    private void BeginRenderPass(VkRenderPass pass, VkFramebuffer framebuffer, int width, int height)
    {
        var clear = new VkClearValue(0, 0, 0, 1);
        var info = new VkRenderPassBeginInfo
        {
            sType = VkStructureType.RenderPassBeginInfo,
            renderPass = pass,
            framebuffer = framebuffer,
            renderArea = new VkRect2D(0, 0, (uint)width, (uint)height),
            clearValueCount = 1,
            pClearValues = &clear,
        };
        _deviceApi.vkCmdBeginRenderPass(_commandBuffer, &info, VkSubpassContents.Inline);
    }

    /// <summary>리소스 레이아웃을 원하는 이미지 레이아웃으로 전이한다.</summary>
    private void Transition(VkCommandBuffer commandBuffer, VkImage image, ref VkImageLayout layout, VkImageLayout next,
        VkPipelineStageFlags srcStage, VkAccessFlags srcAccess, VkPipelineStageFlags dstStage, VkAccessFlags dstAccess)
    {
        if (layout == next) return;
        var barrier = new VkImageMemoryBarrier
        {
            sType = VkStructureType.ImageMemoryBarrier,
            srcAccessMask = srcAccess,
            dstAccessMask = dstAccess,
            oldLayout = layout,
            newLayout = next,
            srcQueueFamilyIndex = QueueFamilyIgnored,
            dstQueueFamilyIndex = QueueFamilyIgnored,
            image = image,
            subresourceRange = new VkImageSubresourceRange(VkImageAspectFlags.Color, 0, 1, 0, 1),
        };
        _deviceApi.vkCmdPipelineBarrier(commandBuffer, srcStage, dstStage, VkDependencyFlags.None,
            0, null, 0, null, 1, &barrier);
        layout = next;
    }

    /// <summary>대상 텍스처를 색 첨부 레이아웃으로 전이한다.</summary>
    private void TransitionToColorAttachment(VkImage image, ref VkImageLayout layout)
    {
        VkPipelineStageFlags srcStage = layout == VkImageLayout.Undefined || layout == VkImageLayout.PresentSrcKHR
            ? VkPipelineStageFlags.ColorAttachmentOutput : VkPipelineStageFlags.FragmentShader | VkPipelineStageFlags.ColorAttachmentOutput;
        VkAccessFlags srcAccess = layout == VkImageLayout.Undefined || layout == VkImageLayout.PresentSrcKHR
            ? VkAccessFlags.None : VkAccessFlags.ShaderRead | VkAccessFlags.ColorAttachmentWrite;
        Transition(_commandBuffer, image, ref layout, VkImageLayout.ColorAttachmentOptimal,
            srcStage, srcAccess, VkPipelineStageFlags.ColorAttachmentOutput,
            VkAccessFlags.ColorAttachmentWrite | VkAccessFlags.ColorAttachmentRead);
    }

    /// <summary>렌더패스가 기록한 중간 텍스처를 다음 프래그먼트 셰이더가 읽는 레이아웃으로 옮긴다.</summary>
    private void TransitionToSampled(VkImage image, ref VkImageLayout layout) =>
        Transition(_commandBuffer, image, ref layout, SampledLayout,
            VkPipelineStageFlags.ColorAttachmentOutput, VkAccessFlags.ColorAttachmentWrite,
            VkPipelineStageFlags.FragmentShader, VkAccessFlags.ShaderRead);

    /// <summary>한 패스의 파이프라인·디스크립터·푸시 상수·뷰포트를 설정하고 풀스크린 삼각형을 그린다.</summary>
    private void DrawPass(VkPipeline pipeline, VkDescriptorSet sourceSet, int viewportWidth, int viewportHeight,
        int sourceWidth, int sourceHeight, int destWidth, int destHeight, int outputLeft, int outputTop)
    {
        var viewport = new VkViewport(0, 0, viewportWidth, viewportHeight, 0, 1);
        var scissor = new VkRect2D(0, 0, (uint)viewportWidth, (uint)viewportHeight);
        _deviceApi.vkCmdSetViewport(_commandBuffer, 0, 1, &viewport);
        _deviceApi.vkCmdSetScissor(_commandBuffer, 0, 1, &scissor);
        _deviceApi.vkCmdBindPipeline(_commandBuffer, VkPipelineBindPoint.Graphics, pipeline);
        _deviceApi.vkCmdBindDescriptorSets(_commandBuffer, VkPipelineBindPoint.Graphics, _pipelineLayout, 0, 1, &sourceSet, 0, null);
        // 푸시 상수 8개는 DX12 루트 상수와 같은 순서다.
        uint* constants = stackalloc uint[8];
        constants[0] = (uint)sourceWidth; constants[1] = (uint)sourceHeight;
        constants[2] = (uint)destWidth; constants[3] = (uint)destHeight;
        constants[4] = unchecked((uint)outputLeft); constants[5] = unchecked((uint)outputTop);
        constants[6] = (uint)(destWidth); constants[7] = (uint)(destHeight);
        _deviceApi.vkCmdPushConstants(_commandBuffer, _pipelineLayout, VkShaderStageFlags.Fragment, 0, 32, constants);
        _deviceApi.vkCmdDraw(_commandBuffer, 3, 1, 0, 0);
    }

    /// <summary>Vulkan 결과가 장치 손실이면 복구용 예외, 그 밖의 실패면 일반 예외를 던진다.</summary>
    private static void Check(VkResult result, string operation)
    {
        if (result == VkResult.Success || result == VkResult.SuboptimalKHR) return;
        string message = operation + " 실패: " + result;
        if (Array.IndexOf(DeviceLostResults, result) >= 0 || result == VkResult.Timeout) throw new VulkanDeviceLostException(message);
        throw new InvalidOperationException(message);
    }

    /// <summary>Vulkan 장치 손실·초기화 손실처럼 presenter를 다시 만들어야 하는 실패다.</summary>
    public sealed class VulkanDeviceLostException : Exception
    {
        /// <summary>원인 결과를 담는다.</summary>
        public VulkanDeviceLostException(string message) : base(message) { }
    }

    /// <summary>장치·표면·명령·셰이더·텍스처·스왑체인을 순서대로 해제한다.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { WaitIdle(); } catch (Exception) { /* 종료 중 장치 손실은 남은 자원 정리를 계속한다. */ }
        DestroyUploadBuffer();
        if (!_device.IsNull)
        {
            DestroyTemporal();
            DestroyTarget(ref _finalTexture, ref _finalView, ref _finalMemory, ref _finalFramebuffer, null);
            DestroyTarget(ref _scaledTexture, ref _scaledView, ref _scaledMemory, ref _scaledFramebuffer, null);
            DestroyTarget(ref _smoothedTexture, ref _smoothedView, ref _smoothedMemory, ref _smoothedFramebuffer, null);
            DestroyTarget(ref _sourceTexture, ref _sourceView, ref _sourceMemory, ref _sourceFramebufferKeep, null);
            DestroySwapChain();
            if (!_outputPipeline.IsNull) _deviceApi.vkDestroyPipeline(_outputPipeline);
            if (!_aaPipeline.IsNull) _deviceApi.vkDestroyPipeline(_aaPipeline);
            if (!_easuPipeline.IsNull) _deviceApi.vkDestroyPipeline(_easuPipeline);
            if (!_rcasPipeline.IsNull) _deviceApi.vkDestroyPipeline(_rcasPipeline);
            if (!_jitterPipeline.IsNull) _deviceApi.vkDestroyPipeline(_jitterPipeline);
            if (!_pipelineLayout.IsNull) _deviceApi.vkDestroyPipelineLayout(_pipelineLayout);
            if (!_descriptorPool.IsNull) _deviceApi.vkDestroyDescriptorPool(_descriptorPool);
            if (!_descriptorSetLayout.IsNull) _deviceApi.vkDestroyDescriptorSetLayout(_descriptorSetLayout);
            if (!_sampler.IsNull) _deviceApi.vkDestroySampler(_sampler);
            if (!_swapRenderPass.IsNull) _deviceApi.vkDestroyRenderPass(_swapRenderPass);
            if (!_internalRenderPass.IsNull) _deviceApi.vkDestroyRenderPass(_internalRenderPass);
            if (!_imageAvailable.IsNull) _deviceApi.vkDestroySemaphore(_imageAvailable);
            if (!_renderFinished.IsNull) _deviceApi.vkDestroySemaphore(_renderFinished);
            if (!_commandPool.IsNull) _deviceApi.vkDestroyCommandPool(_commandPool);
            _deviceApi.vkDestroyDevice();
        }
        if (!_surface.IsNull) _instanceApi.vkDestroySurfaceKHR(_surface);
        DestroyChildWindow();
        if (!_instance.IsNull) _instanceApi.vkDestroyInstance();
        _device = VkDevice.Null;
        _surface = VkSurfaceKHR.Null;
        _instance = VkInstance.Null;
    }

    /// <summary>Windows 모듈 핸들을 읽는 커널 API다.</summary>
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandleW(nint moduleName);

    /// <summary>풀스크린 삼각형을 만드는 공통 정점 셰이더다. Vulkan NDC와 위쪽 원점에 맞춘다.</summary>
    private const string OutputVertexSource = """
        #version 450
        void main()
        {
            uint id = uint(gl_VertexIndex);
            vec2 p = vec2(float((id << 1) & 2u), float(id & 2u));
            gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0);
        }
        """;

    /// <summary>모든 패스가 공유하는 샘플러·푸시 상수 선언이다.</summary>
    private const string CommonDeclarations = """
        layout(set = 0, binding = 0) uniform sampler2D image;
        layout(push_constant) uniform Params
        {
            uint sourceWidth; uint sourceHeight; uint outputWidth; uint outputHeight;
            uint destLeft; uint destTop; uint destWidth; uint destHeight;
        } pc;
        layout(location = 0) out vec4 result;
        """;

    /// <summary>최종 화면 사각형 밖을 검게 채우고 원본을 정수·비율 대응으로 복사하는 픽셀 셰이더다.</summary>
    private const string OutputFragmentSource = """
        #version 450
        layout(set = 0, binding = 0) uniform sampler2D image;
        layout(push_constant) uniform Params
        {
            uint sourceWidth; uint sourceHeight; uint outputWidth; uint outputHeight;
            uint destLeft; uint destTop; uint destWidth; uint destHeight;
        } pc;
        layout(location = 0) out vec4 result;
        void main()
        {
            vec2 local = gl_FragCoord.xy - vec2(float(pc.destLeft), float(pc.destTop));
            if (local.x < 0.0 || local.y < 0.0 || local.x >= float(pc.destWidth) || local.y >= float(pc.destHeight))
            {
                result = vec4(0.0, 0.0, 0.0, 1.0);
                return;
            }
            ivec2 at = ivec2(floor(local * vec2(float(pc.sourceWidth), float(pc.sourceHeight)) / vec2(float(pc.destWidth), float(pc.destHeight))));
            at = clamp(at, ivec2(0, 0), ivec2(int(pc.sourceWidth) - 1, int(pc.sourceHeight) - 1));
            result = vec4(texelFetch(image, at, 0).rgb, 1.0);
        }
        """;

    /// <summary>휘도 대비가 큰 가장자리의 수직 방향으로 이웃과 섞는 13탭 안티앨리어싱 셰이더다.</summary>
    private const string AntiAliasSource = """
        #version 450
        layout(set = 0, binding = 0) uniform sampler2D image;
        layout(push_constant) uniform Params
        {
            uint sourceWidth; uint sourceHeight; uint outputWidth; uint outputHeight;
            uint destLeft; uint destTop; uint destWidth; uint destHeight;
        } pc;
        layout(location = 0) out vec4 result;
        float Luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
        vec3 Tap(vec2 uv, vec2 offset) { return textureLod(image, uv + offset / vec2(float(pc.sourceWidth), float(pc.sourceHeight)), 0.0).rgb; }
        void main()
        {
            vec2 uv = gl_FragCoord.xy / vec2(float(pc.sourceWidth), float(pc.sourceHeight));
            vec3 m = Tap(uv, vec2(0, 0));
            vec3 n = Tap(uv, vec2(0, -1)), s = Tap(uv, vec2(0, 1)), e = Tap(uv, vec2(1, 0)), w = Tap(uv, vec2(-1, 0));
            float lM = Luma(m), lN = Luma(n), lS = Luma(s), lE = Luma(e), lW = Luma(w);
            float lMax = max(lM, max(max(lN, lS), max(lW, lE))), lMin = min(lM, min(min(lN, lS), min(lW, lE)));
            float range = lMax - lMin;
            if (range < max(0.0312, lMax * 0.125)) { result = vec4(m, 1.0); return; }
            float lNW = Luma(Tap(uv, vec2(-1, -1))), lNE = Luma(Tap(uv, vec2(1, -1))), lSW = Luma(Tap(uv, vec2(-1, 1))), lSE = Luma(Tap(uv, vec2(1, 1)));
            float lAvg = (2.0 * (lN + lS + lW + lE) + lNW + lNE + lSW + lSE) / 12.0;
            float blend = clamp(abs(lAvg - lM) / range, 0.0, 1.0);
            blend = smoothstep(0.0, 1.0, blend);
            blend = blend * blend * 0.75;
            float edgeH = abs((lNW + lSW) - 2.0 * lW) + 2.0 * abs((lN + lS) - 2.0 * lM) + abs((lNE + lSE) - 2.0 * lE);
            float edgeV = abs((lNW + lNE) - 2.0 * lN) + 2.0 * abs((lW + lE) - 2.0 * lM) + abs((lSW + lSE) - 2.0 * lS);
            bool horizontal = edgeH >= edgeV;
            float g1 = abs((horizontal ? lN : lW) - lM), g2 = abs((horizontal ? lS : lE) - lM);
            vec2 direction = horizontal ? vec2(0, 1) : vec2(1, 0);
            if (g1 < g2) direction = -direction;
            vec3 neighbor = Tap(uv, direction * 0.5);
            vec3 average = (m + n + s + e + w) * 0.2;
            result = vec4(mix(m, mix(neighbor, average, 0.35), clamp(blend * 1.5 + 0.15, 0.0, 1.0)), 1.0);
        }
        """;

    /// <summary>임베드된 AMD FSR 1.0 헤더를 읽는다. 빌드 리소스 이름이 없으면 명시 오류로 거부한다.</summary>
    private static string ReadFsrHeader(string name)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Fsr1." + name)
            ?? throw new InvalidOperationException("FSR GLSL 내장 자원을 찾을 수 없다: " + name);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>FSR 1.0 EASU 확대 픽셀 셰이더 GLSL을 만든다.</summary>
    private static string BuildEasuSource()
    {
        return "#version 450\n#define A_GPU 1\n#define A_GLSL 1\n" + ReadFsrHeader("ffx_a.h") + "\n" + CommonDeclarations + "\n" + """
            #define FSR_EASU_F 1
            AF4 FsrEasuRF(AF2 p) { return textureGather(image, p, 0); }
            AF4 FsrEasuGF(AF2 p) { return textureGather(image, p, 1); }
            AF4 FsrEasuBF(AF2 p) { return textureGather(image, p, 2); }
            """ + "\n" + ReadFsrHeader("ffx_fsr1.h") + """
            void main()
            {
                uvec4 c0, c1, c2, c3;
                FsrEasuCon(c0, c1, c2, c3,
                    float(pc.sourceWidth), float(pc.sourceHeight), float(pc.sourceWidth), float(pc.sourceHeight),
                    float(pc.outputWidth), float(pc.outputHeight));
                vec3 color;
                FsrEasuF(color, uvec2(gl_FragCoord.xy), c0, c1, c2, c3);
                result = vec4(color, 1.0);
            }
            """;
    }

    /// <summary>FSR 1.0 RCAS 선명화 픽셀 셰이더 GLSL을 만든다.</summary>
    private static string BuildRcasSource()
    {
        return "#version 450\n#define A_GPU 1\n#define A_GLSL 1\n" + ReadFsrHeader("ffx_a.h") + "\n" + CommonDeclarations + "\n" + """
            #define FSR_RCAS_F 1
            AF4 FsrRcasLoadF(ASU2 p)
            {
                return texelFetch(image, clamp(ivec2(p), ivec2(0, 0), ivec2(int(pc.outputWidth), int(pc.outputHeight)) - 1), 0);
            }
            void FsrRcasInputF(inout AF1 r, inout AF1 g, inout AF1 b) { }
            """ + "\n" + ReadFsrHeader("ffx_fsr1.h") + """
            void main()
            {
                uvec4 con;
                FsrRcasCon(con, 0.2);
                float r, g, b;
                FsrRcasF(r, g, b, ASU2(uvec2(gl_FragCoord.xy)), con);
                result = vec4(r, g, b, 1.0);
            }
            """;
    }
}
