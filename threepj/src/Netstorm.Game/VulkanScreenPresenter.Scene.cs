using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Netstorm.Client.Display;
using Netstorm.Three.Scene;
using Vortice.ShaderCompiler;
using Vortice.Vulkan;

// 3D 장면을 그리는 부분이다: 그림자 지도 → 장면(색·움직임·깊이) → 8비트 화면 덮기 순서다.
namespace Netstorm.Client.Host;

/// <summary>Vulkan으로 3D 장면을 그린다.</summary>
/// <remarks>
/// 사용법: <see cref="UploadTexture"/>와 <see cref="UploadMesh"/>로 모델을 올리고, 프레임마다 <see cref="PresentScene"/>을 부른다.
/// 깊이는 32비트이며, 움직임 그림과 함께 업스케일링(TP-4)에 그대로 넘길 수 있다. 2027-01-02 TP-1에서 추가했다.
/// </remarks>
public sealed unsafe partial class VulkanScreenPresenter
{
    /// <summary>그림자 지도 한 변의 점 수다.</summary>
    private const int ShadowSize = 2048;
    /// <summary>깊이와 움직임 그림의 형식이다.</summary>
    private const VkFormat DepthFormat = VkFormat.D32Sfloat, MotionFormat = VkFormat.R16G16Sfloat;
    /// <summary>한꺼번에 올려 둘 수 있는 표면 그림 수다.</summary>
    private const int MaxTextures = 256;
    /// <summary>GPU 정점 하나의 바이트 수다.</summary>
    private const int VertexStride = 36;

    /// <summary>GPU에 보내는 정점이다. 방향·색·뼈 비율은 한 성분을 1바이트로 줄인다.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct GpuVertex
    {
        /// <summary>위치다.</summary>
        public Vector3 Position;
        /// <summary>면의 방향이다(부호 있는 8비트 넷).</summary>
        public uint Normal;
        /// <summary>그림 좌표다.</summary>
        public Vector2 Texture;
        /// <summary>곱할 색, 뼈 번호, 뼈 비율이다(8비트 넷씩).</summary>
        public uint Color, Joints, Weights;
    }

    /// <summary>셰이더의 Scene 선언과 같은 배치다.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct SceneUniform
    {
        /// <summary>보기·투영을 합친 행렬, 그 앞 프레임 값, 그림자 행렬이다.</summary>
        public Matrix4x4 ViewProjection, PreviousViewProjection, Shadow;
        /// <summary>카메라와 시각, 햇빛과 번쩍임, 안개 색과 시작, 그 밖의 값이다.</summary>
        public Vector4 Camera, Sun, Fog, Parameters;
    }

    /// <summary>CPU가 매 프레임 채우는 버퍼다.</summary>
    private sealed class MappedBuffer
    {
        /// <summary>버퍼와 메모리다.</summary>
        public VkBuffer Buffer;
        /// <summary>버퍼의 메모리다.</summary>
        public VkDeviceMemory Memory;
        /// <summary>CPU에서 보이는 주소다.</summary>
        public byte* Data;
        /// <summary>바이트 크기다.</summary>
        public ulong Size;
    }

    /// <summary>그림 하나와 그 뷰·메모리다.</summary>
    private struct Target
    {
        /// <summary>그림이다.</summary>
        public VkImage Image;
        /// <summary>그림의 뷰다.</summary>
        public VkImageView View;
        /// <summary>그림의 메모리다.</summary>
        public VkDeviceMemory Memory;
    }

    /// <summary>올려 둔 메시다.</summary>
    private sealed class GpuMesh
    {
        /// <summary>정점과 번호를 이어 담은 버퍼다.</summary>
        public VkBuffer Buffer;
        /// <summary>버퍼의 메모리다.</summary>
        public VkDeviceMemory Memory;
        /// <summary>번호가 시작되는 바이트다.</summary>
        public ulong IndexOffset;
        /// <summary>번호 수다.</summary>
        public uint IndexCount;
        /// <summary>표면 그림 번호다.</summary>
        public int Texture;
    }

    /// <summary>렌더패스들이다.</summary>
    private VkRenderPass _shadowPass, _scenePass;
    /// <summary>프레임 공통 자료와 표면 그림의 디스크립터 배치다.</summary>
    private VkDescriptorSetLayout _frameLayout;
    /// <summary>장면의 디스크립터를 나눠 주는 곳이다.</summary>
    private VkDescriptorPool _scenePool;
    /// <summary>프레임 공통 자료와, 완성된 장면 그림의 묶음이다.</summary>
    private VkDescriptorSet _frameSet, _sceneColorSet;
    /// <summary>장면 파이프라인의 공통 배치다.</summary>
    private VkPipelineLayout _sceneLayout;
    /// <summary>물체, 그림자, 그림 조각, 마지막 덮기의 파이프라인이다.</summary>
    private VkPipeline _meshPipeline, _shadowPipeline, _billboardPipeline, _overlayPipeline;
    /// <summary>표면 그림, 그림자, 정수 그림을 읽는 방식이다.</summary>
    private VkSampler _repeatSampler, _shadowSampler, _pointSampler;
    /// <summary>장면의 색·움직임·깊이와 그림자 지도다. Multi는 여러 점을 찍을 때만 쓴다.</summary>
    private Target _sceneColor, _sceneMotion, _sceneDepth, _multiColor, _multiMotion, _shadowMap, _atlasImage, _overlayImage;
    /// <summary>장면과 그림자의 프레임버퍼다.</summary>
    private VkFramebuffer _sceneFramebuffer, _shadowFramebuffer;
    /// <summary>장면 그림의 크기, 덮개 그림의 크기, 한 픽셀에 찍는 점 수다.</summary>
    private int _sceneWidth, _sceneHeight, _overlayWidth, _overlayHeight, _samples;
    /// <summary>프레임마다 채우는 버퍼들이다.</summary>
    private readonly MappedBuffer _uniforms = new(), _paletteBuffer = new(), _drawBuffer = new(), _boneBuffer = new(), _billboardBuffer = new(), _imageBuffer = new();
    /// <summary>올려 둔 표면 그림들과 그 묶음이다.</summary>
    private readonly List<(Target Image, VkDescriptorSet Set)> _textures = [];
    /// <summary>올려 둔 메시다. 지운 자리는 null이다.</summary>
    private readonly List<GpuMesh?> _meshes = [];
    /// <summary>앞 프레임의 보기·투영 행렬이다.</summary>
    private Matrix4x4 _previousViewProjection;
    /// <summary>같은 메시를 이어 그리기 위한 순서표다.</summary>
    private int[] _drawOrder = [];
    /// <summary>다음 장면을 저장할 경로다. 없으면 저장하지 않는다.</summary>
    private string? _capturePath;

    /// <summary>GPU 이름이다.</summary>
    public string DeviceName
    {
        get
        {
            VkPhysicalDeviceProperties properties;
            _instanceApi.vkGetPhysicalDeviceProperties(_physicalDevice, &properties);
            return Marshal.PtrToStringUTF8((nint)properties.deviceName) ?? "";
        }
    }

    /// <summary>다음에 내보내는 장면을 PNG로 저장하게 한다. 화면 확인과 MCP 캡처에 쓴다.</summary>
    /// <param name="path">저장할 경로다.</param>
    public void CaptureNext(string path) => _capturePath = path;

    /// <summary>장면을 처음 그릴 때 한 번 만드는 자원들이다.</summary>
    private void PrepareScene()
    {
        if (!_sceneLayout.IsNull) return;
        _repeatSampler = CreateSceneSampler(VkFilter.Linear, VkSamplerAddressMode.Repeat, false);
        _shadowSampler = CreateSceneSampler(VkFilter.Linear, VkSamplerAddressMode.ClampToEdge, true);
        _pointSampler = CreateSceneSampler(VkFilter.Nearest, VkSamplerAddressMode.ClampToEdge, false);
        const VkShaderStageFlags Both = VkShaderStageFlags.Vertex | VkShaderStageFlags.Fragment;
        var bindings = stackalloc VkDescriptorSetLayoutBinding[7];
        VkDescriptorType[] kinds = [VkDescriptorType.UniformBuffer, VkDescriptorType.StorageBuffer, VkDescriptorType.StorageBuffer, VkDescriptorType.CombinedImageSampler, VkDescriptorType.UniformBuffer, VkDescriptorType.CombinedImageSampler, VkDescriptorType.CombinedImageSampler];
        // 셰이더의 binding 번호 순서대로 채운다
        for (int i = 0; i < kinds.Length; i++) bindings[i] = new VkDescriptorSetLayoutBinding { binding = (uint)i, descriptorType = kinds[i], descriptorCount = 1, stageFlags = Both };
        var layoutInfo = new VkDescriptorSetLayoutCreateInfo { sType = VkStructureType.DescriptorSetLayoutCreateInfo, bindingCount = 7, pBindings = bindings };
        VkDescriptorSetLayout frameLayout;
        Check(_deviceApi.vkCreateDescriptorSetLayout(&layoutInfo, &frameLayout), "장면 디스크립터 배치 생성");
        _frameLayout = frameLayout;

        var layouts = stackalloc VkDescriptorSetLayout[2];
        (layouts[0], layouts[1]) = (_frameLayout, _descriptorSetLayout);
        var push = new VkPushConstantRange { stageFlags = VkShaderStageFlags.Fragment, offset = 0, size = 24 };
        var pipelineInfo = new VkPipelineLayoutCreateInfo { sType = VkStructureType.PipelineLayoutCreateInfo, setLayoutCount = 2, pSetLayouts = layouts, pushConstantRangeCount = 1, pPushConstantRanges = &push };
        VkPipelineLayout sceneLayout;
        Check(_deviceApi.vkCreatePipelineLayout(&pipelineInfo, &sceneLayout), "장면 파이프라인 배치 생성");
        _sceneLayout = sceneLayout;

        var sizes = stackalloc VkDescriptorPoolSize[3];
        sizes[0] = new VkDescriptorPoolSize(VkDescriptorType.CombinedImageSampler, MaxTextures + 8);
        sizes[1] = new VkDescriptorPoolSize(VkDescriptorType.UniformBuffer, 4);
        sizes[2] = new VkDescriptorPoolSize(VkDescriptorType.StorageBuffer, 4);
        var poolInfo = new VkDescriptorPoolCreateInfo { sType = VkStructureType.DescriptorPoolCreateInfo, maxSets = MaxTextures + 4, poolSizeCount = 3, pPoolSizes = sizes };
        VkDescriptorPool pool;
        Check(_deviceApi.vkCreateDescriptorPool(&poolInfo, &pool), "장면 디스크립터 풀 생성");
        _scenePool = pool;
        _frameSet = AllocateSet(_frameLayout);
        _sceneColorSet = AllocateSet(_descriptorSetLayout);

        _shadowPass = CreateShadowPass();
        _shadowMap = CreateTarget(ShadowSize, ShadowSize, DepthFormat, VkImageUsageFlags.DepthStencilAttachment | VkImageUsageFlags.Sampled, 1, 1);
        VkImageView shadowView = _shadowMap.View;
        _shadowFramebuffer = CreateSceneFramebuffer(_shadowPass, &shadowView, 1, ShadowSize, ShadowSize);
        _atlasImage = CreateTarget(SceneFrame.AtlasSize, SceneFrame.AtlasSize, VkFormat.R8Uint, VkImageUsageFlags.TransferDst | VkImageUsageFlags.Sampled, 1, 1);
        OneTime(commands =>
        {
            SceneBarrier(commands, _atlasImage.Image, VkImageLayout.Undefined, SampledLayout, 1);
        });
        EnsureBuffer(_uniforms, (ulong)sizeof(SceneUniform), VkBufferUsageFlags.UniformBuffer);
        EnsureBuffer(_paletteBuffer, 256 * 16, VkBufferUsageFlags.UniformBuffer);
        EnsureBuffer(_drawBuffer, 1024 * (ulong)sizeof(SceneDraw), VkBufferUsageFlags.StorageBuffer);
        EnsureBuffer(_boneBuffer, 4096 * 64, VkBufferUsageFlags.StorageBuffer);
        EnsureBuffer(_billboardBuffer, 4096 * (ulong)sizeof(BillboardVertex), VkBufferUsageFlags.VertexBuffer);
        WriteImage(_frameSet, 3, _shadowMap.View, _shadowSampler);
        WriteImage(_frameSet, 5, _atlasImage.View, _pointSampler);
        _shadowPipeline = CreateScenePipeline(_shadowPass, ShadowVertexShader, ShadowPixelShader, SceneInput.Mesh, 0, 1);
        _overlayPipeline = CreateScenePipeline(_swapRenderPass, OutputVertexSource, OverlayPixelShader, SceneInput.None, 1, 1);
    }

    /// <summary>장면 그림의 크기나 찍는 점 수가 바뀌면 다시 만든다.</summary>
    /// <param name="width">그릴 너비다.</param>
    /// <param name="height">그릴 높이다.</param>
    /// <param name="samples">한 픽셀에 찍는 점 수다. 1 또는 4다.</param>
    private void EnsureSceneTargets(int width, int height, int samples)
    {
        if (_sceneWidth == width && _sceneHeight == height && _samples == samples) return;
        WaitIdle();
        DestroySceneTargets();
        if (_samples != samples)
        {
            DestroyScenePipelines();
            _scenePass = CreateScenePass(samples);
            _meshPipeline = CreateScenePipeline(_scenePass, MeshVertexShader, MeshPixelShader, SceneInput.Mesh, 2, samples);
            _billboardPipeline = CreateScenePipeline(_scenePass, BillboardVertexShader, BillboardPixelShader, SceneInput.Billboard, 2, samples);
        }
        (_sceneWidth, _sceneHeight, _samples) = (width, height, samples);
        const VkImageUsageFlags Color = VkImageUsageFlags.ColorAttachment | VkImageUsageFlags.Sampled | VkImageUsageFlags.TransferSrc;
        _sceneColor = CreateTarget(width, height, ColorFormat, Color, 1, 1);
        _sceneMotion = CreateTarget(width, height, MotionFormat, Color, 1, 1);
        _sceneDepth = CreateTarget(width, height, DepthFormat, VkImageUsageFlags.DepthStencilAttachment | VkImageUsageFlags.Sampled, 1, samples);
        var views = stackalloc VkImageView[5];
        uint count = 3;
        (views[0], views[1], views[2]) = (_sceneColor.View, _sceneMotion.View, _sceneDepth.View);
        if (samples > 1)
        {
            _multiColor = CreateTarget(width, height, ColorFormat, VkImageUsageFlags.ColorAttachment, 1, samples);
            _multiMotion = CreateTarget(width, height, MotionFormat, VkImageUsageFlags.ColorAttachment, 1, samples);
            (views[0], views[1], views[3], views[4], count) = (_multiColor.View, _multiMotion.View, _sceneColor.View, _sceneMotion.View, 5);
        }
        _sceneFramebuffer = CreateSceneFramebuffer(_scenePass, views, count, width, height);
        WriteImage(_sceneColorSet, 0, _sceneColor.View, _sampler);
    }

    /// <summary>표면 그림을 올리고 번호를 돌려준다. 절반씩 줄인 단계도 만든다.</summary>
    /// <param name="rgba">RGBA 픽셀이다.</param>
    /// <param name="width">너비다.</param>
    /// <param name="height">높이다.</param>
    public int UploadTexture(byte[] rgba, int width, int height)
    {
        PrepareScene();
        if (_textures.Count >= MaxTextures) throw new InvalidOperationException("표면 그림이 너무 많다");
        int levels = 1 + BitOperations.Log2((uint)Math.Max(width, height));
        Target image = CreateTarget(width, height, ColorFormat, VkImageUsageFlags.TransferDst | VkImageUsageFlags.Sampled, levels, 1);
        var bytes = new List<byte>(rgba.Length * 4 / 3);
        var regions = new VkBufferImageCopy[levels];
        byte[] pixels = rgba;
        // 한 점이 될 때까지 네 점씩 평균한다
        for (int level = 0; level < levels; level++)
        {
            regions[level] = CopyRegion((ulong)bytes.Count, width, height, level);
            bytes.AddRange(pixels);
            (pixels, width, height) = Halve(pixels, width, height);
        }
        var staging = new MappedBuffer();
        EnsureBuffer(staging, (ulong)bytes.Count, VkBufferUsageFlags.TransferSrc);
        CollectionsMarshal.AsSpan(bytes).CopyTo(new Span<byte>(staging.Data, bytes.Count));
        OneTime(commands =>
        {
            SceneBarrier(commands, image.Image, VkImageLayout.Undefined, VkImageLayout.TransferDstOptimal, levels);
            fixed (VkBufferImageCopy* first = regions) _deviceApi.vkCmdCopyBufferToImage(commands, staging.Buffer, image.Image, VkImageLayout.TransferDstOptimal, (uint)levels, first);
            SceneBarrier(commands, image.Image, VkImageLayout.TransferDstOptimal, SampledLayout, levels);
        });
        DestroyBuffer(staging);
        VkDescriptorSet set = AllocateSet(_descriptorSetLayout);
        WriteImage(set, 0, image.View, _repeatSampler);
        _textures.Add((image, set));
        return _textures.Count - 1;
    }

    /// <summary>메시를 올리고 번호를 돌려준다.</summary>
    /// <param name="mesh">올릴 메시다.</param>
    /// <param name="texture"><see cref="UploadTexture"/>가 돌려준 번호다.</param>
    /// <param name="skin">뼈 정보다. 움직이지 않는 메시는 비워 둔다.</param>
    /// <param name="replace">바꿔 넣을 기존 번호다. 음수면 새로 만든다.</param>
    public int UploadMesh(MeshData mesh, int texture, IReadOnlyList<SkinVertex>? skin = null, int replace = -1)
    {
        PrepareScene();
        if (replace >= 0) { WaitIdle(); RemoveMesh(replace); }
        int number = replace >= 0 ? replace : _freeMeshes.TryPop(out int free) ? free : _meshes.Count;
        if (number == _meshes.Count) _meshes.Add(null);
        if (mesh.Indices.Count == 0) return number;
        ulong vertexBytes = (ulong)mesh.Vertices.Count * VertexStride, total = vertexBytes + (ulong)mesh.Indices.Count * 4;
        var staging = new MappedBuffer();
        EnsureBuffer(staging, total, VkBufferUsageFlags.TransferSrc);
        var vertices = new Span<GpuVertex>(staging.Data, mesh.Vertices.Count);
        // 정점을 GPU 형식으로 줄여 담는다
        for (int i = 0; i < vertices.Length; i++)
        {
            MeshVertex from = mesh.Vertices[i];
            SkinVertex bones = skin is { Count: > 0 } ? skin[i] : default;
            vertices[i] = new GpuVertex
            {
                Position = from.Position, Texture = from.Texture, Normal = PackSigned(from.Normal), Color = PackUnsigned(new Vector4(from.Color, 1) * 255),
                Joints = PackUnsigned(bones.Joints), Weights = PackUnsigned(bones.Weights * 255),
            };
        }
        CollectionsMarshal.AsSpan(mesh.Indices).CopyTo(new Span<int>(staging.Data + vertexBytes, mesh.Indices.Count));
        (VkBuffer buffer, VkDeviceMemory memory) = CreateBuffer(total, VkBufferUsageFlags.TransferDst | VkBufferUsageFlags.VertexBuffer | VkBufferUsageFlags.IndexBuffer, VkMemoryPropertyFlags.DeviceLocal);
        OneTime(commands =>
        {
            var copy = new VkBufferCopy { size = total };
            _deviceApi.vkCmdCopyBuffer(commands, staging.Buffer, buffer, 1, &copy);
        });
        DestroyBuffer(staging);
        _meshes[number] = new GpuMesh { Buffer = buffer, Memory = memory, IndexOffset = vertexBytes, IndexCount = (uint)mesh.Indices.Count, Texture = texture };
        return number;
    }

    /// <summary>길이 1의 방향을 부호 있는 8비트 셋으로 줄인다.</summary>
    private static uint PackSigned(Vector3 value) => (byte)(sbyte)MathF.Round(Math.Clamp(value.X, -1, 1) * 127) | (uint)(byte)(sbyte)MathF.Round(Math.Clamp(value.Y, -1, 1) * 127) << 8 | (uint)(byte)(sbyte)MathF.Round(Math.Clamp(value.Z, -1, 1) * 127) << 16;

    /// <summary>0~255 값 넷을 8비트씩 담는다.</summary>
    private static uint PackUnsigned(Vector4 value) => (byte)Math.Clamp(value.X + 0.5f, 0, 255) | (uint)(byte)Math.Clamp(value.Y + 0.5f, 0, 255) << 8 | (uint)(byte)Math.Clamp(value.Z + 0.5f, 0, 255) << 16 | (uint)(byte)Math.Clamp(value.W + 0.5f, 0, 255) << 24;

    /// <summary>비어 있어 다시 쓸 수 있는 메시 번호다.</summary>
    private readonly Stack<int> _freeMeshes = new();

    /// <summary>메시를 돌려주고 그 번호를 다시 쓸 수 있게 한다.</summary>
    /// <param name="number">돌려줄 번호다.</param>
    public void ReleaseMesh(int number)
    {
        if (_disposed || number < 0 || number >= _meshes.Count || _meshes[number] is null) return;
        WaitIdle();
        RemoveMesh(number);
        _freeMeshes.Push(number);
    }

    /// <summary>메시 하나를 지운다. 번호는 비어 있게 된다.</summary>
    /// <param name="number">지울 번호다.</param>
    private void RemoveMesh(int number)
    {
        if (_meshes[number] is not { } mesh) return;
        _deviceApi.vkDestroyBuffer(mesh.Buffer);
        _deviceApi.vkFreeMemory(mesh.Memory);
        _meshes[number] = null;
    }

    /// <summary>3D 장면을 그리고 8비트 화면을 덮어 창에 내보낸다.</summary>
    /// <param name="frame">그릴 장면이다.</param>
    /// <param name="overlay">위에 덮을 8비트 화면이다.</param>
    /// <param name="output">창 안에서 그릴 사각형이다. 밖은 검게 채운다.</param>
    /// <param name="clientWidth">창 안쪽의 너비다.</param>
    /// <param name="clientHeight">창 안쪽의 높이다.</param>
    /// <param name="antiAlias">한 픽셀에 네 점을 찍어 가장자리를 부드럽게 할지다.</param>
    public void PresentScene(SceneFrame frame, in SceneOverlay overlay, ScreenRect output, int clientWidth, int clientHeight, bool antiAlias)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        int width = output.Right - output.Left, height = output.Bottom - output.Top;
        if (clientWidth <= 0 || clientHeight <= 0 || width <= 0 || height <= 0) return;
        PrepareScene();
        ResizeSwapChain(clientWidth, clientHeight);
        EnsureSceneTargets(width, height, antiAlias ? 4 : 1);
        EnsureOverlay(overlay.Width, overlay.Height);
        WaitIdle();
        FillBuffers(frame, overlay);
        uint imageIndex = AcquireImage(clientWidth, clientHeight);
        VkCommandBuffer commands = _commandBuffer;
        var begin = new VkCommandBufferBeginInfo { sType = VkStructureType.CommandBufferBeginInfo, flags = VkCommandBufferUsageFlags.OneTimeSubmit };
        Check(_deviceApi.vkResetCommandBuffer(commands, VkCommandBufferResetFlags.None), "장면 명령 초기화");
        Check(_deviceApi.vkBeginCommandBuffer(commands, &begin), "장면 명령 시작");
        UploadImages(commands, frame, overlay);

        VkDescriptorSet frameSet = _frameSet;
        _deviceApi.vkCmdBindDescriptorSets(commands, VkPipelineBindPoint.Graphics, _sceneLayout, 0, 1, &frameSet, 0, null);
        BeginScenePass(commands, _shadowPass, _shadowFramebuffer, ShadowSize, ShadowSize, 0);
        _deviceApi.vkCmdBindPipeline(commands, VkPipelineBindPoint.Graphics, _shadowPipeline);
        DrawMeshes(commands, frame, true);
        _deviceApi.vkCmdEndRenderPass(commands);

        BeginScenePass(commands, _scenePass, _sceneFramebuffer, width, height, 2);
        _deviceApi.vkCmdBindPipeline(commands, VkPipelineBindPoint.Graphics, _meshPipeline);
        DrawMeshes(commands, frame, false);
        if (frame.Billboards.Count > 0)
        {
            _deviceApi.vkCmdBindPipeline(commands, VkPipelineBindPoint.Graphics, _billboardPipeline);
            VkBuffer quads = _billboardBuffer.Buffer;
            ulong offset = 0;
            _deviceApi.vkCmdBindVertexBuffers(commands, 0, 1, &quads, &offset);
            _deviceApi.vkCmdDraw(commands, (uint)frame.Billboards.Count, 1, 0, 0);
        }
        _deviceApi.vkCmdEndRenderPass(commands);

        Transition(commands, _swapImages[imageIndex], ref _swapLayouts[imageIndex], VkImageLayout.ColorAttachmentOptimal,
            VkPipelineStageFlags.ColorAttachmentOutput, VkAccessFlags.None, VkPipelineStageFlags.ColorAttachmentOutput, VkAccessFlags.ColorAttachmentWrite);
        BeginScenePass(commands, _swapRenderPass, _swapFramebuffers[imageIndex], (int)_swapExtent.width, (int)_swapExtent.height, 1);
        _deviceApi.vkCmdBindPipeline(commands, VkPipelineBindPoint.Graphics, _overlayPipeline);
        VkDescriptorSet sceneSet = _sceneColorSet;
        _deviceApi.vkCmdBindDescriptorSets(commands, VkPipelineBindPoint.Graphics, _sceneLayout, 1, 1, &sceneSet, 0, null);
        float* push = stackalloc float[6];
        (push[0], push[1], push[2], push[3], push[4], push[5]) = (output.Left, output.Top, width, height, overlay.Width, overlay.Height);
        _deviceApi.vkCmdPushConstants(commands, _sceneLayout, VkShaderStageFlags.Fragment, 0, 24, push);
        _deviceApi.vkCmdDraw(commands, 3, 1, 0, 0);
        _deviceApi.vkCmdEndRenderPass(commands);
        string? capture = _capturePath;
        _capturePath = null;
        if (capture != null) RecordCapture(commands, imageIndex);
        Transition(commands, _swapImages[imageIndex], ref _swapLayouts[imageIndex], VkImageLayout.PresentSrcKHR,
            VkPipelineStageFlags.ColorAttachmentOutput | VkPipelineStageFlags.Transfer, VkAccessFlags.ColorAttachmentWrite | VkAccessFlags.TransferRead, VkPipelineStageFlags.BottomOfPipe, VkAccessFlags.None);
        Check(_deviceApi.vkEndCommandBuffer(commands), "장면 명령 끝");
        SubmitAndPresent(imageIndex);
        if (capture != null) SaveCapture(capture);
    }

    /// <summary>프레임 공통 자료, 물체, 뼈대, 그림 조각, 팔레트를 버퍼에 채운다.</summary>
    private void FillBuffers(SceneFrame frame, in SceneOverlay overlay)
    {
        // Vulkan은 화면 아래쪽이 +Y라 세로를 뒤집는다
        Matrix4x4 viewProjection = frame.View * frame.Projection * Matrix4x4.CreateScale(1, -1, 1);
        float radius = frame.ShadowRadius;
        Vector3 side = Vector3.Normalize(Vector3.Cross(frame.SunDirection, Vector3.UnitZ)), up = Vector3.Cross(side, frame.SunDirection);
        // 그림자 지도의 점 간격에 맞춰 가운데를 옮겨, 카메라가 움직일 때 그림자가 떨리지 않게 한다
        float step = radius * 2 / ShadowSize;
        Vector3 center = side * (MathF.Floor(Vector3.Dot(frame.Focus, side) / step) * step) + up * (MathF.Floor(Vector3.Dot(frame.Focus, up) / step) * step) + frame.SunDirection * Vector3.Dot(frame.Focus, frame.SunDirection);
        var uniform = new SceneUniform
        {
            ViewProjection = viewProjection,
            PreviousViewProjection = _previousViewProjection == default ? viewProjection : _previousViewProjection,
            Shadow = Matrix4x4.CreateLookAt(center - frame.SunDirection * 60, center, up) * Matrix4x4.CreateOrthographic(radius * 2, radius * 2, 1, 120),
            Camera = new Vector4(frame.CameraPosition, frame.Time),
            Sun = new Vector4(frame.SunDirection, frame.Flash),
            Fog = new Vector4(0.40f, 0.39f, 0.48f, frame.Fog.Start),
            Parameters = new Vector4(frame.Fog.End, 1f / ShadowSize, overlay.Key, overlay.Key),
        };
        _previousViewProjection = viewProjection;
        *(SceneUniform*)_uniforms.Data = uniform;
        var palette = (Vector4*)_paletteBuffer.Data;
        // 팔레트 256색을 0~1 값으로 바꾼다
        for (int i = 0; i < 256; i++) palette[i] = new Vector4(overlay.Palette[i] & 255, overlay.Palette[i] >> 8 & 255, overlay.Palette[i] >> 16 & 255, 255) / 255;
        int count = frame.Draws.Count;
        if (_drawOrder.Length < count) _drawOrder = new int[Math.Max(count, 1024)];
        // 같은 메시끼리 모이도록 번호를 정렬한다
        for (int i = 0; i < count; i++) _drawOrder[i] = i;
        Array.Sort(_drawOrder, 0, count, Comparer<int>.Create((a, b) => frame.Draws[a].Mesh != frame.Draws[b].Mesh ? frame.Draws[a].Mesh - frame.Draws[b].Mesh : a - b));
        EnsureBuffer(_drawBuffer, (ulong)count * (ulong)sizeof(SceneDraw), VkBufferUsageFlags.StorageBuffer);
        EnsureBuffer(_boneBuffer, (ulong)frame.Bones.Count * 64, VkBufferUsageFlags.StorageBuffer);
        EnsureBuffer(_billboardBuffer, (ulong)frame.Billboards.Count * (ulong)sizeof(BillboardVertex), VkBufferUsageFlags.VertexBuffer);
        var draws = (SceneDraw*)_drawBuffer.Data;
        // 정렬한 순서대로 옮긴다
        for (int i = 0; i < count; i++) draws[i] = frame.Draws[_drawOrder[i]];
        CollectionsMarshal.AsSpan(frame.Bones).CopyTo(new Span<Matrix4x4>(_boneBuffer.Data, frame.Bones.Count));
        CollectionsMarshal.AsSpan(frame.Billboards).CopyTo(new Span<BillboardVertex>(_billboardBuffer.Data, frame.Billboards.Count));
        WriteBuffer(0, _uniforms, VkDescriptorType.UniformBuffer);
        WriteBuffer(1, _drawBuffer, VkDescriptorType.StorageBuffer);
        WriteBuffer(2, _boneBuffer, VkDescriptorType.StorageBuffer);
        WriteBuffer(4, _paletteBuffer, VkDescriptorType.UniformBuffer);
    }

    /// <summary>그림판과 8비트 화면을 GPU 그림으로 옮기는 명령을 적는다.</summary>
    private void UploadImages(VkCommandBuffer commands, SceneFrame frame, in SceneOverlay overlay)
    {
        int atlasBytes = frame.AtlasRows * SceneFrame.AtlasSize, overlayBytes = overlay.Width * overlay.Height;
        frame.Atlas.AsSpan(0, atlasBytes).CopyTo(new Span<byte>(_imageBuffer.Data, atlasBytes));
        // 줄 간격이 다를 수 있어 한 줄씩 옮긴다
        for (int y = 0; y < overlay.Height; y++) overlay.Pixels.AsSpan(y * overlay.Pitch, overlay.Width).CopyTo(new Span<byte>(_imageBuffer.Data + SceneFrame.AtlasSize * SceneFrame.AtlasSize + y * overlay.Width, overlay.Width));
        if (atlasBytes > 0) Copy(_atlasImage.Image, 0, SceneFrame.AtlasSize, frame.AtlasRows);
        Copy(_overlayImage.Image, SceneFrame.AtlasSize * SceneFrame.AtlasSize, overlay.Width, overlay.Height);

        // 그림 하나의 윗부분을 새 내용으로 바꾼다
        void Copy(VkImage image, ulong from, int width, int height)
        {
            SceneBarrier(commands, image, SampledLayout, VkImageLayout.TransferDstOptimal, 1);
            VkBufferImageCopy region = CopyRegion(from, width, height, 0);
            _deviceApi.vkCmdCopyBufferToImage(commands, _imageBuffer.Buffer, image, VkImageLayout.TransferDstOptimal, 1, &region);
            SceneBarrier(commands, image, VkImageLayout.TransferDstOptimal, SampledLayout, 1);
        }
    }

    /// <summary>8비트 화면의 크기가 바뀌면 그림과 올리는 버퍼를 다시 만든다.</summary>
    private void EnsureOverlay(int width, int height)
    {
        EnsureBuffer(_imageBuffer, (ulong)(SceneFrame.AtlasSize * SceneFrame.AtlasSize + width * height), VkBufferUsageFlags.TransferSrc);
        if (_overlayWidth == width && _overlayHeight == height) return;
        WaitIdle();
        DestroyTarget(ref _overlayImage);
        (_overlayWidth, _overlayHeight) = (width, height);
        _overlayImage = CreateTarget(width, height, VkFormat.R8Uint, VkImageUsageFlags.TransferDst | VkImageUsageFlags.Sampled, 1, 1);
        OneTime(commands => SceneBarrier(commands, _overlayImage.Image, VkImageLayout.Undefined, SampledLayout, 1));
        WriteImage(_frameSet, 6, _overlayImage.View, _pointSampler);
    }

    /// <summary>같은 메시가 이어진 구간마다 한 번씩 그린다.</summary>
    /// <param name="commands">적을 명령이다.</param>
    /// <param name="frame">그릴 장면이다.</param>
    /// <param name="shadow">그림자 지도용인지다. 그림자가 없는 물체를 건너뛴다.</param>
    private void DrawMeshes(VkCommandBuffer commands, SceneFrame frame, bool shadow)
    {
        // 정렬한 순서에서 같은 메시가 끝나는 곳까지 묶는다
        for (int start = 0, end; start < frame.Draws.Count; start = end)
        {
            SceneDraw first = frame.Draws[_drawOrder[start]];
            bool skip = shadow && (first.Flags & (SceneDrawFlags.NoShadow | SceneDrawFlags.Ghost)) != 0;
            // 그리는 방식이 다르면 그림자에서 따로 묶는다
            for (end = start + 1; end < frame.Draws.Count; end++)
            {
                SceneDraw next = frame.Draws[_drawOrder[end]];
                if (next.Mesh != first.Mesh || (shadow && ((next.Flags ^ first.Flags) & (SceneDrawFlags.NoShadow | SceneDrawFlags.Ghost)) != 0)) break;
            }
            if (skip || first.Mesh < 0 || _meshes[first.Mesh] is not { } mesh) continue;
            if (!shadow)
            {
                VkDescriptorSet set = _textures[mesh.Texture].Set;
                _deviceApi.vkCmdBindDescriptorSets(commands, VkPipelineBindPoint.Graphics, _sceneLayout, 1, 1, &set, 0, null);
            }
            VkBuffer buffer = mesh.Buffer;
            ulong offset = 0;
            _deviceApi.vkCmdBindVertexBuffers(commands, 0, 1, &buffer, &offset);
            _deviceApi.vkCmdBindIndexBuffer(commands, mesh.Buffer, mesh.IndexOffset, VkIndexType.Uint32);
            _deviceApi.vkCmdDrawIndexed(commands, mesh.IndexCount, (uint)(end - start), 0, 0, (uint)start);
        }
    }

    /// <summary>장면 자원을 모두 돌려준다. 장치를 없애기 직전에 부른다.</summary>
    private void DestroyScene()
    {
        // 메시를 하나씩 지운다
        for (int i = 0; i < _meshes.Count; i++) RemoveMesh(i);
        // 표면 그림을 하나씩 지운다
        foreach (var (image, _) in _textures) { Target target = image; DestroyTarget(ref target); }
        DestroySceneTargets();
        DestroyScenePipelines();
        if (!_shadowFramebuffer.IsNull) _deviceApi.vkDestroyFramebuffer(_shadowFramebuffer);
        DestroyTarget(ref _shadowMap); DestroyTarget(ref _atlasImage); DestroyTarget(ref _overlayImage);
        // 프레임마다 쓰던 버퍼를 지운다
        foreach (MappedBuffer buffer in new[] { _uniforms, _paletteBuffer, _drawBuffer, _boneBuffer, _billboardBuffer, _imageBuffer, _captureBuffer }) DestroyBuffer(buffer);
        if (!_shadowPipeline.IsNull) _deviceApi.vkDestroyPipeline(_shadowPipeline);
        if (!_overlayPipeline.IsNull) _deviceApi.vkDestroyPipeline(_overlayPipeline);
        if (!_shadowPass.IsNull) _deviceApi.vkDestroyRenderPass(_shadowPass);
        if (!_sceneLayout.IsNull) _deviceApi.vkDestroyPipelineLayout(_sceneLayout);
        if (!_scenePool.IsNull) _deviceApi.vkDestroyDescriptorPool(_scenePool);
        if (!_frameLayout.IsNull) _deviceApi.vkDestroyDescriptorSetLayout(_frameLayout);
        // 읽는 방식 셋을 지운다
        foreach (VkSampler sampler in new[] { _repeatSampler, _shadowSampler, _pointSampler }) if (!sampler.IsNull) _deviceApi.vkDestroySampler(sampler);
    }
}
