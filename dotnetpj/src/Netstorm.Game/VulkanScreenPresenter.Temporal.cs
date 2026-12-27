using System.Runtime.InteropServices;
using Vortice.Vulkan;

// Vulkan 출력 장치에서 FSR 3.1 시간 누적 업스케일을 기록하는 부분이다.
namespace Netstorm.Client.Host;

// EASU·RCAS 두 패스를 FSR 3.1 한 번으로 바꾼다. 쓸 수 없으면 기존 경로가 그대로 그린다. 2026-12-28 DN-FSR31-3(2.491)
public sealed unsafe partial class VulkanScreenPresenter
{
    /// <summary>FSR 3.1이 쓰는 Vulkan 확장이다. 장치에 있는 것만 켠다.</summary>
    private static readonly string[] TemporalExtensions =
        ["VK_KHR_get_memory_requirements2", "VK_KHR_dedicated_allocation", "VK_KHR_shader_float16_int8", "VK_EXT_subgroup_size_control"];

    /// <summary>현재 크기에 맞춘 업스케일러다.</summary>
    private FidelityFxUpscaler? _temporal;
    /// <summary>FSR 3.1을 쓸 수 없는 이유다. 비어 있으면 아직 실패하지 않았다.</summary>
    private string _temporalFailure = "";
    /// <summary>직전 화면도 FSR 3.1로 그렸는지다. 아니면 누적을 버린다.</summary>
    private bool _temporalContinuous;
    /// <summary>지터만큼 옮긴 색을 만드는 파이프라인과 그 대상의 프레임버퍼다.</summary>
    private VkPipeline _jitterPipeline;
    private VkFramebuffer _jitterFramebuffer;
    /// <summary>색을 지터만큼 옮기는 픽셀 셰이더다. destLeft·destTop 자리에 지터의 실수 비트를 받는다.</summary>
    private const string JitterSource = "#version 450\n" + CommonDeclarations + """

        vec3 Load(ivec2 at) { return texelFetch(image, clamp(at, ivec2(0), ivec2(pc.sourceWidth, pc.sourceHeight) - 1), 0).rgb; }
        """ + FidelityFxUpscaler.ResampleSource + """

        void main() { result = vec4(Resample(gl_FragCoord.xy - vec2(uintBitsToFloat(pc.destLeft), uintBitsToFloat(pc.destTop))), 1.0); }
        """;
    /// <summary>깊이·움직임·반응 마스크·결과·지터 색 텍스처와 그 부속이다.</summary>
    private readonly VkImage[] _temporalImages = new VkImage[5];
    private readonly VkImageView[] _temporalViews = new VkImageView[5];
    private readonly VkDeviceMemory[] _temporalMemories = new VkDeviceMemory[5];
    private readonly VkImageLayout[] _temporalLayouts = new VkImageLayout[5];
    /// <summary>결과 텍스처를 최종 출력 패스가 읽는 디스크립터 셋이다.</summary>
    private VkDescriptorSet _temporalSet;

    /// <summary>FSR 3.1을 쓸 수 없는 이유다. 비어 있으면 쓰는 중이거나 아직 시도하지 않았다.</summary>
    public string TemporalFailure => _temporalFailure;
    /// <summary>마지막 화면을 FSR 3.1로 그렸는지다.</summary>
    public bool TemporalActive => _temporalContinuous;

    /// <summary>FSR 3.1 DLL이 있을 때 필요한 기능을 켠 논리 장치를 만든다. 조건이 맞지 않으면 이유를 남기고 기본 장치를 만들게 한다.</summary>
    /// <param name="queue">만들 큐의 설명이다.</param>
    /// <returns>장치를 만들었으면 참이다.</returns>
    private bool TryCreateTemporalDevice(VkDeviceQueueCreateInfo* queue)
    {
        if (!FidelityFxUpscaler.Installed(FidelityFxUpscaler.VulkanLibrary)) { _temporalFailure = FidelityFxUpscaler.VulkanLibrary + " 없음"; FidelityFxUpscaler.Report("FSR 3.1 대신 FSR 1.0 사용(Vulkan): " + _temporalFailure); return false; }
        VkPhysicalDeviceProperties properties;
        _instanceApi.vkGetPhysicalDeviceProperties(_physicalDevice, &properties);
        if (properties.apiVersion < VkVersion.Version_1_3) { _temporalFailure = "Vulkan 1.3 장치가 아니다"; return false; }
        var supported13 = new VkPhysicalDeviceVulkan13Features { sType = VkStructureType.PhysicalDeviceVulkan13Features };
        var supported12 = new VkPhysicalDeviceVulkan12Features { sType = VkStructureType.PhysicalDeviceVulkan12Features, pNext = &supported13 };
        var supported11 = new VkPhysicalDeviceVulkan11Features { sType = VkStructureType.PhysicalDeviceVulkan11Features, pNext = &supported12 };
        var supported = new VkPhysicalDeviceFeatures2 { sType = VkStructureType.PhysicalDeviceFeatures2, pNext = &supported11 };
        _instanceApi.vkGetPhysicalDeviceFeatures2(_physicalDevice, &supported);
        // 지원하는 기능 가운데 SDK의 계산 셰이더가 쓰는 것만 켠다.
        var enabled13 = new VkPhysicalDeviceVulkan13Features
        {
            sType = VkStructureType.PhysicalDeviceVulkan13Features, subgroupSizeControl = supported13.subgroupSizeControl, computeFullSubgroups = supported13.computeFullSubgroups,
        };
        var enabled12 = new VkPhysicalDeviceVulkan12Features
        {
            sType = VkStructureType.PhysicalDeviceVulkan12Features, pNext = &enabled13, shaderFloat16 = supported12.shaderFloat16, shaderSubgroupExtendedTypes = supported12.shaderSubgroupExtendedTypes,
        };
        var enabled11 = new VkPhysicalDeviceVulkan11Features { sType = VkStructureType.PhysicalDeviceVulkan11Features, pNext = &enabled12, storageBuffer16BitAccess = supported11.storageBuffer16BitAccess };
        var enabled = new VkPhysicalDeviceFeatures2 { sType = VkStructureType.PhysicalDeviceFeatures2, pNext = &enabled11 };
        enabled.features.shaderInt16 = supported.features.shaderInt16;
        enabled.features.shaderStorageImageReadWithoutFormat = supported.features.shaderStorageImageReadWithoutFormat;
        enabled.features.shaderStorageImageWriteWithoutFormat = supported.features.shaderStorageImageWriteWithoutFormat;
        HashSet<string> available = DeviceExtensions();
        string[] names = [.. TemporalExtensions.Where(available.Contains).Prepend("VK_KHR_swapchain")];
        nint[] pointers = [.. names.Select(Marshal.StringToHGlobalAnsi)];
        try
        {
            fixed (nint* first = pointers)
            {
                var info = new VkDeviceCreateInfo
                {
                    sType = VkStructureType.DeviceCreateInfo, pNext = &enabled, queueCreateInfoCount = 1, pQueueCreateInfos = queue,
                    enabledExtensionCount = (uint)pointers.Length, ppEnabledExtensionNames = (byte**)first,
                };
                VkDevice device;
                VkResult result = _instanceApi.vkCreateDevice(_physicalDevice, &info, &device);
                if (result != VkResult.Success) { _temporalFailure = "FSR 3.1용 장치 생성 실패: " + result; return false; }
                _device = device; return true;
            }
        }
        finally { Array.ForEach(pointers, Marshal.FreeHGlobal); }
    }

    /// <summary>물리 장치가 제공하는 확장 이름을 모은다.</summary>
    private HashSet<string> DeviceExtensions()
    {
        uint count = 0;
        if (_instanceApi.vkEnumerateDeviceExtensionProperties(_physicalDevice, null, &count, null) != VkResult.Success) return [];
        var properties = new VkExtensionProperties[count]; var names = new HashSet<string>(StringComparer.Ordinal);
        fixed (VkExtensionProperties* first = properties)
        {
            if (_instanceApi.vkEnumerateDeviceExtensionProperties(_physicalDevice, null, &count, first) != VkResult.Success) return [];
            // 고정 길이 이름을 문자열로 바꾼다.
            for (uint index = 0; index < count; index++) names.Add(Marshal.PtrToStringUTF8((nint)first[index].extensionName) ?? "");
        }
        return names;
    }

    /// <summary>이번 화면을 FSR 3.1로 그릴 수 있게 업스케일러와 텍스처를 준비한다.</summary>
    /// <param name="inputs">이번 화면의 움직임 자료다. 없으면 쓰지 않는다.</param>
    /// <param name="sourceWidth">원본 폭이다.</param><param name="sourceHeight">원본 높이다.</param><param name="destWidth">출력 폭이다.</param><param name="destHeight">출력 높이다.</param>
    /// <returns>쓸 수 있으면 참이다. 실패하면 이유를 남기고 이후 화면에서도 시도하지 않는다.</returns>
    private bool PrepareTemporal(TemporalUpscaleInputs? inputs, int sourceWidth, int sourceHeight, int destWidth, int destHeight)
    {
        if (inputs is null || _temporalFailure.Length != 0 || inputs.Width != sourceWidth || inputs.Height != sourceHeight) return false;
        if (!FidelityFxUpscaler.Fits(sourceWidth, sourceHeight, destWidth, destHeight)) return false;
        if (_temporal is not null && _temporal.Size == (sourceWidth, sourceHeight, destWidth, destHeight)) return true;
        WaitIdle();
        DestroyTemporal();
        nint procAddress = NativeLibrary.TryGetExport(NativeLibrary.Load(VulkanLibrary), "vkGetDeviceProcAddr", out nint address) ? address : 0;
        _temporal = FidelityFxUpscaler.CreateVulkan(_device.Handle, _physicalDevice.Handle, procAddress, (sourceWidth, sourceHeight, destWidth, destHeight), out string reason);
        if (_temporal is null) { _temporalFailure = reason; FidelityFxUpscaler.Report("FSR 3.1 대신 FSR 1.0 사용(Vulkan): " + reason); return false; }
        CreateTemporalImage(0, sourceWidth, sourceHeight, VkFormat.R32Sfloat, VkImageUsageFlags.TransferDst);
        CreateTemporalImage(1, sourceWidth, sourceHeight, VkFormat.R16G16Sfloat, VkImageUsageFlags.TransferDst);
        CreateTemporalImage(2, sourceWidth, sourceHeight, VkFormat.R8Unorm, VkImageUsageFlags.TransferDst);
        CreateTemporalImage(3, destWidth, destHeight, ColorFormat, VkImageUsageFlags.Storage);
        CreateTemporalImage(4, sourceWidth, sourceHeight, ColorFormat, VkImageUsageFlags.ColorAttachment);
        _jitterFramebuffer = CreateFramebuffer(_internalRenderPass, _temporalViews[4], sourceWidth, sourceHeight);
        UpdateDescriptor(_temporalSet, _temporalViews[3]);
        FidelityFxUpscaler.Report($"FSR 3.1 사용(Vulkan): {sourceWidth}x{sourceHeight} → {destWidth}x{destHeight}");
        return true;
    }

    /// <summary>FSR 3.1 입력이나 결과 텍스처 한 장을 만든다.</summary>
    private void CreateTemporalImage(int index, int width, int height, VkFormat format, VkImageUsageFlags usage)
    {
        CreateTexture(width, height, format, usage | VkImageUsageFlags.Sampled, out _temporalImages[index], out _temporalViews[index], out _temporalMemories[index]);
        _temporalLayouts[index] = VkImageLayout.Undefined;
    }

    /// <summary>입력을 올리고 확대 명령을 기록한다. 끝나면 결과 텍스처를 최종 출력 패스가 읽을 수 있다.</summary>
    /// <param name="inputs">이번 화면의 움직임 자료다.</param><param name="color">확대할 색의 디스크립터 셋이다.</param><param name="offset">업로드 버퍼에서 색 다음의 빈 위치다.</param>
    /// <param name="milliseconds">이전 화면부터 흐른 시간이다.</param>
    /// <returns>기록했으면 참이다. 거짓이면 같은 명령 목록에 FSR 1.0을 이어서 기록해도 된다.</returns>
    private bool RecordTemporal(TemporalUpscaleInputs inputs, VkDescriptorSet color, int offset, float milliseconds)
    {
        int count = inputs.Width * inputs.Height; int[] sizes = [count * 4, count * 4, count];
        Span<byte> mapped = new(_uploadMapped + offset, count * 9);
        MemoryMarshal.AsBytes(inputs.Depth.AsSpan()).CopyTo(mapped); MemoryMarshal.AsBytes(inputs.Motion.AsSpan()).CopyTo(mapped[sizes[0]..]); inputs.Reactive.CopyTo(mapped[(count * 8)..]);
        ulong at = (ulong)offset;
        // 깊이, 움직임, 반응 마스크 순서로 버퍼에서 텍스처로 옮긴다.
        for (int index = 0; index < sizes.Length; index++)
        {
            Transition(_commandBuffer, _temporalImages[index], ref _temporalLayouts[index], VkImageLayout.TransferDstOptimal,
                VkPipelineStageFlags.ComputeShader, VkAccessFlags.None, VkPipelineStageFlags.Transfer, VkAccessFlags.TransferWrite);
            var region = new VkBufferImageCopy
            {
                bufferOffset = at, imageSubresource = new VkImageSubresourceLayers(VkImageAspectFlags.Color, 0, 0, 1),
                imageExtent = new VkExtent3D((uint)inputs.Width, (uint)inputs.Height, 1),
            };
            _deviceApi.vkCmdCopyBufferToImage(_commandBuffer, _uploadBuffer, _temporalImages[index], VkImageLayout.TransferDstOptimal, 1, &region);
            Transition(_commandBuffer, _temporalImages[index], ref _temporalLayouts[index], SampledLayout,
                VkPipelineStageFlags.Transfer, VkAccessFlags.TransferWrite, VkPipelineStageFlags.ComputeShader, VkAccessFlags.ShaderRead);
            at += (ulong)sizes[index];
        }
        Transition(_commandBuffer, _temporalImages[3], ref _temporalLayouts[3], VkImageLayout.General,
            VkPipelineStageFlags.FragmentShader, VkAccessFlags.None, VkPipelineStageFlags.ComputeShader, VkAccessFlags.ShaderWrite);
        _temporal!.NextJitter();
        TransitionToColorAttachment(_temporalImages[4], ref _temporalLayouts[4]);
        BeginRenderPass(_internalRenderPass, _jitterFramebuffer, inputs.Width, inputs.Height);
        DrawPass(_jitterPipeline, color, inputs.Width, inputs.Height, inputs.Width, inputs.Height, inputs.Width, inputs.Height,
            BitConverter.SingleToInt32Bits(_temporal.Jitter.X), BitConverter.SingleToInt32Bits(_temporal.Jitter.Y));
        _deviceApi.vkCmdEndRenderPass(_commandBuffer);
        TransitionToSampled(_temporalImages[4], ref _temporalLayouts[4]);
        // 색은 앞 단계가 픽셀 셰이더용으로 끝냈으므로 계산 셰이더에서도 보이게 한다.
        var visible = new VkMemoryBarrier { sType = VkStructureType.MemoryBarrier, srcAccessMask = VkAccessFlags.MemoryWrite, dstAccessMask = VkAccessFlags.ShaderRead };
        _deviceApi.vkCmdPipelineBarrier(_commandBuffer, VkPipelineStageFlags.AllCommands, VkPipelineStageFlags.ComputeShader, VkDependencyFlags.None, 1, &visible, 0, null, 0, null);
        uint code = _temporal.Dispatch(_commandBuffer.Handle, (nint)_temporalImages[4].Handle, (nint)_temporalImages[0].Handle, (nint)_temporalImages[1].Handle,
            (nint)_temporalImages[2].Handle, (nint)_temporalImages[3].Handle, milliseconds, FidelityFxUpscaler.Sharpness, inputs.Reset || !_temporalContinuous);
        if (code != 0) { _temporalFailure = "ffxDispatch " + code; FidelityFxUpscaler.Report("FSR 3.1 대신 FSR 1.0 사용(Vulkan): " + _temporalFailure); return false; }
        Transition(_commandBuffer, _temporalImages[3], ref _temporalLayouts[3], SampledLayout,
            VkPipelineStageFlags.ComputeShader, VkAccessFlags.ShaderWrite, VkPipelineStageFlags.FragmentShader, VkAccessFlags.ShaderRead);
        return true;
    }

    /// <summary>업스케일러와 전용 텍스처를 해제한다. 호출 전에 GPU가 쉬어야 한다.</summary>
    private void DestroyTemporal()
    {
        _temporal?.Dispose(); _temporal = null; _temporalContinuous = false;
        if (!_jitterFramebuffer.IsNull) { _deviceApi.vkDestroyFramebuffer(_jitterFramebuffer); _jitterFramebuffer = VkFramebuffer.Null; }
        // 다섯 텍스처를 차례로 반납한다. 만들지 않은 칸은 비어 있어 건너뛴다.
        for (int index = 0; index < _temporalImages.Length; index++)
        {
            VkFramebuffer none = VkFramebuffer.Null;
            DestroyTarget(ref _temporalImages[index], ref _temporalViews[index], ref _temporalMemories[index], ref none, null);
        }
    }
}
