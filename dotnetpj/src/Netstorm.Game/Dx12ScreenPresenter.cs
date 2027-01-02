using System.Reflection;
using System.Runtime.InteropServices;
using SharpGen.Runtime;
using Vortice.D3DCompiler;
using Vortice.Direct3D;
using Vortice.Direct3D12;
using Vortice.DXGI;
using Vortice.Mathematics;
using Vortice;
using Netstorm.Client.Display;

// DirectX 12 장치·스왑체인·8비트 화면 업로드·FSR 1.0/AA 출력 경로다.
namespace Netstorm.Client.Host;

/// <summary>
/// Windows 10/11에서 8비트 논리 화면을 DirectX 12 스왑체인에 직접 전송하고 출력한다.
/// 사용법: <see cref="Create"/>로 창 소유 시점에 만들고, 매 프레임 <see cref="Present"/>에 RGBA 픽셀과 출력 사각형을 넘긴다.
/// 2026-12-22 DN-GFX-2에서 MonoGame OpenGL 최종 출력과 OpenGlFsrPresenter를 대체하는 제품 경로로 추가했다.
/// </summary>
public sealed unsafe partial class Dx12ScreenPresenter : IDisposable
{
    /// <summary>백버퍼와 중간 텍스처의 공통 픽셀 형식이다.</summary>
    private const Format ColorFormat = Format.R8G8B8A8_UNorm;
    /// <summary>소스 행 간격 정렬 단위다. D3D12 텍스처 업로드 행 간격은 256바이트 배수여야 한다.</summary>
    private const int TexturePitchAlignment = 256;
    /// <summary>백버퍼 수다. DXGI flip 모델의 최소 두 장을 쓴다.</summary>
    private const uint BufferCount = 2;
    /// <summary>셰이더 기본 컴포넌트 매핑이다. D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING(0x1688).</summary>
    private const uint DefaultComponentMapping = 0x1688;
    /// <summary>프레임당 한 슬롯씩 쓰는 RTV 디스크립터 수다. 백버퍼2·AA·FSR 확대·최종 출력.</summary>
    private const int RenderTargetSlots = 6;

    /// <summary>SDL 창에서 얻은 Windows HWND다. 스왑체인을 이 창에 묶는다.</summary>
    private readonly nint _windowHandle;
    /// <summary>DXGI 공장이다. 스왑체인 생성·리사이즈에 쓴다.</summary>
    private IDXGIFactory2 _factory = null!;
    /// <summary>선택한 어댑터다. 장치 생성과 함께 유지한다.</summary>
    private IDXGIAdapter1? _adapter;
    /// <summary>DirectX 12 장치다.</summary>
    private ID3D12Device _device = null!;
    /// <summary>출력 명령을 제출하는 직접 명령 큐다.</summary>
    private ID3D12CommandQueue _queue = null!;
    /// <summary>현재 HWND 스왑체인이다.</summary>
    private IDXGISwapChain3 _swapChain = null!;
    /// <summary>한 프레임 기록용 명령 할당자다.</summary>
    private ID3D12CommandAllocator _allocator = null!;
    /// <summary>한 프레임 기록용 그래픽 명령 목록이다.</summary>
    private ID3D12GraphicsCommandList _commandList = null!;
    /// <summary>루트 서명이다. SRV 테이블 t0·상수 b0·정적 선형 클램프 샘플러 s0를 쓴다.</summary>
    private ID3D12RootSignature _rootSignature = null!;
    /// <summary>화면/AA/EASU/RCAS/출력용 파이프라인 상태다.</summary>
    private ID3D12PipelineState _outputPipeline = null!, _aaPipeline = null!, _easuPipeline = null!, _rcasPipeline = null!;
    /// <summary>RTV 디스크립터 힙이다. 앞 두 칸은 백버퍼, 뒤 세 칸은 중간 출력이다.</summary>
    private ID3D12DescriptorHeap _rtvHeap = null!;
    /// <summary>SRV 디스크립터 힙이다. 셰이더에서 읽는 네 텍스처를 둔다.</summary>
    private ID3D12DescriptorHeap _srvHeap = null!;
    /// <summary>RTV/SRV 디스크립터 하나의 바이트 간격이다.</summary>
    private uint _rtvIncrement, _srvIncrement;
    /// <summary>백버퍼별 RTV CPU 핸들이다.</summary>
    private CpuDescriptorHandle[] _backBufferRtv = null!;
    /// <summary>중간 텍스처별 RTV CPU 핸들이다. 인덱스는 2=AA,3=EASU,4=최종.</summary>
    private readonly CpuDescriptorHandle[] _targetRtv = new CpuDescriptorHandle[RenderTargetSlots];
    /// <summary>SRV 힙의 CPU 쪽 시작 핸들이다.</summary>
    private CpuDescriptorHandle _srvCpuStart;
    /// <summary>SRV 힙의 GPU 쪽 시작 핸들이다.</summary>
    private GpuDescriptorHandle _srvGpuStart;

    /// <summary>현재 스왑체인 백버퍼 폭이다.</summary>
    private int _bufferWidth;
    /// <summary>현재 스왑체인 백버퍼 높이다.</summary>
    private int _bufferHeight;
    /// <summary>마지막으로 만든 논리 원본 텍스처 폭이다.</summary>
    private int _sourceWidth;
    /// <summary>마지막으로 만든 논리 원본 텍스처 높이다.</summary>
    private int _sourceHeight;
    /// <summary>마지막으로 만든 확대/최종 텍스처 폭이다.</summary>
    private int _destWidth;
    /// <summary>마지막으로 만든 확대/최종 텍스처 높이다.</summary>
    private int _destHeight;
    /// <summary>원본 CPU→GPU 업로드 텍스처다.</summary>
    private ID3D12Resource? _sourceTexture;
    /// <summary>원본 업로드용 선형 버퍼다.</summary>
    private ID3D12Resource? _uploadBuffer;
    /// <summary>업로드 버퍼의 행 간격이다.</summary>
    private uint _uploadRowPitch;
    /// <summary>AA 결과 텍스처다.</summary>
    private ID3D12Resource? _smoothedTexture;
    /// <summary>EASU 확대 결과 텍스처다.</summary>
    private ID3D12Resource? _scaledTexture;
    /// <summary>RCAS 최종 결과 텍스처다.</summary>
    private ID3D12Resource? _finalTexture;
    /// <summary>자원 상태 추적 값이다. 잘못된 배리어 전환을 막는다.</summary>
    private ResourceStates _sourceState = ResourceStates.CopyDest, _smoothedState = ResourceStates.Common,
        _scaledState = ResourceStates.Common, _finalState = ResourceStates.Common;
    /// <summary>스왑체인 백버퍼의 현재 자원 상태 추적 값이다.</summary>
    private ResourceStates _backBufferState = ResourceStates.Present;
    /// <summary>제출 완료 확인용 펜스다.</summary>
    private ID3D12Fence _fence = null!;
    /// <summary>현재 마지막으로 제출한 펜스 값이다.</summary>
    private ulong _fenceValue;
    /// <summary>펜스 완료 대기 이벤트다.</summary>
    private readonly AutoResetEvent _fenceEvent = new(false);
    /// <summary>해제 여부다.</summary>
    private bool _disposed;

    /// <summary>창을 만들지 않고 이 PC에서 DirectX 12 장치를 만들 수 있는지 확인한다.</summary>
    /// <returns>Windows이고 기능 수준 11.0 장치를 만들 수 있으면 참이다.</returns>
    /// <remarks>2026-12-22 DN-GFX-7에서 옵션 메뉴의 지원 판정용으로 추가했다.</remarks>
    public static bool IsSupported()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            bool created = D3D12.D3D12CreateDevice(null, FeatureLevel.Level_11_0, out ID3D12Device? device).Success && device is not null;
            device?.Dispose();
            return created;
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or SharpGen.Runtime.SharpGenException) { return false; }
    }

    /// <summary>장치·스왑체인·셰이더를 준비한다. 실패 이유를 문자열로 돌려주고 실패 시 부분 자원을 정리한다.</summary>
    /// <param name="windowHandle">SDL 창의 실제 Windows HWND다.</param>
    /// <param name="reason">성공하면 빈 문자열, 실패하면 원인이다.</param>
    /// <returns>준비된 출력 장치, 실패하면 null이다.</returns>
    public static Dx12ScreenPresenter? Create(nint windowHandle, out string reason)
    {
        reason = "";
        if (!OperatingSystem.IsWindows()) { reason = "DirectX 12 출력은 Windows 전용이다"; return null; }
        if (windowHandle == 0) { reason = "SDL 창 HWND가 없다"; return null; }
        Dx12ScreenPresenter? presenter = null;
        try
        {
            // 생성 중 실패한 COM 자원을 모두 정리하도록 먼저 인스턴스를 만들고 초기화한다.
            presenter = new Dx12ScreenPresenter(windowHandle);
            presenter.Initialize();
            return presenter;
        }
        catch (Exception error) when (error is SharpGenException or InvalidOperationException or DllNotFoundException or EntryPointNotFoundException or NotSupportedException)
        {
            reason = error.Message;
            // 진단 환경 변수에서만 실패 호출 위치를 표준 오류에 남긴다. 2026-12-22 DN-GFX-2
            if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1") Console.Error.WriteLine(error);
            presenter?.Dispose();
            return null;
        }
    }

    /// <summary>창 핸들과 디스크립터 간격을 보관한다. 실제 COM 생성은 Initialize에서 한다.</summary>
    private Dx12ScreenPresenter(nint windowHandle)
    {
        _windowHandle = windowHandle;
    }

    /// <summary>어댑터·장치·큐·스왑체인·셰이더·파이프라인·디스크립터 힙을 순서대로 만든다.</summary>
    private void Initialize()
    {
        // DXGI 공장을 만들고 DirectX 12 장치를 만들 수 있는 어댑터를 고른다.
        _factory = DXGI.CreateDXGIFactory2<IDXGIFactory2>(false);
        // 소프트웨어 어댑터를 제외한 첫 번째 실제 어댑터부터 장치 생성을 시도한다.
        for (uint index = 0; ; index++)
        {
            if (_factory.EnumAdapters1(index, out IDXGIAdapter1? candidate).Failure || candidate is null) break;
            if (D3D12.D3D12CreateDevice(candidate, FeatureLevel.Level_11_0, out ID3D12Device? device).Success && device is not null)
            {
                _adapter = candidate; _device = device; break;
            }
            candidate.Dispose();
        }
        // 어댑터를 못 골랐으면 기본 어댑터 지정으로 한 번 더 시도한다.
        if (_adapter is null || _device is null)
            _device = D3D12.D3D12CreateDevice<ID3D12Device>(null, FeatureLevel.Level_11_0);
        CheckTemporalSupport();
        _queue = _device.CreateCommandQueue(CommandListType.Direct);
        _allocator = _device.CreateCommandAllocator(CommandListType.Direct);
        _commandList = _device.CreateCommandList<ID3D12GraphicsCommandList>(CommandListType.Direct, _allocator, null);
        _commandList.Close();
        _fence = _device.CreateFence(0);
        // 디스크립터 힙 간격은 장치마다 다르므로 장치에서 읽는다.
        _rtvIncrement = _device.GetDescriptorHandleIncrementSize(DescriptorHeapType.RenderTargetView);
        _srvIncrement = _device.GetDescriptorHandleIncrementSize(DescriptorHeapType.ConstantBufferViewShaderResourceViewUnorderedAccessView);
        CreateSwapChain(1, 1);
        CreateRootSignatureAndPipelines();
        CreateDescriptorHeaps();
        CreateBackBufferViews();
        _sourceState = ResourceStates.CopyDest;
    }

    /// <summary>HWND와 명령 큐에 flip-model 스왑체인을 만든다.</summary>
    /// <param name="width">초기 백버퍼 폭이다.</param>
    /// <param name="height">초기 백버퍼 높이다.</param>
    private void CreateSwapChain(int width, int height)
    {
        // 첫 생성은 1x1로 열고 실제 클라이언트 크기에 맞춰 ResizeBuffers를 호출한다.
        var description = new SwapChainDescription1((uint)Math.Max(1, width), (uint)Math.Max(1, height), ColorFormat,
            false, Usage.RenderTargetOutput, BufferCount, Scaling.Stretch, SwapEffect.FlipDiscard, AlphaMode.Ignore, SwapChainFlags.AllowTearing);
        // CreateSwapChainForHwnd가 돌려준 IDXGISwapChain1 래퍼를 해제해야 이후 같은 창에 스왑체인을 다시 만들 수 있다. 2026-12-22 DN-GFX-2
        using IDXGISwapChain1 created = _factory.CreateSwapChainForHwnd(_queue, _windowHandle, description);
        _swapChain = created.QueryInterface<IDXGISwapChain3>();
        _bufferWidth = Math.Max(1, width); _bufferHeight = Math.Max(1, height);
    }

    /// <summary>루트 서명과 네 출력용 그래픽 파이프라인을 컴파일·생성한다.</summary>
    private void CreateRootSignatureAndPipelines()
    {
        // 루트 서명: 픽셀 셰이더의 SRV 테이블 t0과 8개 상수 b0, 정적 선형 클램프 샘플러 s0.
        var srvRange = new DescriptorRange(DescriptorRangeType.ShaderResourceView, 1, 0);
        var parameters = new RootParameter[]
        {
            new(new RootDescriptorTable(srvRange), ShaderVisibility.Pixel),
            new(new RootConstants(0, 0, 8), ShaderVisibility.Pixel),
        };
        var samplers = new StaticSamplerDescription[]
        {
            new(SamplerDescription.LinearClamp, ShaderVisibility.Pixel, 0, 0),
        };
        var rootDescription = new RootSignatureDescription(RootSignatureFlags.None, parameters, samplers);
        // 이 RootSignatureDescription 경로는 1.0 직렬화기를 쓰므로 Version1을 넘긴다. 2026-12-22 DN-GFX-2
        _rootSignature = _device.CreateRootSignature(rootDescription, RootSignatureVersion.Version1);
        ReadOnlyMemory<byte> vertex = CompileShader(VertexShaderSource, "VSMain", "vs_5_0");
        ReadOnlyMemory<byte> outputPixel = CompileShader(OutputShaderSource, "PSMain", "ps_5_0");
        ReadOnlyMemory<byte> aaPixel = CompileShader(AntiAliasSource, "PSMain", "ps_5_0");
        ReadOnlyMemory<byte> easuPixel = CompileShader(BuildEasuSource(), "PSMain", "ps_5_0");
        ReadOnlyMemory<byte> rcasPixel = CompileShader(BuildRcasSource(), "PSMain", "ps_5_0");
        _outputPipeline = CreatePipeline(vertex, outputPixel);
        _aaPipeline = CreatePipeline(vertex, aaPixel);
        _easuPipeline = CreatePipeline(vertex, easuPixel);
        _rcasPipeline = CreatePipeline(vertex, rcasPixel);
        if (SupportsTemporal(Upscaler.Fsr31) || SupportsTemporal(Upscaler.Dlss)) _jitterPipeline = CreatePipeline(vertex, CompileShader(JitterSource, "PSMain", "ps_5_0"));
    }

    /// <summary>HLSL 원본을 지정 진입점·프로파일로 컴파일하고 바이트 배열을 돌려준다.</summary>
    private static ReadOnlyMemory<byte> CompileShader(string source, string entryPoint, string profile)
    {
        return Compiler.Compile(source, entryPoint, "netstorm-dx12.hlsl", profile);
    }

    /// <summary>공통 루트 서명과 픽셀 셰이더로 단일 렌더 타깃 파이프라인을 만든다.</summary>
    private ID3D12PipelineState CreatePipeline(ReadOnlyMemory<byte> vertex, ReadOnlyMemory<byte> pixel)
    {
        // 깊이·스텐실·컬링 없는 2D 풀스크린 삼각형 상태다.
        var description = new GraphicsPipelineStateDescription
        {
            RootSignature = _rootSignature,
            VertexShader = vertex,
            PixelShader = pixel,
            BlendState = BlendDescription.Opaque,
            RasterizerState = RasterizerDescription.CullNone,
            DepthStencilState = DepthStencilDescription.None,
            PrimitiveTopologyType = PrimitiveTopologyType.Triangle,
            SampleDescription = new SampleDescription(1, 0),
            SampleMask = uint.MaxValue,
            RenderTargetFormats = [ColorFormat],
        };
        return _device.CreateGraphicsPipelineState(description);
    }

    /// <summary>RTV·SRV 디스크립터 힙을 만들고 시작 핸들을 보관한다.</summary>
    private void CreateDescriptorHeaps()
    {
        // RTV 힙은 백버퍼 두 장과 중간 타깃 네 장을 담는다.
        _rtvHeap = _device.CreateDescriptorHeap(new DescriptorHeapDescription(DescriptorHeapType.RenderTargetView, RenderTargetSlots));
        // SRV 힙은 픽셀 셰이더가 바인딩하는 텍스처 여섯 장을 담는다.
        _srvHeap = _device.CreateDescriptorHeap(new DescriptorHeapDescription(DescriptorHeapType.ConstantBufferViewShaderResourceViewUnorderedAccessView, 6, DescriptorHeapFlags.ShaderVisible));
        _srvCpuStart = _srvHeap.GetCPUDescriptorHandleForHeapStart();
        _srvGpuStart = _srvHeap.GetGPUDescriptorHandleForHeapStart();
    }

    /// <summary>현재 스왑체인 백버퍼의 RTV를 힙 앞 두 칸에 만든다.</summary>
    private void CreateBackBufferViews()
    {
        // 백버퍼 인덱스마다 RTV 디스크립터를 만든다.
        _backBufferRtv = new CpuDescriptorHandle[(int)BufferCount];
        var rtvDescription = new RenderTargetViewDescription { Format = ColorFormat, ViewDimension = RenderTargetViewDimension.Texture2D };
        for (int index = 0; index < (int)BufferCount; index++)
        {
            // 현재 백버퍼를 얻어 RTV를 만든다.
            ID3D12Resource buffer = _swapChain.GetBuffer<ID3D12Resource>((uint)index);
            CpuDescriptorHandle handle = new(_rtvHeap.GetCPUDescriptorHandleForHeapStart(), index, _rtvIncrement);
            _device.CreateRenderTargetView(buffer, rtvDescription, handle);
            _backBufferRtv[index] = handle;
            buffer.Dispose();
        }
        _backBufferState = ResourceStates.Present;
    }

    /// <summary>현재 클라이언트 크기와 다른 스왑체인을 GPU 대기 후 리사이즈하고 백버퍼 RTV를 다시 만든다.</summary>
    /// <param name="width">새 백버퍼 폭이다.</param>
    /// <param name="height">새 백버퍼 높이다.</param>
    private void ResizeSwapChain(int width, int height)
    {
        if (width == _bufferWidth && height == _bufferHeight && _backBufferRtv.Length == (int)BufferCount) return;
        WaitForGpu();
        // ResizeBuffers 전에 모든 명령이 끝나도록 fence를 기다린다.
        Result result = _swapChain.ResizeBuffers(BufferCount, (uint)width, (uint)height, ColorFormat, SwapChainFlags.AllowTearing);
        result.CheckError();
        _bufferWidth = width; _bufferHeight = height;
        _backBufferState = ResourceStates.Present;
        CreateBackBufferViews();
    }

    /// <summary>원본·AA·FSR·최종 텍스처를 필요한 크기와 기능에 맞게 준비한다.</summary>
    private void EnsureTextures(int sourceWidth, int sourceHeight, int destWidth, int destHeight, bool needAA, bool needUpscale)
    {
        bool sourceChanged = _sourceWidth != sourceWidth || _sourceHeight != sourceHeight || _sourceTexture is null;
        bool destChanged = _destWidth != destWidth || _destHeight != destHeight || _scaledTexture is null || _finalTexture is null;
        // 텍스처를 다시 만들면 이전 프레임이 끝나기를 기다린다.
        if (sourceChanged || destChanged || (needAA && _smoothedTexture is null))
            WaitForGpu();
        if (sourceChanged)
        {
            // 원본 텍스처와 업로드 버퍼를 새 크기로 만든다.
            _sourceTexture?.Dispose(); _uploadBuffer?.Dispose();
            _sourceWidth = sourceWidth; _sourceHeight = sourceHeight;
            _sourceTexture = _device.CreateCommittedResource(HeapType.Default, HeapFlags.None,
                ResourceDescription.Texture2D(ColorFormat, (uint)sourceWidth, (uint)sourceHeight, 1, 1), ResourceStates.CopyDest);
            _uploadRowPitch = AlignRowPitch((uint)sourceWidth * 4);
            _uploadBuffer = _device.CreateCommittedResource(HeapType.Upload, HeapFlags.None,
                ResourceDescription.Buffer((ulong)_uploadRowPitch * (uint)sourceHeight), ResourceStates.GenericRead);
            _sourceState = ResourceStates.CopyDest;
            CreateShaderResourceView(_sourceTexture, 0);
        }
        if (needAA && (_smoothedTexture is null || _smoothedTexture.Description.Width != (ulong)sourceWidth || _smoothedTexture.Description.Height != (uint)sourceHeight))
        {
            // AA 출력은 원본과 같은 논리 크기다.
            _smoothedTexture?.Dispose();
            _smoothedTexture = _device.CreateCommittedResource(HeapType.Default, HeapFlags.None,
                ResourceDescription.Texture2D(ColorFormat, (uint)sourceWidth, (uint)sourceHeight, 1, 1, flags: ResourceFlags.AllowRenderTarget), ResourceStates.Common);
            // 초기 상태를 COMMON으로 만든 뒤 첫 사용에서 RenderTarget으로 전환한다. 2026-12-22 DN-GFX-2
            _smoothedState = ResourceStates.Common;
            _targetRtv[2] = CreateRtv(_smoothedTexture, 2);
            CreateShaderResourceView(_smoothedTexture, 1);
        }
        if (needUpscale && destChanged)
        {
            // EASU/RCAS 중간 결과는 표시 사각형 크기다.
            _scaledTexture?.Dispose(); _finalTexture?.Dispose();
            _destWidth = destWidth; _destHeight = destHeight;
            _scaledTexture = _device.CreateCommittedResource(HeapType.Default, HeapFlags.None,
                ResourceDescription.Texture2D(ColorFormat, (uint)destWidth, (uint)destHeight, 1, 1, flags: ResourceFlags.AllowRenderTarget), ResourceStates.Common);
            _finalTexture = _device.CreateCommittedResource(HeapType.Default, HeapFlags.None,
                ResourceDescription.Texture2D(ColorFormat, (uint)destWidth, (uint)destHeight, 1, 1, flags: ResourceFlags.AllowRenderTarget), ResourceStates.Common);
            // 초기 상태를 COMMON으로 만든 뒤 첫 사용에서 RenderTarget으로 전환한다. 2026-12-22 DN-GFX-2
            _scaledState = ResourceStates.Common; _finalState = ResourceStates.Common;
            _targetRtv[3] = CreateRtv(_scaledTexture, 3);
            _targetRtv[4] = CreateRtv(_finalTexture, 4);
            CreateShaderResourceView(_scaledTexture, 2);
            CreateShaderResourceView(_finalTexture, 3);
        }
        else if (needUpscale && (destChanged || _destWidth != destWidth || _destHeight != destHeight))
        {
            _destWidth = destWidth; _destHeight = destHeight;
        }
    }

    /// <summary>지정 리소스의 RTV를 디스크립터 힙의 슬롯에 만든다.</summary>
    private CpuDescriptorHandle CreateRtv(ID3D12Resource resource, int slot)
    {
        var description = new RenderTargetViewDescription { Format = ColorFormat, ViewDimension = RenderTargetViewDimension.Texture2D };
        CpuDescriptorHandle handle = new(_rtvHeap.GetCPUDescriptorHandleForHeapStart(), slot, _rtvIncrement);
        _device.CreateRenderTargetView(resource, description, handle);
        return handle;
    }

    /// <summary>지정 리소스의 2D SRV를 SRV 힙 슬롯에 만든다.</summary>
    private void CreateShaderResourceView(ID3D12Resource resource, int slot)
    {
        var description = new ShaderResourceViewDescription
        {
            Format = ColorFormat,
            ViewDimension = Vortice.Direct3D12.ShaderResourceViewDimension.Texture2D,
            Shader4ComponentMapping = DefaultComponentMapping,
            Texture2D = new Texture2DShaderResourceView { MipLevels = 1 },
        };
        CpuDescriptorHandle handle = new(_srvCpuStart, slot, _srvIncrement);
        _device.CreateShaderResourceView(resource, description, handle);
    }

    /// <summary>업로드 행 간격을 256바이트 배수로 올림한다.</summary>
    private static uint AlignRowPitch(uint bytes) => (bytes + TexturePitchAlignment - 1) & ~(uint)(TexturePitchAlignment - 1);

    /// <summary>CPU RGBA 픽셀을 DX12 텍스처에 올리고 현재 출력 사각형에 표시한다.</summary>
    /// <param name="pixels">행 우선 RGBA8 픽셀 배열이다. 길이는 sourceWidth*sourceHeight*4여야 한다.</param>
    /// <param name="sourceWidth">논리 원본 폭이다.</param>
    /// <param name="sourceHeight">논리 원본 높이다.</param>
    /// <param name="output">클라이언트 좌표의 최종 표시 사각형이다.</param>
    /// <param name="clientWidth">현재 창 클라이언트 폭이다.</param>
    /// <param name="clientHeight">현재 창 클라이언트 높이다.</param>
    /// <param name="antiAlias">8x AA 다운샘플을 먼저 수행할지 여부다.</param>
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
        if (pixels.Length != sourceWidth * sourceHeight * 4) throw new ArgumentException("DX12 입력 픽셀 길이가 원본 크기와 다르다", nameof(pixels));
        int destWidth = output.Right - output.Left, destHeight = output.Bottom - output.Top;
        // 출력 사각형은 창 밖으로 일부 벗어날 수 있다(작은 창·레터박스). 크기만 양수면 셰이더가 가장자리를 자른다. 2026-12-22 DN-GFX-2
        if (destWidth <= 0 || destHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(output), "DX12 출력 사각형의 크기가 양수가 아니다");
        ResizeSwapChain(clientWidth, clientHeight);
        EnsureTextures(sourceWidth, sourceHeight, destWidth, destHeight, antiAlias, upscale);
        bool accumulate = upscale && PrepareTemporal(temporal, method, sourceWidth, sourceHeight, destWidth, destHeight);
        // 이전 프레임이 끝난 뒤 업로드 버퍼와 명령 할당자를 다시 쓴다.
        WaitForGpu();
        _allocator.Reset();
        _commandList.Reset(_allocator, null);
        UploadSource(pixels, sourceWidth, sourceHeight);
        int currentSourceSlot = 0, currentSourceWidth = sourceWidth, currentSourceHeight = sourceHeight;
        if (antiAlias)
        {
            // AA 단계는 원본을 같은 크기의 smoothed 텍스처로 다운샘플한다.
            Transition(_commandList, _smoothedTexture!, ref _smoothedState, ResourceStates.RenderTarget);
            DrawPass(_aaPipeline, _targetRtv[2], currentSourceSlot, sourceWidth, sourceHeight, currentSourceWidth, currentSourceHeight,
                destWidth, destHeight, output.Left, output.Top);
            Transition(_commandList, _smoothedTexture!, ref _smoothedState, ResourceStates.PixelShaderResource);
            currentSourceSlot = 1;
        }
        if (accumulate) accumulate = RecordTemporal(temporal!, currentSourceSlot, milliseconds);
        _temporalContinuous = accumulate;
        if (accumulate) { currentSourceSlot = TemporalSlot; currentSourceWidth = destWidth; currentSourceHeight = destHeight; }
        else if (upscale)
        {
            // EASU는 선택된 원본을 출력 사각형 크기로 확대한다.
            Transition(_commandList, _scaledTexture!, ref _scaledState, ResourceStates.RenderTarget);
            DrawPass(_easuPipeline, _targetRtv[3], currentSourceSlot, destWidth, destHeight, currentSourceWidth, currentSourceHeight,
                destWidth, destHeight, output.Left, output.Top);
            Transition(_commandList, _scaledTexture!, ref _scaledState, ResourceStates.PixelShaderResource);
            // RCAS는 EASU 결과를 같은 크기 final 텍스처에 선명화한다.
            Transition(_commandList, _finalTexture!, ref _finalState, ResourceStates.RenderTarget);
            DrawPass(_rcasPipeline, _targetRtv[4], 2, destWidth, destHeight, destWidth, destHeight, destWidth, destHeight, 0, 0);
            Transition(_commandList, _finalTexture!, ref _finalState, ResourceStates.PixelShaderResource);
            currentSourceSlot = 3; currentSourceWidth = destWidth; currentSourceHeight = destHeight;
        }
        // 최종 출력은 백버퍼 전체에 그리되 셰이더에서 output 사각형 밖을 검게 채운다.
        int backIndex = (int)_swapChain.CurrentBackBufferIndex;
        ID3D12Resource backBuffer = _swapChain.GetBuffer<ID3D12Resource>((uint)backIndex);
        Transition(_commandList, backBuffer, ref _backBufferState, ResourceStates.RenderTarget);
        _commandList.ClearRenderTargetView(_backBufferRtv[backIndex], new Color4(0, 0, 0, 1));
        DrawPass(_outputPipeline, _backBufferRtv[backIndex], currentSourceSlot, _bufferWidth, _bufferHeight,
            currentSourceWidth, currentSourceHeight, destWidth, destHeight, output.Left, output.Top);
        Transition(_commandList, backBuffer, ref _backBufferState, ResourceStates.Present);
        backBuffer.Dispose();
        _commandList.Close();
        _queue.ExecuteCommandLists(new ID3D12CommandList[] { _commandList });
        Result presentResult = _swapChain.Present(0, PresentFlags.AllowTearing);
        presentResult.CheckError();
        // 다음 프레임 대기용 fence 값을 올리고 지금 신호한다.
        _fenceValue++;
        _queue.Signal(_fence, _fenceValue);
    }

    /// <summary>RGBA 원본을 업로드 버퍼에 행 간격에 맞춰 복사한 뒤 기본 텍스처로 전송한다.</summary>
    private void UploadSource(byte[] pixels, int width, int height)
    {
        // 업로드 버퍼를 매핑해 각 행을 256바이트 정렬 간격에 복사한다.
        byte* mapped = _uploadBuffer!.Map<byte>(0);
        // 원본의 각 행을 정렬된 목적지 행으로 복사한다.
        for (int y = 0; y < height; y++)
            new ReadOnlySpan<byte>(pixels, y * width * 4, width * 4).CopyTo(new Span<byte>(mapped + (long)y * _uploadRowPitch, width * 4));
        _uploadBuffer.Unmap(0);
        Transition(_commandList, _sourceTexture!, ref _sourceState, ResourceStates.CopyDest);
        // 버퍼 footprint의 행 간격은 텍스처 폭보다 커도 된다.
        var sourceLocation = new TextureCopyLocation(_uploadBuffer, new PlacedSubresourceFootPrint
        {
            Offset = 0,
            Footprint = new SubresourceFootPrint(ColorFormat, (uint)width, (uint)height, 1, _uploadRowPitch),
        });
        _commandList.CopyTextureRegion(new TextureCopyLocation(_sourceTexture!, 0), 0, 0, 0, sourceLocation);
        Transition(_commandList, _sourceTexture!, ref _sourceState, ResourceStates.PixelShaderResource);
    }

    /// <summary>리소스 상태를 추적하며 필요한 배리어만 기록한다.</summary>
    private static void Transition(ID3D12GraphicsCommandList commandList, ID3D12Resource resource, ref ResourceStates state, ResourceStates next)
    {
        if (state == next) return;
        commandList.ResourceBarrier(ResourceBarrier.BarrierTransition(resource, state, next));
        state = next;
    }

    /// <summary>한 패스의 루트 서명·SRV·상수·뷰포트를 설정하고 풀스크린 삼각형을 그린다.</summary>
    private void DrawPass(ID3D12PipelineState pipeline, CpuDescriptorHandle target, int sourceSlot,
        int width, int height, int sourceWidth, int sourceHeight, int outputWidth, int outputHeight, int destLeft, int destTop)
    {
        // render target과 뷰포트·시저를 현재 패스 크기에 맞춘다.
        _commandList.SetDescriptorHeaps(_srvHeap);
        _commandList.SetGraphicsRootSignature(_rootSignature);
        _commandList.OMSetRenderTargets(target);
        _commandList.RSSetViewports(new Viewport(0, 0, width, height, 0, 1));
        _commandList.RSSetScissorRects(new RawRect(0, 0, width, height));
        // 정점 버퍼 없는 풀스크린 삼각형의 기본 토폴로지를 명령 목록에 지정한다. 2026-12-22 DN-GFX-2
        _commandList.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        _commandList.SetPipelineState(pipeline);
        // SRV 디스크립터 테이블은 슬롯별 GPU 핸들로 선택한다.
        _commandList.SetGraphicsRootDescriptorTable(0, new GpuDescriptorHandle(_srvGpuStart, sourceSlot, _srvIncrement));
        // 루트 상수 8개는 원본 크기·출력 크기·목적지 좌표·목적지 크기 순서다.
        Span<uint> constants = stackalloc uint[8];
        constants[0] = (uint)sourceWidth; constants[1] = (uint)sourceHeight;
        constants[2] = (uint)outputWidth; constants[3] = (uint)outputHeight;
        constants[4] = unchecked((uint)destLeft); constants[5] = unchecked((uint)destTop);
        constants[6] = (uint)outputWidth; constants[7] = (uint)outputHeight;
        _commandList.SetGraphicsRoot32BitConstants(1, constants);
        _commandList.DrawInstanced(3, 1, 0, 0);
    }

    /// <summary>장치 손실·리셋·정지에 해당하는 DXGI 실패 코드인지 판정한다.</summary>
    /// <param name="error">DirectX 12 호출에서 난 예외다.</param>
    /// <returns>장치를 다시 만들어야 하는 실패이면 참이다.</returns>
    /// <remarks>2026-12-22 DN-GFX-2에서 장치 손실 뒤 재생성 분기에 쓰려고 추가했다.</remarks>
    internal static bool IsDeviceLost(SharpGenException error)
    {
        int code = error.HResult;
        return code == unchecked((int)0x887A0005) || code == unchecked((int)0x887A0006)
            || code == unchecked((int)0x887A0007) || code == unchecked((int)0x887A0020)
            || code == unchecked((int)0x887E0002);
    }

    /// <summary>GPU가 마지막 제출을 마칠 때까지 기다린다.</summary>
    private void WaitForGpu()
    {
        if (_fenceValue == 0 || _fence is null) return;
        // 마지막 제출에 이미 건 fence 값이 완료될 때까지 기다린다. 장치 손실로 영원히 끝나지 않는 경우를 막기 위해 시간 제한을 둔다.
        _fence.SetEventOnCompletion(_fenceValue, _fenceEvent);
        if (!_fenceEvent.WaitOne(TimeSpan.FromSeconds(2))) throw new TimeoutException("DirectX 12 GPU 대기 시간이 초과됐다");
    }

    /// <summary>모든 DirectX 12 자원을 GPU 대기 후 해제한다.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { WaitForGpu(); } catch (Exception) { /* 종료 중 장치 손실·대기 초과는 남은 자원을 계속 정리한다. */ }
        DestroyTemporal();
        _sourceTexture?.Dispose(); _uploadBuffer?.Dispose(); _smoothedTexture?.Dispose(); _scaledTexture?.Dispose(); _finalTexture?.Dispose();
        _commandList?.Dispose(); _allocator?.Dispose(); _fence?.Dispose();
        _outputPipeline?.Dispose(); _aaPipeline?.Dispose(); _easuPipeline?.Dispose(); _rcasPipeline?.Dispose(); _jitterPipeline?.Dispose();
        _rootSignature?.Dispose(); _srvHeap?.Dispose(); _rtvHeap?.Dispose(); _swapChain?.Dispose();
        _queue?.Dispose(); _device?.Dispose(); _adapter?.Dispose(); _factory?.Dispose();
        _fenceEvent.Dispose();
    }

    /// <summary>풀스크린 삼각형 정점 셰이더다.</summary>
    private const string VertexShaderSource = """
        struct VSOut { float4 position : SV_Position; };
        VSOut VSMain(uint id : SV_VertexID)
        {
            float2 p = float2((id << 1) & 2, id & 2);
            VSOut o;
            o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);
            return o;
        }
        """;

    /// <summary>최종 화면 사각형 밖을 검게 채우고 원본을 정수·비율 대응으로 복사하는 픽셀 셰이더다.</summary>
    private const string OutputShaderSource = """
        Texture2D<float4> image : register(t0);
        cbuffer Params : register(b0)
        {
            uint sourceWidth; uint sourceHeight; uint outputWidth; uint outputHeight;
            int destLeft; int destTop; uint destWidth; uint destHeight;
        };
        float4 PSMain(float4 pos : SV_Position) : SV_Target
        {
            float2 local = pos.xy - float2(destLeft, destTop);
            if (local.x < 0.0 || local.y < 0.0 || local.x >= (float)destWidth || local.y >= (float)destHeight)
                return float4(0, 0, 0, 1);
            int2 at = int2(floor(local * float2(sourceWidth, sourceHeight) / float2(destWidth, destHeight)));
            at = clamp(at, int2(0, 0), int2((int)sourceWidth - 1, (int)sourceHeight - 1));
            float4 c = image.Load(int3(at, 0));
            return float4(c.rgb, 1);
        }
        """;

    /// <summary>원본 픽셀의 13탭 가장자리 보존 AA 필터다. OpenGlFsrPresenter의 GLSL AA를 HLSL로 옮겼다.</summary>
    private const string AntiAliasSource = """
        Texture2D<float4> image : register(t0);
        SamplerState linearSampler : register(s0);
        cbuffer Params : register(b0)
        {
            uint sourceWidth; uint sourceHeight; uint outputWidth; uint outputHeight;
            uint destLeft; uint destTop; uint destWidth; uint destHeight;
        };
        float Luma(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }
        float3 Tap(float2 uv, float2 offset)
        {
            return image.SampleLevel(linearSampler, uv + offset / float2(sourceWidth, sourceHeight), 0).rgb;
        }
        float4 PSMain(float4 pos : SV_Position) : SV_Target
        {
            float2 uv = pos.xy / float2(sourceWidth, sourceHeight);
            float3 m = Tap(uv, float2(0, 0));
            float3 n = Tap(uv, float2(0, -1)), s = Tap(uv, float2(0, 1)), e = Tap(uv, float2(1, 0)), w = Tap(uv, float2(-1, 0));
            float lM = Luma(m), lN = Luma(n), lS = Luma(s), lE = Luma(e), lW = Luma(w);
            float lMax = max(lM, max(max(lN, lS), max(lW, lE))), lMin = min(lM, min(min(lN, lS), min(lW, lE)));
            float range = lMax - lMin;
            if (range < max(0.0312, lMax * 0.125)) return float4(m, 1);
            float lNW = Luma(Tap(uv, float2(-1, -1))), lNE = Luma(Tap(uv, float2(1, 1))), lSW = Luma(Tap(uv, float2(-1, 1))), lSE = Luma(Tap(uv, float2(1, -1)));
            float lAvg = (2.0 * (lN + lS + lW + lE) + lNW + lNE + lSW + lSE) / 12.0;
            float blend = clamp(abs(lAvg - lM) / range, 0.0, 1.0);
            blend = smoothstep(0.0, 1.0, blend);
            blend = blend * blend * 0.75;
            float edgeH = abs((lNW + lSW) - 2.0 * lW) + 2.0 * abs((lN + lS) - 2.0 * lM) + abs((lNE + lSE) - 2.0 * lE);
            float edgeV = abs((lNW + lNE) - 2.0 * lN) + 2.0 * abs((lW + lE) - 2.0 * lM) + abs((lSW + lSE) - 2.0 * lS);
            bool horizontal = edgeH >= edgeV;
            float g1 = abs((horizontal ? lN : lW) - lM), g2 = abs((horizontal ? lS : lE) - lM);
            float2 direction = horizontal ? float2(0, 1) : float2(1, 0);
            if (g1 < g2) direction = -direction;
            float3 neighbor = Tap(uv, direction * 0.5);
            float3 average = (m + n + s + e + w) * 0.2;
            return float4(lerp(m, lerp(neighbor, average, 0.35), clamp(blend * 1.5 + 0.15, 0.0, 1.0)), 1.0);
        }
        """;

    /// <summary>임베드된 AMD FSR 1.0 헤더를 읽는다. 빌드 리소스 이름이 없으면 명시 오류로 거부한다.</summary>
    private static string ReadFsrHeader(string name)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Fsr1." + name)
            ?? throw new InvalidOperationException("FSR HLSL 내장 자원을 찾을 수 없다: " + name);
        using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>FSR 1.0 EASU 확대 픽셀 셰이더 HLSL을 만든다.</summary>
    private static string BuildEasuSource()
    {
        // AMD 헤더의 HLSL 경로를 켜고 원본 텍스처를 GatherRed/Green/Blue로 읽는다.
        return "#define A_GPU 1\n#define A_HLSL 1\n" + ReadFsrHeader("ffx_a.h") + """
            Texture2D<float4> image : register(t0);
            SamplerState linearSampler : register(s0);
            cbuffer Params : register(b0)
            {
                uint sourceWidth; uint sourceHeight; uint outputWidth; uint outputHeight;
                uint destLeft; uint destTop; uint destWidth; uint destHeight;
            };
            AF4 FsrEasuRF(AF2 p) { return image.GatherRed(linearSampler, p); }
            AF4 FsrEasuGF(AF2 p) { return image.GatherGreen(linearSampler, p); }
            AF4 FsrEasuBF(AF2 p) { return image.GatherBlue(linearSampler, p); }
            #define FSR_EASU_F 1
            """ + ReadFsrHeader("ffx_fsr1.h") + """
            float4 PSMain(float4 pos : SV_Position) : SV_Target
            {
                AU4 c0, c1, c2, c3;
                FsrEasuCon(c0, c1, c2, c3, (float)sourceWidth, (float)sourceHeight, (float)sourceWidth, (float)sourceHeight, (float)outputWidth, (float)outputHeight);
                AF3 color;
                FsrEasuF(color, AU2(uint2(pos.xy)), c0, c1, c2, c3);
                return float4(color, 1.0);
            }
            """;
    }

    /// <summary>FSR 1.0 RCAS 선명화 픽셀 셰이더 HLSL을 만든다.</summary>
    private static string BuildRcasSource()
    {
        // AMD 헤더의 RCAS 경로를 켜고 확대 텍스처를 Load로 읽는다.
        return "#define A_GPU 1\n#define A_HLSL 1\n" + ReadFsrHeader("ffx_a.h") + """
            Texture2D<float4> image : register(t0);
            cbuffer Params : register(b0)
            {
                uint sourceWidth; uint sourceHeight; uint outputWidth; uint outputHeight;
                uint destLeft; uint destTop; uint destWidth; uint destHeight;
            };
            AF4 FsrRcasLoadF(ASU2 p)
            {
                int2 q = clamp(int2(p), int2(0, 0), int2((int)outputWidth - 1, (int)outputHeight - 1));
                return image.Load(int3(q, 0));
            }
            void FsrRcasInputF(inout AF1 r, inout AF1 g, inout AF1 b) { }
            #define FSR_RCAS_F 1
            """ + ReadFsrHeader("ffx_fsr1.h") + """
            float4 PSMain(float4 pos : SV_Position) : SV_Target
            {
                AU4 con;
                FsrRcasCon(con, 0.2);
                AF1 r, g, b;
                FsrRcasF(r, g, b, ASU2(uint2(pos.xy)), con);
                return float4(r, g, b, 1.0);
            }
            """;
    }
}
