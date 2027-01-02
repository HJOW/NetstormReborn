using System.Runtime.InteropServices;
using Netstorm.Client.Host;
using Vortice.Direct3D;
using Vortice.Direct3D12;
using Vortice.DXGI;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 DlssUpscalerTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>DLSS의 확대 방식 선택과, 창 없이 실제 GPU에서 확대한 결과를 확인한다.</summary>
/// <remarks>
/// DLSS 파일이 없거나 GPU·드라이버·운영체제가 지원하지 않으면 실패가 아니라 이유를 적고 건너뛴다(사용자 지시).
/// 지원한다고 답한 장치에서 만들기나 실행이 실패하면 실제 결함이므로 실패로 남긴다. 2027-01-02 DN-DLSS-2(2.527)에서 추가했다.
/// </remarks>
public sealed unsafe class DlssUpscalerTests
{
    /// <summary>시험이 사용자 폴더를 건드리지 않게 SDK가 쓸 폴더를 시험 출력 아래로 정한다. SDK가 처음 받은 폴더를 계속 쓰므로 시험마다 바꾸지 않는다.</summary>
    static DlssUpscalerTests() => DlssUpscaler.DataFolder = Path.Combine(AppContext.BaseDirectory, "dlss-data");

    /// <summary>세 출력 해상도가 각 배율에 맞는 확대 방식을 쓴다.</summary>
    [Theory]
    [InlineData(1920, 2)]
    [InlineData(2560, 0)]
    [InlineData(3840, 3)]
    public void QualityFollowsRatio(int outputWidth, int quality) => Assert.Equal(quality, DlssUpscaler.QualityFor(1280, outputWidth));

    /// <summary>멈춘 그림을 확대한 결과가 실제 고해상도 그림에 가깝고, 지터 부호를 반대로 준 결과보다 정확하다.</summary>
    /// <param name="width">출력 폭이다.</param><param name="height">출력 높이다.</param>
    [Theory]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void StillPictureUsesJitter(int width, int height)
    {
        using Dx12 gpu = Dx12.OpenOrSkip();
        double right = gpu.Upscale(width, height, jitterSign: 1, motionSign: 1, speed: 0), wrong = gpu.Upscale(width, height, jitterSign: -1, motionSign: 1, speed: 0);
        TestContext.Current.SendDiagnosticMessage($"DLSS 지터 {width}x{height}: 맞음 {right:f3}, 반대 {wrong:f3}");
        Assert.True(right < wrong * 0.9 && right < 30, $"맞는 지터의 오차 {right:f3}, 반대 지터의 오차 {wrong:f3}");
    }

    /// <summary>옆으로 움직이는 그림은 현재 위치에서 이전 위치로 가는 이동을 줄 때 가장 정확하다.</summary>
    [Fact]
    public void MovingPictureUsesMotion()
    {
        using Dx12 gpu = Dx12.OpenOrSkip();
        double right = gpu.Upscale(1280, 720, jitterSign: 1, motionSign: 1, speed: 3), wrong = gpu.Upscale(1280, 720, jitterSign: 1, motionSign: -1, speed: 3);
        TestContext.Current.SendDiagnosticMessage($"DLSS 이동: 맞음 {right:f3}, 반대 {wrong:f3}");
        Assert.True(right < wrong * 0.9, $"맞는 이동의 오차 {right:f3}, 반대 이동의 오차 {wrong:f3}");
    }

    /// <summary>DLSS를 모두 해제한 뒤에도 지원 여부를 다시 물을 수 있고 새 장치에서 다시 만들 수 있다.</summary>
    /// <remarks>게임이 장치를 잃고 다시 만드는 순서다. SDK는 이때 "구현되지 않음"을 돌려준다.</remarks>
    [Fact]
    public void SurvivesDeviceRecreation()
    {
        // 장치 두 개를 차례로 만들고 해제한다.
        for (int round = 0; round < 2; round++)
        {
            using Dx12 gpu = Dx12.OpenOrSkip();
            Assert.True(gpu.Upscale(1280, 720, jitterSign: 1, motionSign: 1, speed: 0) < 30);
        }
        using (Dx12 again = Dx12.OpenOrSkip()) Assert.Equal("", again.Requirement);
    }

    /// <summary>Vulkan에서 필요한 확장을 물을 수 있다. 장치를 만들기 전에 답하므로 이름만 본다.</summary>
    [Fact]
    public void VulkanExtensionsAreNamed()
    {
        using Dx12 gpu = Dx12.OpenOrSkip();
        IReadOnlyList<string> names = DlssUpscaler.VulkanExtensions();
        TestContext.Current.SendDiagnosticMessage("DLSS 인스턴스 확장: " + string.Join(' ', names));
        Assert.All(names, name => Assert.StartsWith("VK_", name));
    }

    /// <summary>창 없이 DLSS를 돌리는 DirectX 12 장치다.</summary>
    private sealed class Dx12 : IDisposable
    {
        /// <summary>확대 전 크기다.</summary>
        private const int Width = 640, Height = 360;
        /// <summary>누적에 쓰는 화면 수다.</summary>
        private const int Frames = 40;

        /// <summary>장치와 명령 개체다.</summary>
        private readonly ID3D12Device _device;
        private readonly ID3D12CommandQueue _queue;
        private readonly ID3D12CommandAllocator _allocator;
        private readonly ID3D12GraphicsCommandList _commands;
        private readonly ID3D12Fence _fence;
        private ulong _fenceValue;

        /// <summary>장치를 연 시점의 지원 여부다. 비어 있으면 지원한다.</summary>
        public string Requirement { get; }

        /// <summary>고른 어댑터에 장치를 만든다.</summary>
        private Dx12(IDXGIAdapter1 adapter)
        {
            Requirement = DlssUpscaler.RequirementDx12(adapter.NativePointer);
            _device = D3D12.D3D12CreateDevice<ID3D12Device>(adapter, FeatureLevel.Level_11_0);
            _queue = _device.CreateCommandQueue(CommandListType.Direct); _allocator = _device.CreateCommandAllocator(CommandListType.Direct);
            _commands = _device.CreateCommandList<ID3D12GraphicsCommandList>(CommandListType.Direct, _allocator, null); _commands.Close();
            _fence = _device.CreateFence(0);
        }

        /// <summary>DLSS를 지원하는 첫 어댑터를 연다. 없으면 어댑터마다의 이유를 적고 시험을 건너뛴다.</summary>
        public static Dx12 OpenOrSkip()
        {
            Assert.SkipUnless(OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.X64, "DLSS는 Windows x64에서만 지원한다");
            Assert.SkipUnless(DlssUpscaler.FilesInstalled, "DLSS 파일이 없는 빌드다");
            var reasons = new List<string>();
            try
            {
                using IDXGIFactory1 factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
                // 모든 어댑터에 물어 지원하는 것을 찾는다.
                for (uint index = 0; factory.EnumAdapters1(index, out IDXGIAdapter1? adapter).Success && adapter is not null; index++)
                    using (adapter)
                    {
                        string reason = DlssUpscaler.RequirementDx12(adapter.NativePointer);
                        if (reason.Length == 0) return new Dx12(adapter);
                        reasons.Add($"{adapter.Description1.Description}: {reason}");
                    }
            }
            catch (Exception error) when (error is SharpGen.Runtime.SharpGenException or DllNotFoundException or EntryPointNotFoundException) { reasons.Add(error.Message); }
            Assert.Skip("DLSS를 지원하는 GPU가 없다: " + string.Join("; ", reasons));
            return null!;
        }

        /// <summary>시험 그림을 여러 화면 확대하고 마지막 결과와 고해상도 정답의 평균 오차를 구한다.</summary>
        /// <param name="outputWidth">출력 폭이다.</param><param name="outputHeight">출력 높이다.</param>
        /// <param name="jitterSign">1이면 알린 지터대로, -1이면 반대로 그림을 옮긴다.</param><param name="motionSign">1이면 올바른 이동, -1이면 반대 이동을 준다.</param>
        /// <param name="speed">화면마다 오른쪽으로 움직이는 픽셀이다.</param>
        /// <returns>픽셀당 평균 절대 오차(0~255)다.</returns>
        public double Upscale(int outputWidth, int outputHeight, int jitterSign, int motionSign, int speed)
        {
            Begin();
            using DlssUpscaler? upscaler = DlssUpscaler.CreateDx12(_device.NativePointer, _commands.NativePointer, (Width, Height, outputWidth, outputHeight), out string reason);
            Submit();
            Assert.True(upscaler is not null, reason);
            using ID3D12Resource color = Texture(Format.R8G8B8A8_UNorm, Width, Height, ResourceFlags.None), depth = Texture(Format.R32_Float, Width, Height, ResourceFlags.None),
                motion = Texture(Format.R16G16_Float, Width, Height, ResourceFlags.None), output = Texture(Format.R8G8B8A8_UNorm, outputWidth, outputHeight, ResourceFlags.AllowUnorderedAccess);
            uint pitch = Width * 4 + 255 & ~255u, outputPitch = (uint)outputWidth * 4 + 255 & ~255u; ulong size = pitch * (ulong)Height;
            using ID3D12Resource upload = _device.CreateCommittedResource(HeapType.Upload, HeapFlags.None, ResourceDescription.Buffer(size * 3), ResourceStates.GenericRead);
            using ID3D12Resource read = _device.CreateCommittedResource(HeapType.Readback, HeapFlags.None, ResourceDescription.Buffer(outputPitch * (ulong)outputHeight), ResourceStates.CopyDest);
            ID3D12Resource[] inputs = [color, depth, motion]; Format[] formats = [Format.R8G8B8A8_UNorm, Format.R32_Float, Format.R16G16_Float];
            uint movement = BitConverter.HalfToUInt16Bits((Half)(-speed * motionSign));
            // 화면마다 지터만큼 옮긴 그림을 만들어 누적한다.
            for (int frame = 0; frame < Frames; frame++)
            {
                upscaler.NextJitter(); (float x, float y) = upscaler.Jitter; double shift = frame * speed;
                byte* mapped = upload.Map<byte>(0); nint at = (nint)mapped;
                Parallel.For(0, Height, row =>
                {
                    uint* colors = (uint*)(at + row * (nint)pitch), motions = (uint*)(at + (nint)(size * 2) + row * (nint)pitch); float* depths = (float*)(at + (nint)size + row * (nint)pitch);
                    // 한 행의 색, 깊이, 이동을 적는다.
                    for (int column = 0; column < Width; column++)
                    {
                        colors[column] = Gray(Picture(column + 0.5 - x * jitterSign - shift, row + 0.5 - y * jitterSign)); depths[column] = 0.75f; motions[column] = movement;
                    }
                });
                upload.Unmap(0);
                Begin();
                // 입력 세 장을 올린다.
                for (int index = 0; index < inputs.Length; index++)
                {
                    if (frame > 0) Move(inputs[index], ResourceStates.NonPixelShaderResource, ResourceStates.CopyDest);
                    _commands.CopyTextureRegion(new TextureCopyLocation(inputs[index], 0), 0, 0, 0, new TextureCopyLocation(upload,
                        new PlacedSubresourceFootPrint { Offset = size * (ulong)index, Footprint = new SubresourceFootPrint(formats[index], Width, Height, 1, pitch) }));
                    Move(inputs[index], ResourceStates.CopyDest, ResourceStates.NonPixelShaderResource);
                }
                string failure = upscaler.Dispatch(_commands.NativePointer, new TemporalFrame(new(color.NativePointer), new(depth.NativePointer), new(motion.NativePointer), default, new(output.NativePointer), 16, frame == 0));
                Assert.Equal("", failure);
                if (frame == Frames - 1)
                {
                    Move(output, ResourceStates.UnorderedAccess, ResourceStates.CopySource);
                    _commands.CopyTextureRegion(new TextureCopyLocation(read, new PlacedSubresourceFootPrint { Footprint = new SubresourceFootPrint(Format.R8G8B8A8_UNorm, (uint)outputWidth, (uint)outputHeight, 1, outputPitch) }),
                        0, 0, 0, new TextureCopyLocation(output, 0));
                }
                Submit();
            }
            byte* result = read.Map<byte>(0); double error = 0, last = (Frames - 1) * speed, scaleX = (double)Width / outputWidth, scaleY = (double)Height / outputHeight; int count = 0;
            // 가장자리를 뺀 안쪽에서 정답과의 차이를 모은다.
            for (int row = outputHeight / 8; row < outputHeight * 7 / 8; row++)
                for (int column = outputWidth / 4; column < outputWidth * 3 / 4; column++, count++)
                    error += Math.Abs(result[row * (long)outputPitch + column * 4] - Picture((column + 0.5) * scaleX - last, (row + 0.5) * scaleY) * 255);
            read.Unmap(0);
            return error / count;
        }

        /// <summary>원본 픽셀 좌표의 밝기다. 원본의 표본 간격으로는 겨우 보이는 가는 무늬와 글자 같은 모서리를 섞는다.</summary>
        private static double Picture(double x, double y)
        {
            double wave = 0.5 + 0.35 * Math.Sin(x * 2.1 + y * 0.6) * Math.Cos(y * 1.9 - x * 0.4);
            double cell = Math.Floor(x / 7.3) + Math.Floor(y / 5.7);
            return (long)cell % 3 == 0 ? 1 - wave * 0.8 : wave;
        }

        /// <summary>밝기를 불투명한 회색 화소로 바꾼다.</summary>
        private static uint Gray(double value) => (uint)Math.Clamp((int)(value * 255 + 0.5), 0, 255) * 0x010101u | 0xff000000u;

        /// <summary>기본 메모리에 텍스처 한 장을 만든다.</summary>
        private ID3D12Resource Texture(Format format, int width, int height, ResourceFlags flags) => _device.CreateCommittedResource(HeapType.Default, HeapFlags.None,
            ResourceDescription.Texture2D(format, (uint)width, (uint)height, 1, 1, flags: flags), flags == ResourceFlags.None ? ResourceStates.CopyDest : ResourceStates.UnorderedAccess);

        /// <summary>자원 상태를 바꾼다.</summary>
        private void Move(ID3D12Resource resource, ResourceStates from, ResourceStates to) => _commands.ResourceBarrier(ResourceBarrier.BarrierTransition(resource, from, to));

        /// <summary>명령 기록을 시작한다.</summary>
        private void Begin() { _allocator.Reset(); _commands.Reset(_allocator, null); }

        /// <summary>기록한 명령을 제출하고 끝나기를 기다린다.</summary>
        private void Submit()
        {
            _commands.Close(); _queue.ExecuteCommandLists(new ID3D12CommandList[] { _commands }); _queue.Signal(_fence, ++_fenceValue);
            using var done = new AutoResetEvent(false); _fence.SetEventOnCompletion(_fenceValue, done);
            Assert.True(done.WaitOne(TimeSpan.FromSeconds(30)), "GPU가 응답하지 않는다");
        }

        /// <summary>장치를 해제한다.</summary>
        public void Dispose() { _fence.Dispose(); _commands.Dispose(); _allocator.Dispose(); _queue.Dispose(); _device.Dispose(); }
    }
}
