using System.Buffers.Binary;

// 원본004ae010 객체 명령과004ac9b0 Form 부모의 분기/실제 가상 인수를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>메뉴를 연 시점의 사본 대신 각 분기에서 현재 전역을 조회한다.</summary>
public sealed class ObjectCommandState
{
    /// <summary>가상+74에 전달할 현재 전체 로컬 소유자DWORD다.</summary>
    public Func<uint>? LocalOwner { get; set; }
    /// <summary>Hurt의 첫 단락에서 읽는 현재 Editor 모드다.</summary>
    public Func<bool>? Editor { get; set; }
    /// <summary>Editor가 거짓일 때만 읽는 현재 Mission 모드다.</summary>
    public Func<bool>? Mission { get; set; }
    /// <summary>원문5429b0의 현재 소유자 변경 명령이다.</summary>
    public uint OwnerCommand { get; set; } = 0x030000af;
    /// <summary>원문542a7c의 현재 Hurt 명령이다.</summary>
    public uint HurtCommand { get; set; } = 0x030000e2;
    /// <summary>원문54274c의 현재 Form 삭제 명령이다.</summary>
    public uint DestroyCommand { get; set; } = 0x03000015;
    /// <summary>원문5428b0의 현재 Form 진단 명령이다.</summary>
    public uint DescribeCommand { get; set; } = 0x0300006e;
}
/// <summary>선택된 위치에서만 요구하는 현재 월드의 실제 가상 효과다.</summary>
public sealed class ObjectCommandHooks
{
    /// <summary>현재 전체DWORD를 전달하는 실제 가상+74다.</summary>
    public Action<int, uint>? Owner { get; set; }
    /// <summary>가상+98의 signed 피해/소유자0/공격자0이다.</summary>
    public Action<int, int, uint, int>? Hit { get; set; }
    /// <summary>Form 가상+10의 실제 flags0 삭제다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>Form 가상+70 진단이며 일반 메뉴 열기로 바꾸지 않는다.</summary>
    public Action<int>? Describe { get; set; }
    /// <summary>함수 묶음은 값 복사하며 현재 상태/소유자를 공유한다.</summary>
    internal ObjectCommandHooks Copy() => (ObjectCommandHooks)MemberwiseClone();
}
/// <summary>10.78의 공통 객체 명령이며 소유자/생존 필터를 추가하지 않는다.</summary>
public sealed class RawObjectCommand
{
    /// <summary>현재 HP DWORD를 읽는 같은50BYTE 물리다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>실제 현재 모드·소유자·명령 토큰을 공유한다.</summary>
    private readonly ObjectCommandState _state;
    /// <summary>현재 가상 효과의 함수 사본이다.</summary>
    private readonly ObjectCommandHooks _hooks;
    /// <summary>PATCH의 HP DWORD 배치만 허용하며 외부 효과를 실행하지 않는다.</summary>
    public RawObjectCommand(RawSidPool pool, ObjectCommandState state, ObjectCommandHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("공통 객체 명령은10.78 전용");
        Pool = pool; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>미처리 명령에는 요구하지 않고 선택한 실제 경계만 확인한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("공통 객체 명령의 실제 가상 효과 미연결");
    /// <summary>상위6비트를 제거하고 처리1/미처리0을 반환하며 제한된 Hurt도 처리1이다.</summary>
    public uint Command(int parent, uint code)
    {
        uint command = code & 0x03ffffff;
        if (command == _state.OwnerCommand) { Need(_hooks.Owner)(parent, Need(_state.LocalOwner)()); return 1; }
        if (command == _state.HurtCommand)
        {
            if (Need(_state.Editor)() || Need(_state.Mission)())
            {
                uint hp = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(parent)[26..]); Need(_hooks.Hit)(parent, unchecked((int)(hp - 1u)), 0, 0);
            }
            return 1;
        }
        if (command == _state.DestroyCommand) { Need(_hooks.Destroy)(parent, 0); return 1; }
        if (command == _state.DescribeCommand) { Need(_hooks.Describe)(parent); return 1; }
        return 0;
    }
}
