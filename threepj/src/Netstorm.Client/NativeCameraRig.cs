using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 카메라의 실제 Spring과 공통 프로세스 수명을 연결한다.
namespace Netstorm.Client;

/// <summary>카메라 Rig가 빌리는 현재 전역과 갱신 예약이다.</summary>
public sealed class NativeCameraRigGlobals
{
    /// <summary>같은 실제 메타 투영 카메라다.</summary>
    public required MetaProjectionCamera Camera { get; init; }
    /// <summary>현재 게임 시간 조회다.</summary>
    public required Func<double> Now { get; init; }
    /// <summary>현재 빠른 이동 선택 조회다.</summary>
    public required Func<uint> Fast { get; init; }
    /// <summary>같은 실제 메타 표시 갱신 예약이다.</summary>
    public required UIntBox Refresh { get; init; }
    /// <summary>같은 실제 메타 장면 재구성 예약이다.</summary>
    public required UIntBox Rebuild { get; init; }
}

/// <summary>선택한 카메라 분모와 원본 진단 장치다.</summary>
public sealed class NativeCameraRigHooks
{
    /// <summary>현재 Renderer의 실제 분모를 선택한다.</summary>
    public Action<int>? Denominator { get; init; }
    /// <summary>원본 진단의 표현식·파일·줄을 소비한다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
}

/// <summary>원본 카메라 높이 Spring과 실제 프로세스 수명을 보유한다.</summary>
public sealed class NativeCameraRig : SquidProcess
{
    /// <summary>원본 내장 Spring과 프로세스 필드다.</summary>
    private readonly byte[] _fields = new byte[0x70];
    /// <summary>같은 실제 카메라·시계·예약이다.</summary>
    private readonly NativeCameraRigGlobals _globals;
    /// <summary>현재 분모와 진단 장치다.</summary>
    private readonly NativeCameraRigHooks _hooks;
    /// <summary>프로세스 반납 여부다.</summary>
    private bool _disposed;

    /// <summary>부착 전 높이·목표를 초기화하고 같은 실제 카메라의 애니메이터 수를 늘린다.</summary>
    public NativeCameraRig(float initial, float target, NativeCameraRigGlobals globals, NativeCameraRigHooks hooks)
    {
        _globals = globals ?? throw new ArgumentNullException(nameof(globals)); _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
        Put(8, 0); Put(4, 0); Put(0, 0x501ae8); Spring().Initialize();
        Put(0x1c, 0); Put(0x10, 0); Put(0x20, 0); Put(0x14, 0);
        Put(0x24, BitConverter.SingleToUInt32Bits(initial)); Put(0x18, BitConverter.SingleToUInt32Bits(initial));
        Spring().Target(0, 0, target, 8); _globals.Camera.Animating = unchecked(_globals.Camera.Animating + 1);
        if (_globals.Camera.Animating == 0) (_hooks.Assertion ?? throw new InvalidOperationException("CameraRig 실제 진단 미연결"))("animating != 0", ".\\Animator3d.cpp", 0x17f);
    }

    /// <summary>선택한 실제 필드의 DWORD를 읽는다.</summary>
    private uint Read(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(_fields.AsSpan(offset, 4));
    /// <summary>선택한 실제 필드의 DWORD를 쓴다.</summary>
    private void Put(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(_fields.AsSpan(offset, 4), value);
    /// <summary>현재 필드와 시각·빠른 이동·카메라 높이를 같은 Spring에 빌린다.</summary>
    private NativeSpring3d Spring() => new(_fields.AsMemory(0x10, 0x5c), _globals.Now, _globals.Fast, () => _globals.Camera.Height);
    /// <summary>현재 원본 필드를 수정 없이 빌린다.</summary>
    public ReadOnlyMemory<byte> Fields => _fields;
    /// <summary>실제 부착 직후 같은 Form과 부모를 원본 필드에 기록한다.</summary>
    public override void OnAttached() { Put(4, unchecked((uint)Form())); Put(8, unchecked((uint)Parent())); }
    /// <summary>기존 Rig의 현재 위치를 보존하고 높이 목표만 다시 선택한다.</summary>
    public void Target(float target) => Spring().Target(0, 0, target, 8);
    /// <summary>원본의 빈 프로세스 통지다.</summary>
    public override void Notify(uint ev, uint info, uint value) { }

    /// <summary>완료 관문 뒤 Spring·기존 높이의 분모·새 높이를 원본 순서로 적용한다.</summary>
    public override void RunFrame()
    {
        if ((Read(0x28) & 0x60000000u) == 0x60000000u)
        {
            _globals.Refresh.Value = unchecked(_globals.Refresh.Value + 1);
            (Host() ?? throw new InvalidOperationException("CameraRig 실제 프로세스 Host 미연결")).Kill(this, 0);
            return;
        }
        if (Spring().Advance()) _globals.Rebuild.Value = unchecked(_globals.Rebuild.Value + 1);
        (_hooks.Denominator ?? throw new InvalidOperationException("CameraRig 실제 분모 미연결"))(NativeMetaProjection.Denominator(_globals.Camera));
        _globals.Camera.Height = BitConverter.UInt32BitsToSingle(Read(0x24));
    }

    /// <summary>같은 카메라의 현재 수를 감소시키고 감김을 진단한 뒤 프로세스를 반납한다.</summary>
    public override void Dispose()
    {
        if (_disposed) return;
        _disposed = true; _globals.Camera.Animating = unchecked(_globals.Camera.Animating - 1);
        if (_globals.Camera.Animating == uint.MaxValue) (_hooks.Assertion ?? throw new InvalidOperationException("CameraRig 실제 진단 미연결"))("animating != 0xFFFFFFFF", ".\\Animator3d.cpp", 0x185);
        base.Dispose();
    }
}
