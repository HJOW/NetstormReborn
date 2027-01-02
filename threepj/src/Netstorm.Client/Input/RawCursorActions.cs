using Netstorm.Core.Original;

// 커서 잠금·해제·회전을 같은 현재 전역과 실제 미리보기 경계에 연결한다.
namespace Netstorm.Client.Input;

/// <summary>커서 동작이 도달한 위치에서만 요구하는 실제 하위 장치다.</summary>
public sealed class CursorActionHooks
{
    /// <summary>현재 커서 표시를 활성화하거나 비활성화한다.</summary>
    public Action<uint>? Activate { get; set; }
    /// <summary>실제 하드웨어 커서 번호를 선택한다.</summary>
    public Action<uint>? SelectCursor { get; set; }
    /// <summary>현재 미리보기 목록을 생성하거나 재사용한다.</summary>
    public Action? CreatePreviews { get; set; }
    /// <summary>현재 회전 음향을 재생한다.</summary>
    public Action<string>? Sound { get; set; }
    /// <summary>현재 미리보기 부모와 타입의 사정거리 프로세스를 제거한다.</summary>
    public Action<int, uint>? RemoveRange { get; set; }
    /// <summary>현재 첫 미리보기에 사정거리 프로세스를 만든다.</summary>
    public Func<int, uint, uint>? CreateRange { get; set; }
    /// <summary>원문의 함수 객체 값 보관처럼 연결 목록을 복사한다.</summary>
    internal CursorActionHooks Copy() => (CursorActionHooks)MemberwiseClone();
}

/// <summary>cpppj/src/client/RawCursorActions.cpp의 10.78 커서 중첩 잠금·해제·회전 본체다.</summary>
public sealed class RawCursorActions
{
    /// <summary>현재 논리 TYPE의 그룹을 매번 읽는 188칸 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 잠금·방향·선택 타입과 Gump 전역이다.</summary>
    private readonly CursorDropState _drop;
    /// <summary>현재 논리 TYPE와 첫 미리보기의 같은 수명 전역이다.</summary>
    private readonly CursorLifecycleState _lifecycle;
    /// <summary>회전의 현재 Wind 특별 TYPE다.</summary>
    private readonly Func<uint> _specialType;
    /// <summary>회전 시 제거할 현재 사정거리 프로세스 타입이다.</summary>
    private readonly Func<uint> _rangeType;
    /// <summary>도달한 효과만 실행할 장기 장치다.</summary>
    private readonly CursorActionHooks _hooks;
    /// <summary>같은 현재 TYPE·커서·수명과 장치 참조를 보관한다.</summary>
    public RawCursorActions(IReadOnlyList<OriginalTypeRecord> types, CursorDropState drop, CursorLifecycleState lifecycle, Func<uint> specialType, Func<uint> rangeType, CursorActionHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(drop); ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(specialType); ArgumentNullException.ThrowIfNull(rangeType); ArgumentNullException.ThrowIfNull(hooks);
        if (types.Count != 188) throw new ArgumentException("커서 동작 10.78 TYPE 계약 오류", nameof(types));
        _types = types; _drop = drop; _lifecycle = lifecycle; _specialType = specialType; _rangeType = rangeType; _hooks = hooks.Copy();
    }
    /// <summary>실제로 도달한 필수 효과가 없으면 그 위치에서 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("실제 커서 잠금/회전 경계 미연결");
    /// <summary>최초 잠금에서만 표시를 끄고 필요할 때 기본 커서를 선택한 뒤 현재 깊이를 증가한다.</summary>
    public void Lock(uint skipCursor)
    {
        if (_drop.LockDepth == 0) { Need(_hooks.Activate)(0); if (skipCursor == 0) Need(_hooks.SelectCursor)(1); }
        _drop.LockDepth = unchecked(_drop.LockDepth + 1);
    }
    /// <summary>현재 DWORD 깊이를 줄이고 0이면 실제 미리보기와 현재 Gump 커서를 갱신한다.</summary>
    public void Unlock()
    {
        _drop.LockDepth = unchecked(_drop.LockDepth - 1);
        if (_drop.LockDepth == 0) { Need(_hooks.CreatePreviews)(); Need(_hooks.SelectCursor)(_drop.LegalGump != 0 ? 3u : 2u); }
    }
    /// <summary>원문의 signed 방향 보정과 음향·잠금·미리보기·사정거리 순서를 실행한다.</summary>
    public void Rotate(int step)
    {
        if (_drop.LockDepth == 0) { Need(_hooks.Activate)(0); Need(_hooks.SelectCursor)(1); }
        _drop.LockDepth = unchecked(_drop.LockDepth + 1);
        uint direction = unchecked(_drop.Direction + 8u + (uint)step) & 0x80000007u;
        if (unchecked((int)direction) < 0) direction = unchecked(((direction - 1u) | 0xfffffff8u) + 1u);
        _drop.Direction = direction; Need(_hooks.Sound)("rotatepiece.wav"); _drop.LockDepth = unchecked(_drop.LockDepth - 1);
        if (_drop.LockDepth == 0) { Need(_hooks.CreatePreviews)(); Need(_hooks.SelectCursor)(_drop.LegalGump != 0 ? 3u : 2u); }
        if (_lifecycle.AbstractType >= _types.Count) throw new ArgumentOutOfRangeException(nameof(_lifecycle), "커서 회전 현재 TYPE 범위");
        if (_types[(int)_lifecycle.AbstractType].Group == 1 || _drop.Type == _specialType())
        {
            Need(_hooks.RemoveRange)(RawCursorLifecycle.PreviewSid(_lifecycle.Previews[0]), _rangeType());
            _drop.CursorGump = Need(_hooks.CreateRange)(RawCursorLifecycle.PreviewSid(_lifecycle.Previews[0]), 0);
        }
    }
}
