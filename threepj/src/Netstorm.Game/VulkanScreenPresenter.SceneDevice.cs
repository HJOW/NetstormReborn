using Netstorm.Three.Scene;
using Vortice.ShaderCompiler;
using Vortice.Vulkan;

// 3D 장면이 쓰는 Vulkan 자원 만들기·지우기·제출·캡처를 모은 부분이다. 2027-01-02 TP-1에서 추가했다.
namespace Netstorm.Client.Host;

public sealed unsafe partial class VulkanScreenPresenter
{
    /// <summary>파이프라인이 읽는 정점의 종류다.</summary>
    private enum SceneInput
    {
        /// <summary>정점 없이 화면을 덮는 삼각형 하나다.</summary>
        None,
        /// <summary>물체의 정점이다.</summary>
        Mesh,
        /// <summary>그림 조각의 정점이다.</summary>
        Billboard,
    }

    /// <summary>화면을 읽어 오는 버퍼다.</summary>
    private readonly MappedBuffer _captureBuffer = new();

    /// <summary>그림 읽는 방식을 만든다.</summary>
    /// <param name="filter">이웃을 섞을지다.</param>
    /// <param name="address">그림 밖을 읽는 방법이다.</param>
    /// <param name="compare">그림자 깊이를 비교해 돌려줄지다.</param>
    private VkSampler CreateSceneSampler(VkFilter filter, VkSamplerAddressMode address, bool compare)
    {
        var info = new VkSamplerCreateInfo
        {
            sType = VkStructureType.SamplerCreateInfo, magFilter = filter, minFilter = filter, mipmapMode = filter == VkFilter.Linear ? VkSamplerMipmapMode.Linear : VkSamplerMipmapMode.Nearest,
            addressModeU = address, addressModeV = address, addressModeW = address, compareEnable = compare, compareOp = VkCompareOp.LessOrEqual, maxLod = compare ? 0 : 16,
        };
        VkSampler sampler;
        Check(_deviceApi.vkCreateSampler(&info, &sampler), "장면 샘플러 생성");
        return sampler;
    }

    /// <summary>디스크립터 묶음 하나를 받는다.</summary>
    private VkDescriptorSet AllocateSet(VkDescriptorSetLayout layout)
    {
        var info = new VkDescriptorSetAllocateInfo { sType = VkStructureType.DescriptorSetAllocateInfo, descriptorPool = _scenePool, descriptorSetCount = 1, pSetLayouts = &layout };
        VkDescriptorSet set;
        Check(_deviceApi.vkAllocateDescriptorSets(&info, &set), "장면 디스크립터 할당");
        return set;
    }

    /// <summary>묶음의 한 자리에 그림을 연결한다.</summary>
    private void WriteImage(VkDescriptorSet set, uint binding, VkImageView view, VkSampler sampler)
    {
        var image = new VkDescriptorImageInfo { sampler = sampler, imageView = view, imageLayout = SampledLayout };
        var write = new VkWriteDescriptorSet { sType = VkStructureType.WriteDescriptorSet, dstSet = set, dstBinding = binding, descriptorCount = 1, descriptorType = VkDescriptorType.CombinedImageSampler, pImageInfo = &image };
        _deviceApi.vkUpdateDescriptorSets(1, &write, 0, null);
    }

    /// <summary>프레임 공통 묶음의 한 자리에 버퍼를 연결한다.</summary>
    private void WriteBuffer(uint binding, MappedBuffer buffer, VkDescriptorType type)
    {
        var info = new VkDescriptorBufferInfo { buffer = buffer.Buffer, offset = 0, range = ulong.MaxValue };
        var write = new VkWriteDescriptorSet { sType = VkStructureType.WriteDescriptorSet, dstSet = _frameSet, dstBinding = binding, descriptorCount = 1, descriptorType = type, pBufferInfo = &info };
        _deviceApi.vkUpdateDescriptorSets(1, &write, 0, null);
    }

    /// <summary>버퍼와 메모리를 만든다.</summary>
    private (VkBuffer Buffer, VkDeviceMemory Memory) CreateBuffer(ulong size, VkBufferUsageFlags usage, VkMemoryPropertyFlags properties)
    {
        var info = new VkBufferCreateInfo { sType = VkStructureType.BufferCreateInfo, size = size, usage = usage, sharingMode = VkSharingMode.Exclusive };
        VkBuffer buffer;
        Check(_deviceApi.vkCreateBuffer(&info, &buffer), "장면 버퍼 생성");
        VkMemoryRequirements requirements;
        _deviceApi.vkGetBufferMemoryRequirements(buffer, &requirements);
        var allocation = new VkMemoryAllocateInfo { sType = VkStructureType.MemoryAllocateInfo, allocationSize = requirements.size, memoryTypeIndex = FindMemoryType(requirements.memoryTypeBits, properties) };
        VkDeviceMemory memory;
        Check(_deviceApi.vkAllocateMemory(&allocation, &memory), "장면 버퍼 메모리 할당");
        Check(_deviceApi.vkBindBufferMemory(buffer, memory, 0), "장면 버퍼 메모리 연결");
        return (buffer, memory);
    }

    /// <summary>CPU가 채우는 버퍼를 필요한 크기 이상으로 맞춘다. 커질 때는 여유를 두고 다시 만든다.</summary>
    private void EnsureBuffer(MappedBuffer buffer, ulong size, VkBufferUsageFlags usage)
    {
        if (buffer.Size >= Math.Max(size, 1)) return;
        WaitIdle();
        DestroyBuffer(buffer);
        buffer.Size = Math.Max(size + size / 2, 256);
        (buffer.Buffer, buffer.Memory) = CreateBuffer(buffer.Size, usage, VkMemoryPropertyFlags.HostVisible | VkMemoryPropertyFlags.HostCoherent);
        void* data;
        Check(_deviceApi.vkMapMemory(buffer.Memory, 0, buffer.Size, VkMemoryMapFlags.None, &data), "장면 버퍼 매핑");
        buffer.Data = (byte*)data;
    }

    /// <summary>CPU가 채우는 버퍼를 돌려준다.</summary>
    private void DestroyBuffer(MappedBuffer buffer)
    {
        if (buffer.Buffer.IsNull) return;
        _deviceApi.vkUnmapMemory(buffer.Memory);
        _deviceApi.vkDestroyBuffer(buffer.Buffer);
        _deviceApi.vkFreeMemory(buffer.Memory);
        (buffer.Buffer, buffer.Memory, buffer.Size) = (VkBuffer.Null, VkDeviceMemory.Null, 0);
        buffer.Data = null;
    }

    /// <summary>그림과 뷰를 만든다.</summary>
    /// <param name="width">너비다.</param>
    /// <param name="height">높이다.</param>
    /// <param name="format">픽셀 형식이다.</param>
    /// <param name="usage">쓰임새다.</param>
    /// <param name="levels">절반씩 줄인 단계 수다.</param>
    /// <param name="samples">한 픽셀의 점 수다.</param>
    private Target CreateTarget(int width, int height, VkFormat format, VkImageUsageFlags usage, int levels, int samples)
    {
        var info = new VkImageCreateInfo
        {
            sType = VkStructureType.ImageCreateInfo, imageType = VkImageType.Image2D, format = format, extent = new VkExtent3D((uint)width, (uint)height, 1), mipLevels = (uint)levels, arrayLayers = 1,
            samples = (VkSampleCountFlags)samples, tiling = VkImageTiling.Optimal, usage = usage, sharingMode = VkSharingMode.Exclusive, initialLayout = VkImageLayout.Undefined,
        };
        Target target = default;
        VkImage image;
        Check(_deviceApi.vkCreateImage(&info, &image), "장면 그림 생성");
        target.Image = image;
        VkMemoryRequirements requirements;
        _deviceApi.vkGetImageMemoryRequirements(image, &requirements);
        var allocation = new VkMemoryAllocateInfo { sType = VkStructureType.MemoryAllocateInfo, allocationSize = requirements.size, memoryTypeIndex = FindMemoryType(requirements.memoryTypeBits, VkMemoryPropertyFlags.DeviceLocal) };
        VkDeviceMemory memory;
        Check(_deviceApi.vkAllocateMemory(&allocation, &memory), "장면 그림 메모리 할당");
        target.Memory = memory;
        Check(_deviceApi.vkBindImageMemory(image, memory, 0), "장면 그림 메모리 연결");
        var viewInfo = new VkImageViewCreateInfo
        {
            sType = VkStructureType.ImageViewCreateInfo, image = image, viewType = VkImageViewType.Image2D, format = format, components = VkComponentMapping.Identity,
            subresourceRange = new VkImageSubresourceRange(format == DepthFormat ? VkImageAspectFlags.Depth : VkImageAspectFlags.Color, 0, (uint)levels, 0, 1),
        };
        VkImageView view;
        Check(_deviceApi.vkCreateImageView(&viewInfo, &view), "장면 그림 뷰 생성");
        target.View = view;
        return target;
    }

    /// <summary>그림을 돌려준다.</summary>
    private void DestroyTarget(ref Target target)
    {
        if (!target.View.IsNull) _deviceApi.vkDestroyImageView(target.View);
        if (!target.Image.IsNull) _deviceApi.vkDestroyImage(target.Image);
        if (!target.Memory.IsNull) _deviceApi.vkFreeMemory(target.Memory);
        target = default;
    }

    /// <summary>크기에 딸린 장면 그림을 돌려준다.</summary>
    private void DestroySceneTargets()
    {
        if (!_sceneFramebuffer.IsNull) _deviceApi.vkDestroyFramebuffer(_sceneFramebuffer);
        _sceneFramebuffer = VkFramebuffer.Null;
        DestroyTarget(ref _sceneColor); DestroyTarget(ref _sceneMotion); DestroyTarget(ref _sceneDepth); DestroyTarget(ref _multiColor); DestroyTarget(ref _multiMotion);
    }

    /// <summary>찍는 점 수에 딸린 파이프라인과 렌더패스를 돌려준다.</summary>
    private void DestroyScenePipelines()
    {
        if (!_meshPipeline.IsNull) _deviceApi.vkDestroyPipeline(_meshPipeline);
        if (!_billboardPipeline.IsNull) _deviceApi.vkDestroyPipeline(_billboardPipeline);
        if (!_scenePass.IsNull) _deviceApi.vkDestroyRenderPass(_scenePass);
        (_meshPipeline, _billboardPipeline, _scenePass) = (VkPipeline.Null, VkPipeline.Null, VkRenderPass.Null);
    }

    /// <summary>프레임버퍼를 만든다.</summary>
    private VkFramebuffer CreateSceneFramebuffer(VkRenderPass pass, VkImageView* views, uint count, int width, int height)
    {
        var info = new VkFramebufferCreateInfo { sType = VkStructureType.FramebufferCreateInfo, renderPass = pass, attachmentCount = count, pAttachments = views, width = (uint)width, height = (uint)height, layers = 1 };
        VkFramebuffer framebuffer;
        Check(_deviceApi.vkCreateFramebuffer(&info, &framebuffer), "장면 프레임버퍼 생성");
        return framebuffer;
    }

    /// <summary>그림자 지도의 렌더패스다. 끝나면 픽셀 셰이더가 바로 읽을 수 있다.</summary>
    private VkRenderPass CreateShadowPass()
    {
        VkAttachmentDescription depth = Attachment(DepthFormat, 1, true, SampledLayout);
        var reference = new VkAttachmentReference(0, VkImageLayout.DepthStencilAttachmentOptimal);
        var subpass = new VkSubpassDescription { pipelineBindPoint = VkPipelineBindPoint.Graphics, pDepthStencilAttachment = &reference };
        return CreatePass(&depth, 1, &subpass);
    }

    /// <summary>장면의 렌더패스다. 색·움직임·깊이에 쓰고, 여러 점을 찍으면 한 점으로 평균한 그림도 만든다.</summary>
    private VkRenderPass CreateScenePass(int samples)
    {
        var attachments = stackalloc VkAttachmentDescription[5];
        bool multi = samples > 1;
        attachments[0] = Attachment(ColorFormat, samples, !multi, multi ? VkImageLayout.ColorAttachmentOptimal : SampledLayout);
        attachments[1] = Attachment(MotionFormat, samples, !multi, multi ? VkImageLayout.ColorAttachmentOptimal : SampledLayout);
        attachments[2] = Attachment(DepthFormat, samples, true, SampledLayout);
        attachments[3] = Attachment(ColorFormat, 1, true, SampledLayout);
        attachments[4] = Attachment(MotionFormat, 1, true, SampledLayout);
        var colors = stackalloc VkAttachmentReference[2];
        var resolves = stackalloc VkAttachmentReference[2];
        // 색과 움직임을 차례로 연결한다
        for (uint i = 0; i < 2; i++) (colors[i], resolves[i]) = (new(i, VkImageLayout.ColorAttachmentOptimal), new(i + 3, VkImageLayout.ColorAttachmentOptimal));
        var depth = new VkAttachmentReference(2, VkImageLayout.DepthStencilAttachmentOptimal);
        var subpass = new VkSubpassDescription { pipelineBindPoint = VkPipelineBindPoint.Graphics, colorAttachmentCount = 2, pColorAttachments = colors, pResolveAttachments = multi ? resolves : null, pDepthStencilAttachment = &depth };
        return CreatePass(attachments, multi ? 5u : 3u, &subpass);
    }

    /// <summary>처음에 지우고 시작하는 첨부 하나의 설명이다.</summary>
    private static VkAttachmentDescription Attachment(VkFormat format, int samples, bool store, VkImageLayout last) => new()
    {
        format = format, samples = (VkSampleCountFlags)samples, loadOp = VkAttachmentLoadOp.Clear, storeOp = store ? VkAttachmentStoreOp.Store : VkAttachmentStoreOp.DontCare,
        stencilLoadOp = VkAttachmentLoadOp.DontCare, stencilStoreOp = VkAttachmentStoreOp.DontCare, initialLayout = VkImageLayout.Undefined, finalLayout = last,
    };

    /// <summary>앞 작업을 기다리고, 끝난 그림을 픽셀 셰이더가 읽을 수 있게 하는 렌더패스를 만든다.</summary>
    private VkRenderPass CreatePass(VkAttachmentDescription* attachments, uint count, VkSubpassDescription* subpass)
    {
        const VkPipelineStageFlags Write = VkPipelineStageFlags.ColorAttachmentOutput | VkPipelineStageFlags.EarlyFragmentTests | VkPipelineStageFlags.LateFragmentTests;
        const VkAccessFlags WriteAccess = VkAccessFlags.ColorAttachmentWrite | VkAccessFlags.DepthStencilAttachmentWrite;
        var dependencies = stackalloc VkSubpassDependency[2];
        dependencies[0] = new VkSubpassDependency { srcSubpass = uint.MaxValue, dstSubpass = 0, srcStageMask = VkPipelineStageFlags.FragmentShader | Write, dstStageMask = Write, srcAccessMask = VkAccessFlags.ShaderRead | WriteAccess, dstAccessMask = WriteAccess | VkAccessFlags.DepthStencilAttachmentRead };
        dependencies[1] = new VkSubpassDependency { srcSubpass = 0, dstSubpass = uint.MaxValue, srcStageMask = Write, dstStageMask = VkPipelineStageFlags.FragmentShader, srcAccessMask = WriteAccess, dstAccessMask = VkAccessFlags.ShaderRead };
        var info = new VkRenderPassCreateInfo { sType = VkStructureType.RenderPassCreateInfo, attachmentCount = count, pAttachments = attachments, subpassCount = 1, pSubpasses = subpass, dependencyCount = 2, pDependencies = dependencies };
        VkRenderPass pass;
        Check(_deviceApi.vkCreateRenderPass(&info, &pass), "장면 렌더패스 생성");
        return pass;
    }

    /// <summary>렌더패스를 시작하고 그릴 범위를 정한다.</summary>
    /// <param name="commands">적을 명령이다.</param>
    /// <param name="pass">시작할 렌더패스다.</param>
    /// <param name="framebuffer">그릴 곳이다.</param>
    /// <param name="width">너비다.</param>
    /// <param name="height">높이다.</param>
    /// <param name="colors">색 첨부 수다. 깊이는 그다음 자리다.</param>
    private void BeginScenePass(VkCommandBuffer commands, VkRenderPass pass, VkFramebuffer framebuffer, int width, int height, int colors)
    {
        var clears = stackalloc VkClearValue[5];
        clears[0] = new VkClearValue(0.40f, 0.39f, 0.48f, 1);
        // 나머지는 0으로 지우고 깊이만 가장 먼 값으로 지운다
        for (int i = 1; i < 5; i++) clears[i] = new VkClearValue(0, 0, 0, 0);
        if (colors != 1) clears[colors].depthStencil = new VkClearDepthStencilValue(1, 0);
        var info = new VkRenderPassBeginInfo { sType = VkStructureType.RenderPassBeginInfo, renderPass = pass, framebuffer = framebuffer, renderArea = new VkRect2D(0, 0, (uint)width, (uint)height), clearValueCount = 5, pClearValues = clears };
        _deviceApi.vkCmdBeginRenderPass(commands, &info, VkSubpassContents.Inline);
        var viewport = new VkViewport(0, 0, width, height, 0, 1);
        var scissor = new VkRect2D(0, 0, (uint)width, (uint)height);
        _deviceApi.vkCmdSetViewport(commands, 0, 1, &viewport);
        _deviceApi.vkCmdSetScissor(commands, 0, 1, &scissor);
    }

    /// <summary>장면 파이프라인을 만든다.</summary>
    /// <param name="pass">쓸 렌더패스다.</param>
    /// <param name="vertexSource">정점 셰이더 원문이다.</param>
    /// <param name="pixelSource">픽셀 셰이더 원문이다.</param>
    /// <param name="input">정점 종류다.</param>
    /// <param name="colors">색 첨부 수다. 0이면 깊이만, 1이면 깊이 없이 색만 쓴다.</param>
    /// <param name="samples">한 픽셀에 찍는 점 수다.</param>
    private VkPipeline CreateScenePipeline(VkRenderPass pass, string vertexSource, string pixelSource, SceneInput input, int colors, int samples)
    {
        VkShaderModule vertex = CreateShaderModule(ShaderSource("scene.vert", vertexSource, ShaderKind.GLSL_VertexShader)), pixel = CreateShaderModule(ShaderSource("scene.frag", pixelSource, ShaderKind.GLSL_FragmentShader));
        try
        {
            fixed (byte* entry = MainEntryPoint)
            {
                var stages = stackalloc VkPipelineShaderStageCreateInfo[2];
                stages[0] = new VkPipelineShaderStageCreateInfo { sType = VkStructureType.PipelineShaderStageCreateInfo, stage = VkShaderStageFlags.Vertex, module = vertex, pName = entry };
                stages[1] = new VkPipelineShaderStageCreateInfo { sType = VkStructureType.PipelineShaderStageCreateInfo, stage = VkShaderStageFlags.Fragment, module = pixel, pName = entry };
                var binding = new VkVertexInputBindingDescription { binding = 0, stride = input == SceneInput.Mesh ? (uint)VertexStride : (uint)sizeof(BillboardVertex), inputRate = VkVertexInputRate.Vertex };
                var attributes = stackalloc VkVertexInputAttributeDescription[6];
                uint count = 0;
                if (input == SceneInput.Mesh)
                {
                    Add(VkFormat.R32G32B32Sfloat, 0); Add(VkFormat.R8G8B8A8Snorm, 12); Add(VkFormat.R32G32Sfloat, 16); Add(VkFormat.R8G8B8A8Unorm, 24); Add(VkFormat.R8G8B8A8Uint, 28); Add(VkFormat.R8G8B8A8Unorm, 32);
                }
                else if (input == SceneInput.Billboard) { Add(VkFormat.R32G32B32Sfloat, 0); Add(VkFormat.R32G32Sfloat, 12); Add(VkFormat.R32Uint, 20); }
                var vertexInput = new VkPipelineVertexInputStateCreateInfo { sType = VkStructureType.PipelineVertexInputStateCreateInfo, vertexBindingDescriptionCount = input == SceneInput.None ? 0u : 1u, pVertexBindingDescriptions = &binding, vertexAttributeDescriptionCount = count, pVertexAttributeDescriptions = attributes };
                var assembly = new VkPipelineInputAssemblyStateCreateInfo { sType = VkStructureType.PipelineInputAssemblyStateCreateInfo, topology = VkPrimitiveTopology.TriangleList };
                var viewport = new VkPipelineViewportStateCreateInfo { sType = VkStructureType.PipelineViewportStateCreateInfo, viewportCount = 1, scissorCount = 1 };
                // 바깥에서 볼 때 시계 방향이 앞면이다. 그림자는 얇은 면도 빠지지 않게 양면을 그린다
                var raster = new VkPipelineRasterizationStateCreateInfo
                {
                    sType = VkStructureType.PipelineRasterizationStateCreateInfo, polygonMode = VkPolygonMode.Fill, lineWidth = 1, frontFace = VkFrontFace.Clockwise, cullMode = input == SceneInput.Mesh && colors > 0 ? VkCullModeFlags.Back : VkCullModeFlags.None,
                    depthBiasEnable = colors == 0, depthBiasConstantFactor = 1.5f, depthBiasSlopeFactor = 2.0f,
                };
                var multisample = new VkPipelineMultisampleStateCreateInfo { sType = VkStructureType.PipelineMultisampleStateCreateInfo, rasterizationSamples = (VkSampleCountFlags)samples };
                var depth = new VkPipelineDepthStencilStateCreateInfo { sType = VkStructureType.PipelineDepthStencilStateCreateInfo, depthTestEnable = colors != 1, depthWriteEnable = colors != 1, depthCompareOp = VkCompareOp.LessOrEqual };
                var blends = stackalloc VkPipelineColorBlendAttachmentState[2];
                blends[0] = blends[1] = new VkPipelineColorBlendAttachmentState { colorWriteMask = VkColorComponentFlags.R | VkColorComponentFlags.G | VkColorComponentFlags.B | VkColorComponentFlags.A };
                var blend = new VkPipelineColorBlendStateCreateInfo { sType = VkStructureType.PipelineColorBlendStateCreateInfo, attachmentCount = (uint)colors, pAttachments = blends };
                var states = stackalloc VkDynamicState[2];
                (states[0], states[1]) = (VkDynamicState.Viewport, VkDynamicState.Scissor);
                var dynamic = new VkPipelineDynamicStateCreateInfo { sType = VkStructureType.PipelineDynamicStateCreateInfo, dynamicStateCount = 2, pDynamicStates = states };
                var info = new VkGraphicsPipelineCreateInfo
                {
                    sType = VkStructureType.GraphicsPipelineCreateInfo, stageCount = 2, pStages = stages, pVertexInputState = &vertexInput, pInputAssemblyState = &assembly, pViewportState = &viewport, pRasterizationState = &raster,
                    pMultisampleState = &multisample, pDepthStencilState = &depth, pColorBlendState = &blend, pDynamicState = &dynamic, layout = _sceneLayout, renderPass = pass, basePipelineIndex = -1,
                };
                VkPipeline pipeline;
                Check(_deviceApi.vkCreateGraphicsPipelines(VkPipelineCache.Null, 1, &info, &pipeline), "장면 파이프라인 생성");
                return pipeline;

                // 정점 성분 하나를 더한다
                void Add(VkFormat format, uint offset) { attributes[count] = new VkVertexInputAttributeDescription { location = count, binding = 0, format = format, offset = offset }; count++; }
            }
        }
        finally { _deviceApi.vkDestroyShaderModule(vertex); _deviceApi.vkDestroyShaderModule(pixel); }
    }

    /// <summary>한 번만 쓰는 명령을 바로 실행하고 기다린다.</summary>
    /// <param name="record">명령을 적는 함수다.</param>
    private void OneTime(Action<VkCommandBuffer> record)
    {
        WaitIdle();
        var begin = new VkCommandBufferBeginInfo { sType = VkStructureType.CommandBufferBeginInfo, flags = VkCommandBufferUsageFlags.OneTimeSubmit };
        VkCommandBuffer commands = _commandBuffer;
        Check(_deviceApi.vkResetCommandBuffer(commands, VkCommandBufferResetFlags.None), "일회용 명령 초기화");
        Check(_deviceApi.vkBeginCommandBuffer(commands, &begin), "일회용 명령 시작");
        record(commands);
        Check(_deviceApi.vkEndCommandBuffer(commands), "일회용 명령 끝");
        var submit = new VkSubmitInfo { sType = VkStructureType.SubmitInfo, commandBufferCount = 1, pCommandBuffers = &commands };
        Check(_deviceApi.vkQueueSubmit(_queue, 1, &submit, VkFence.Null), "일회용 명령 제출");
        Check(_deviceApi.vkQueueWaitIdle(_queue), "일회용 명령 대기");
    }

    /// <summary>그림의 배치를 바꾼다. 앞뒤 작업을 모두 기다리는 단순한 방식이며 올리기에만 쓴다.</summary>
    private void SceneBarrier(VkCommandBuffer commands, VkImage image, VkImageLayout from, VkImageLayout to, int levels)
    {
        var barrier = new VkImageMemoryBarrier
        {
            sType = VkStructureType.ImageMemoryBarrier, srcAccessMask = VkAccessFlags.MemoryWrite, dstAccessMask = VkAccessFlags.MemoryRead | VkAccessFlags.MemoryWrite, oldLayout = from, newLayout = to,
            srcQueueFamilyIndex = QueueFamilyIgnored, dstQueueFamilyIndex = QueueFamilyIgnored, image = image, subresourceRange = new VkImageSubresourceRange(VkImageAspectFlags.Color, 0, (uint)levels, 0, 1),
        };
        _deviceApi.vkCmdPipelineBarrier(commands, VkPipelineStageFlags.AllCommands, VkPipelineStageFlags.AllCommands, VkDependencyFlags.None, 0, null, 0, null, 1, &barrier);
    }

    /// <summary>버퍼에서 그림 한 단계로 옮기는 범위다.</summary>
    private static VkBufferImageCopy CopyRegion(ulong offset, int width, int height, int level) => new()
    {
        bufferOffset = offset, imageSubresource = new VkImageSubresourceLayers(VkImageAspectFlags.Color, (uint)level, 0, 1), imageExtent = new VkExtent3D((uint)width, (uint)height, 1),
    };

    /// <summary>RGBA 그림을 가로세로 절반으로 줄인다.</summary>
    private static (byte[] Pixels, int Width, int Height) Halve(byte[] pixels, int width, int height)
    {
        int nextWidth = Math.Max(1, width / 2), nextHeight = Math.Max(1, height / 2);
        var next = new byte[nextWidth * nextHeight * 4];
        // 줄어든 그림의 점을 차례로 채운다
        for (int i = 0; i < nextWidth * nextHeight; i++)
        {
            int x = i % nextWidth * 2, y = i / nextWidth * 2, right = Math.Min(x + 1, width - 1), below = Math.Min(y + 1, height - 1);
            // 네 성분을 저마다 평균한다
            for (int c = 0; c < 4; c++) next[i * 4 + c] = (byte)((pixels[(y * width + x) * 4 + c] + pixels[(y * width + right) * 4 + c] + pixels[(below * width + x) * 4 + c] + pixels[(below * width + right) * 4 + c]) / 4);
        }
        return (next, nextWidth, nextHeight);
    }

    /// <summary>다음에 그릴 창 그림을 받는다. 창 크기가 달라졌으면 스왑체인을 다시 만든다.</summary>
    private uint AcquireImage(int clientWidth, int clientHeight)
    {
        uint index = 0;
        VkResult result = _deviceApi.vkAcquireNextImageKHR(_swapChain, ulong.MaxValue, _imageAvailable, VkFence.Null, &index);
        if (result == VkResult.ErrorOutOfDateKHR)
        {
            WaitIdle();
            DestroySwapChain();
            CreateSwapChain(clientWidth, clientHeight);
            result = _deviceApi.vkAcquireNextImageKHR(_swapChain, ulong.MaxValue, _imageAvailable, VkFence.Null, &index);
        }
        Check(result, "창 그림 획득");
        return index;
    }

    /// <summary>적은 명령을 실행하고 창에 보인다.</summary>
    private void SubmitAndPresent(uint imageIndex)
    {
        VkPipelineStageFlags stage = VkPipelineStageFlags.ColorAttachmentOutput;
        VkSemaphore available = _imageAvailable, finished = _renderFinished;
        VkCommandBuffer commands = _commandBuffer;
        var submit = new VkSubmitInfo { sType = VkStructureType.SubmitInfo, waitSemaphoreCount = 1, pWaitSemaphores = &available, pWaitDstStageMask = &stage, commandBufferCount = 1, pCommandBuffers = &commands, signalSemaphoreCount = 1, pSignalSemaphores = &finished };
        Check(_deviceApi.vkQueueSubmit(_queue, 1, &submit, VkFence.Null), "장면 명령 제출");
        VkSwapchainKHR swapChain = _swapChain;
        var present = new VkPresentInfoKHR { sType = VkStructureType.PresentInfoKHR, waitSemaphoreCount = 1, pWaitSemaphores = &finished, swapchainCount = 1, pSwapchains = &swapChain, pImageIndices = &imageIndex };
        VkResult result = _deviceApi.vkQueuePresentKHR(_queue, &present);
        if (result is VkResult.ErrorOutOfDateKHR or VkResult.SuboptimalKHR) _swapchainOutOfDate = true;
        else Check(result, "장면 표시");
    }

    /// <summary>완성된 창 그림을 CPU 버퍼로 옮기는 명령을 적는다.</summary>
    private void RecordCapture(VkCommandBuffer commands, uint imageIndex)
    {
        EnsureBuffer(_captureBuffer, _swapExtent.width * (ulong)_swapExtent.height * 4, VkBufferUsageFlags.TransferDst);
        Transition(commands, _swapImages[imageIndex], ref _swapLayouts[imageIndex], VkImageLayout.TransferSrcOptimal,
            VkPipelineStageFlags.ColorAttachmentOutput, VkAccessFlags.ColorAttachmentWrite, VkPipelineStageFlags.Transfer, VkAccessFlags.TransferRead);
        VkBufferImageCopy region = CopyRegion(0, (int)_swapExtent.width, (int)_swapExtent.height, 0);
        _deviceApi.vkCmdCopyImageToBuffer(commands, _swapImages[imageIndex], VkImageLayout.TransferSrcOptimal, _captureBuffer.Buffer, 1, &region);
    }

    /// <summary>옮겨 둔 창 그림을 PNG로 저장한다.</summary>
    /// <param name="path">저장할 경로다.</param>
    private void SaveCapture(string path)
    {
        WaitIdle();
        int width = (int)_swapExtent.width, height = (int)_swapExtent.height;
        var pixels = new byte[width * height * 4];
        new Span<byte>(_captureBuffer.Data, pixels.Length).CopyTo(pixels);
        bool swap = _swapchainFormat == VkFormat.B8G8R8A8Unorm;
        // 알파를 불투명으로 하고, 파랑이 먼저인 형식이면 순서를 바꾼다
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i + 3] = 255;
            if (swap) (pixels[i], pixels[i + 2]) = (pixels[i + 2], pixels[i]);
        }
        PngFile.Write(path, pixels, width, height);
    }
}
