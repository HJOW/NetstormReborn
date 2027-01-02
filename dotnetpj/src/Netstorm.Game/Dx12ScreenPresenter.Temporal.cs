using System.Runtime.InteropServices;
using Netstorm.Client.Display;
using Vortice.Direct3D12;
using Vortice.DXGI;

// DirectX 12 출력 장치에서 FSR 3.1·DLSS 시간 누적 업스케일을 기록하는 부분이다.
namespace Netstorm.Client.Host;

// EASU·RCAS 두 패스를 FSR 3.1이나 DLSS 한 번으로 바꾼다. 쓸 수 없으면 기존 경로가 그대로 그린다. 2026-12-28 DN-FSR31-4(2.491), DLSS는 2027-01-02 DN-DLSS-2(2.527)
public sealed unsafe partial class Dx12ScreenPresenter
{
    /// <summary>확대 결과 텍스처의 SRV 힙 칸이다.</summary>
    private const int TemporalSlot = 4;
    /// <summary>지터만큼 옮긴 색의 SRV 힙과 RTV 힙 칸이다.</summary>
    private const int JitterSlot = 5;
    /// <summary>색을 지터만큼 옮기는 픽셀 셰이더다. destLeft·destTop 자리에 지터의 실수 비트를 받는다.</summary>
    private const string JitterSource = """
        #define vec2 float2
        #define vec3 float3
        #define vec4 float4
        #define ivec2 int2
        Texture2D<float4> image : register(t0);
        cbuffer Params : register(b0)
        {
            uint sourceWidth; uint sourceHeight; uint outputWidth; uint outputHeight;
            int destLeft; int destTop; uint destWidth; uint destHeight;
        };
        float3 Load(int2 at) { return image.Load(int3(clamp(at, int2(0, 0), int2((int)sourceWidth - 1, (int)sourceHeight - 1)), 0)).rgb; }

        """ + TemporalUpscaler.ResampleSource + """

        float4 PSMain(float4 position : SV_Position) : SV_Target { return float4(Resample(position.xy - float2(asfloat(destLeft), asfloat(destTop))), 1.0); }
        """;
    /// <summary>지터만큼 옮긴 색을 만드는 파이프라인이다. 쓸 수 있는 방법이 없으면 만들지 않는다.</summary>
    private ID3D12PipelineState? _jitterPipeline;
    /// <summary>깊이·움직임·반응 마스크의 형식과 픽셀당 바이트다. 배열 순서가 텍스처 순서다.</summary>
    private static readonly (Format Format, int Bytes)[] TemporalFormats = [(Format.R32_Float, 4), (Format.R16G16_Float, 4), (Format.R8_UNorm, 1)];

    /// <summary>현재 크기에 맞춘 업스케일러와 그 방법이다.</summary>
    private TemporalUpscaler? _temporal;
    private Upscaler _temporalMethod;
    /// <summary>이 장치에서 쓸 수 없는 방법이다.</summary>
    private readonly TemporalFailures _temporalFailures = new("DirectX 12");
    /// <summary>직전 화면도 같은 업스케일러로 그렸는지다. 아니면 누적을 버린다.</summary>
    private bool _temporalContinuous;
    /// <summary>깊이·움직임·반응 마스크·결과·지터 색 텍스처와 현재 상태다.</summary>
    private readonly ID3D12Resource?[] _temporalTextures = new ID3D12Resource?[5];
    private readonly ResourceStates[] _temporalStates = new ResourceStates[5];
    /// <summary>입력 세 장의 업로드 버퍼와 각 장의 시작 위치·행 간격이다.</summary>
    private ID3D12Resource? _temporalUpload;
    private readonly (ulong Offset, uint Pitch)[] _temporalFootprints = new (ulong, uint)[3];

    /// <summary>이 장치에서 쓸 수 있는 방법인지다. 실행에 실패한 방법도 거짓이 된다.</summary>
    /// <param name="method">FSR 3.1이나 DLSS다.</param>
    public bool SupportsTemporal(Upscaler method) => !_temporalFailures.Has(method);
    /// <summary>마지막 화면을 시간 누적 확대로 그렸는지다.</summary>
    public bool TemporalActive => _temporalContinuous;

    /// <summary>DLL과 고른 어댑터를 보고 쓸 수 없는 방법을 미리 적는다. 장치를 만든 직후에 부른다.</summary>
    private void CheckTemporalSupport()
    {
        if (!FidelityFxUpscaler.Installed(FidelityFxUpscaler.Dx12Library)) _temporalFailures.Exclude(Upscaler.Fsr31, FidelityFxUpscaler.Dx12Library + " 없음");
        string reason = DlssUpscaler.RequirementDx12(_adapter?.NativePointer ?? 0);
        if (reason.Length != 0) _temporalFailures.Exclude(Upscaler.Dlss, reason);
    }

    /// <summary>고른 방법의 업스케일러를 만든다. 호출 전에 GPU가 쉬어야 한다.</summary>
    /// <param name="method">FSR 3.1이나 DLSS다.</param><param name="size">원본과 출력 크기다.</param><param name="reason">실패 원인이다.</param>
    /// <returns>업스케일러, 실패하면 null이다.</returns>
    private TemporalUpscaler? CreateTemporal(Upscaler method, (int, int, int, int) size, out string reason)
    {
        if (method != Upscaler.Dlss) return FidelityFxUpscaler.CreateDx12(_device.NativePointer, size, out reason);
        // DLSS는 만들 때도 명령을 기록하므로 이 명령을 따로 제출해 끝낸 뒤에 쓴다.
        _allocator.Reset();
        _commandList.Reset(_allocator, null);
        DlssUpscaler? created = DlssUpscaler.CreateDx12(_device.NativePointer, _commandList.NativePointer, size, out reason);
        _commandList.Close();
        if (created is null) return null;
        _queue.ExecuteCommandLists(new ID3D12CommandList[] { _commandList });
        _queue.Signal(_fence, ++_fenceValue);
        WaitForGpu();
        return created;
    }

    /// <summary>이번 화면을 고른 방법으로 그릴 수 있게 업스케일러와 텍스처를 준비한다.</summary>
    /// <param name="inputs">이번 화면의 움직임 자료다. 없으면 쓰지 않는다.</param><param name="method">FSR 3.1이나 DLSS다.</param>
    /// <param name="sourceWidth">원본 폭이다.</param><param name="sourceHeight">원본 높이다.</param><param name="destWidth">출력 폭이다.</param><param name="destHeight">출력 높이다.</param>
    /// <returns>쓸 수 있으면 참이다. 실패하면 이유를 남기고 이후 화면에서도 그 방법을 시도하지 않는다.</returns>
    private bool PrepareTemporal(TemporalUpscaleInputs? inputs, Upscaler method, int sourceWidth, int sourceHeight, int destWidth, int destHeight)
    {
        if (inputs is null || _temporalFailures.Has(method) || inputs.Width != sourceWidth || inputs.Height != sourceHeight) return false;
        if (!TemporalUpscaler.Fits(sourceWidth, sourceHeight, destWidth, destHeight)) return false;
        if (_temporal is not null && _temporalMethod == method && _temporal.Size == (sourceWidth, sourceHeight, destWidth, destHeight)) return true;
        WaitForGpu();
        DestroyTemporal();
        _temporal = CreateTemporal(method, (sourceWidth, sourceHeight, destWidth, destHeight), out string reason); _temporalMethod = method;
        if (_temporal is null) { _temporalFailures.Add(method, reason); return false; }
        ulong total = 0;
        // 입력 텍스처를 만들고 업로드 버퍼 안의 자리를 정한다. 시작은 512바이트, 행은 256바이트 배수다.
        for (int index = 0; index < TemporalFormats.Length; index++)
        {
            _temporalTextures[index] = _device.CreateCommittedResource(HeapType.Default, HeapFlags.None,
                ResourceDescription.Texture2D(TemporalFormats[index].Format, (uint)sourceWidth, (uint)sourceHeight, 1, 1), ResourceStates.CopyDest);
            _temporalStates[index] = ResourceStates.CopyDest;
            uint pitch = AlignRowPitch((uint)(sourceWidth * TemporalFormats[index].Bytes));
            _temporalFootprints[index] = (total, pitch); total = (total + (ulong)pitch * (uint)sourceHeight + 511) & ~511UL;
        }
        _temporalUpload = _device.CreateCommittedResource(HeapType.Upload, HeapFlags.None, ResourceDescription.Buffer(total), ResourceStates.GenericRead);
        _temporalTextures[3] = _device.CreateCommittedResource(HeapType.Default, HeapFlags.None,
            ResourceDescription.Texture2D(ColorFormat, (uint)destWidth, (uint)destHeight, 1, 1, flags: ResourceFlags.AllowUnorderedAccess), ResourceStates.UnorderedAccess);
        _temporalStates[3] = ResourceStates.UnorderedAccess;
        CreateShaderResourceView(_temporalTextures[3]!, TemporalSlot);
        _temporalTextures[4] = _device.CreateCommittedResource(HeapType.Default, HeapFlags.None,
            ResourceDescription.Texture2D(ColorFormat, (uint)sourceWidth, (uint)sourceHeight, 1, 1, flags: ResourceFlags.AllowRenderTarget), ResourceStates.Common);
        _temporalStates[4] = ResourceStates.Common;
        _targetRtv[JitterSlot] = CreateRtv(_temporalTextures[4]!, JitterSlot);
        CreateShaderResourceView(_temporalTextures[4]!, JitterSlot);
        TemporalUpscaler.Report($"{UpscalerOption.Name(method)} 사용(DirectX 12): {sourceWidth}x{sourceHeight} → {destWidth}x{destHeight}");
        return true;
    }

    /// <summary>입력을 올리고 확대 명령을 기록한다. 끝나면 결과 텍스처를 최종 출력 패스가 읽을 수 있다.</summary>
    /// <param name="inputs">이번 화면의 움직임 자료다.</param><param name="colorSlot">확대할 색의 SRV 칸이다. 픽셀 셰이더가 읽는 상태여야 한다.</param><param name="milliseconds">이전 화면부터 흐른 시간이다.</param>
    /// <returns>기록했으면 참이다. 거짓이면 같은 명령 목록에 FSR 1.0을 이어서 기록해도 된다.</returns>
    private bool RecordTemporal(TemporalUpscaleInputs inputs, int colorSlot, float milliseconds)
    {
        byte* mapped = _temporalUpload!.Map<byte>(0);
        CopyRows(MemoryMarshal.AsBytes(inputs.Depth.AsSpan()), mapped, 0, inputs.Height);
        CopyRows(MemoryMarshal.AsBytes(inputs.Motion.AsSpan()), mapped, 1, inputs.Height);
        CopyRows(inputs.Reactive, mapped, 2, inputs.Height);
        _temporalUpload.Unmap(0);
        // 깊이, 움직임, 반응 마스크 순서로 버퍼에서 텍스처로 옮긴다.
        for (int index = 0; index < TemporalFormats.Length; index++)
        {
            Transition(_commandList, _temporalTextures[index]!, ref _temporalStates[index], ResourceStates.CopyDest);
            var source = new TextureCopyLocation(_temporalUpload, new PlacedSubresourceFootPrint
            {
                Offset = _temporalFootprints[index].Offset,
                Footprint = new SubresourceFootPrint(TemporalFormats[index].Format, (uint)inputs.Width, (uint)inputs.Height, 1, _temporalFootprints[index].Pitch),
            });
            _commandList.CopyTextureRegion(new TextureCopyLocation(_temporalTextures[index]!, 0), 0, 0, 0, source);
            Transition(_commandList, _temporalTextures[index]!, ref _temporalStates[index], ResourceStates.NonPixelShaderResource);
        }
        Transition(_commandList, _temporalTextures[3]!, ref _temporalStates[3], ResourceStates.UnorderedAccess);
        _temporal!.NextJitter();
        Transition(_commandList, _temporalTextures[4]!, ref _temporalStates[4], ResourceStates.RenderTarget);
        DrawPass(_jitterPipeline!, _targetRtv[JitterSlot], colorSlot, inputs.Width, inputs.Height, inputs.Width, inputs.Height, inputs.Width, inputs.Height,
            BitConverter.SingleToInt32Bits(_temporal.Jitter.X), BitConverter.SingleToInt32Bits(_temporal.Jitter.Y));
        Transition(_commandList, _temporalTextures[4]!, ref _temporalStates[4], ResourceStates.NonPixelShaderResource);
        string failure = _temporal.Dispatch(_commandList.NativePointer, new TemporalFrame(new(_temporalTextures[4]!.NativePointer), new(_temporalTextures[0]!.NativePointer),
            new(_temporalTextures[1]!.NativePointer), new(_temporalTextures[2]!.NativePointer), new(_temporalTextures[3]!.NativePointer), milliseconds, inputs.Reset || !_temporalContinuous));
        if (failure.Length != 0) { _temporalFailures.Add(_temporalMethod, failure); return false; }
        Transition(_commandList, _temporalTextures[3]!, ref _temporalStates[3], ResourceStates.PixelShaderResource);
        return true;
    }

    /// <summary>한 입력의 행을 업로드 버퍼의 정해진 간격에 맞춰 옮긴다.</summary>
    private void CopyRows(ReadOnlySpan<byte> source, byte* mapped, int index, int height)
    {
        int row = source.Length / height; (ulong offset, uint pitch) = _temporalFootprints[index];
        // 행마다 필요한 바이트만 옮기고 남는 간격은 그대로 둔다.
        for (int y = 0; y < height; y++) source.Slice(y * row, row).CopyTo(new Span<byte>(mapped + offset + (ulong)y * pitch, row));
    }

    /// <summary>업스케일러와 전용 텍스처를 해제한다. 호출 전에 GPU가 쉬어야 한다.</summary>
    private void DestroyTemporal()
    {
        _temporal?.Dispose(); _temporal = null; _temporalContinuous = false;
        // 다섯 텍스처를 차례로 반납한다. 만들지 않은 칸은 비어 있어 건너뛴다.
        for (int index = 0; index < _temporalTextures.Length; index++) { _temporalTextures[index]?.Dispose(); _temporalTextures[index] = null; }
        _temporalUpload?.Dispose(); _temporalUpload = null;
    }
}
