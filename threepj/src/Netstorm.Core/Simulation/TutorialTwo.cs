using Netstorm.Core.Original;

namespace Netstorm.Core.Simulation; // 원본 튜토리얼 2의 현재 단계와 게임 상태를 함께 판정한다.

/// <summary>튜토리얼 2가 빌리는 현재 옵션·타입·회수 제한이다.</summary>
public sealed class TutorialTwoState
{
    /// <summary>실제 전투 옵션 바이트 표다.</summary>
    public required Memory<byte> BattleOptions { get; init; }
    /// <summary>실제 회수 금지 DWORD다.</summary>
    public required IntBox DenySalvage { get; init; }
    /// <summary>현재 워크샾 타입이다.</summary>
    public required Func<uint> WorkshopType { get; init; }
    /// <summary>현재 선 디스크 발사기 타입이다.</summary>
    public required Func<uint> ArcherType { get; init; }
    /// <summary>현재 회수 완료 명령이다.</summary>
    public required Func<uint> SalvageCommand { get; init; }
    /// <summary>실제 세션을 빌릴 때 판정 전 수명을 확인한다. 독립 검사는 생략한다.</summary>
    public Action? RequireCurrent { get; init; }
}

/// <summary>튜토리얼 2의 현재 시계·선택·생산·안내 장치다.</summary>
public sealed class TutorialTwoHooks
{
    /// <summary>현재 게임 시각이다.</summary>
    public required Func<double> GameSeconds { get; init; }
    /// <summary>실제 공급 범위를 갱신한다.</summary>
    public required Action RefreshEnergyRange { get; init; }
    /// <summary>현재 선택 SID를 읽는다.</summary>
    public required Func<uint> Selected { get; init; }
    /// <summary>현재 생산 목록의 타입 존재를 읽는다.</summary>
    public required Func<uint, bool> ProductionContains { get; init; }
    /// <summary>현재 선택을 원본 방식으로 초기화한다.</summary>
    public required Action ResetSelection { get; init; }
    /// <summary>초기화 뒤 현재 선택을 해제한다.</summary>
    public required Action ClearSelection { get; init; }
    /// <summary>현재 미션 섹션 창을 표시한다.</summary>
    public required Func<string, bool> Tell { get; init; }
    /// <summary>표시된 창 뒤 일시 팝업을 닫는다.</summary>
    public required Action CloseTransient { get; init; }
}

/// <summary>10.78 Secret Workshop의 A~H 원본 단계 조건이다.</summary>
public sealed class TutorialTwo
{
    /// <summary>현재 선택 SID를 읽는 원본 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 선택 타입의 부류 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 현재 생산 장부와 허용 표다.</summary>
    private readonly TotalMade _made;
    /// <summary>현재 미션 단계·예약·정지 소유자다.</summary>
    private readonly MissionFrameGate _gate;
    /// <summary>현재 옵션과 타입 조회다.</summary>
    private readonly TutorialTwoState _state;
    /// <summary>실제 화면과 생산의 하위 장치다.</summary>
    private readonly TutorialTwoHooks _hooks;

    /// <summary>같은 원본 풀·장부·게이트와 필수 외부 장치를 연결한다.</summary>
    public TutorialTwo(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, TotalMade made, MissionFrameGate gate, TutorialTwoState state, TutorialTwoHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(made);
        ArgumentNullException.ThrowIfNull(gate); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || state.BattleOptions.Length < 5 || state.DenySalvage is null ||
            state.WorkshopType is null || state.ArcherType is null || state.SalvageCommand is null || hooks.GameSeconds is null ||
            hooks.RefreshEnergyRange is null || hooks.Selected is null || hooks.ProductionContains is null || hooks.ResetSelection is null ||
            hooks.ClearSelection is null || hooks.Tell is null || hooks.CloseTransient is null)
            throw new ArgumentException("튜토리얼 2의 현재 원본 자료 또는 장치 누락");
        _pool = pool; _types = types; _made = made; _gate = gate; _state = state; _hooks = hooks;
    }

    /// <summary>첫 선택이 비영이면 현재 선택을 다시 읽고 실제 타입의 신전 부류를 검사한다.</summary>
    private bool TempleSelected()
    {
        if (_hooks.Selected() == 0) return false;
        uint selected = _hooks.Selected();
        if (selected > ushort.MaxValue || selected >= _pool.Capacity) throw new ArgumentOutOfRangeException(nameof(selected));
        int type = _pool.Slot((int)selected)[10];
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(selected));
        return (_types[type].Flags2 & 0x200u) != 0;
    }

    /// <summary>단계 전진이 거부되어도 원본의 선택 초기화와 해제를 순서대로 실행한다.</summary>
    private void ClearSelection() { _hooks.ResetSelection(); _hooks.ClearSelection(); }

    /// <summary>입력 당시의 한 단계만 처리하고 원본 반환값 0을 돌려준다.</summary>
    /// <param name="input">현재 원본 입력 코드다.</param>
    public uint Handle(uint input)
    {
        _state.RequireCurrent?.Invoke();
        MissionFrameGateState mission = _gate.State;
        switch (mission.Stage)
        {
            case 'A':
                _state.BattleOptions.Span[4] = 0; _state.BattleOptions.Span[2] = 2; _hooks.RefreshEnergyRange();
                if (_made.BuiltForGenus(0x200) > 0) _ = _gate.Advance();
                break;
            case 'B':
                _made.Allow(unchecked((int)_state.WorkshopType()), 1);
                if (_made.BuiltForGenus(0x4000) > 0) { _ = _gate.Advance(); ClearSelection(); }
                break;
            case 'C':
                if (TempleSelected())
                {
                    if (mission.TimerSeconds == 0) mission.TimerSeconds = _hooks.GameSeconds() + 2.0;
                    else if (mission.TimerSeconds <= _hooks.GameSeconds())
                    {
                        if (_hooks.Tell("NotVortex")) { _hooks.CloseTransient(); _gate.PauseForDialog(); }
                        ClearSelection();
                    }
                }
                if (_hooks.ProductionContains(_state.ArcherType())) _ = _gate.Advance();
                break;
            case 'D':
                if (unchecked((int)_made.Built(unchecked((int)_state.ArcherType()))) > 0) _ = _gate.Advance();
                break;
            case 'E':
                if (unchecked((int)_made.Built(unchecked((int)_state.ArcherType()))) > 1) { _ = _gate.Advance(); ClearSelection(); }
                break;
            case 'F':
                if (mission.TimerSeconds == 0) { if (TempleSelected()) mission.TimerSeconds = _hooks.GameSeconds() + 4.0; }
                else if (mission.TimerSeconds <= _hooks.GameSeconds()) { _ = _gate.Advance(); ClearSelection(); }
                break;
            case 'G':
                if (unchecked((int)_made.Built(unchecked((int)_state.ArcherType()))) > 3) { _ = _gate.Advance(); ClearSelection(); mission.TimerSeconds = 0; }
                break;
            case 'H':
                _state.DenySalvage.Value = 0;
                if (mission.TimerSeconds == 0) { if ((input & 0x03ffffffu) == _state.SalvageCommand()) mission.TimerSeconds = _hooks.GameSeconds() + 2.0; }
                else if (mission.TimerSeconds <= _hooks.GameSeconds()) _ = _gate.Advance();
                break;
        }
        return 0;
    }
}
