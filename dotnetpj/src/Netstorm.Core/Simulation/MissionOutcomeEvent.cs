using Netstorm.Core.Original;

namespace Netstorm.Core.Simulation; // 미션 사건의 현재 안내 관문과 잠금 수명을 연결한다.

/// <summary>미션 사건이 필요한 시점마다 읽는 실제 안내 효과다.</summary>
public sealed class MissionOutcomeEventHooks
{
    /// <summary>현재 미션의 데모 접두 여부다.</summary>
    public required Func<uint> Demo { get; init; }
    /// <summary>현재 Tell 차단 값이다.</summary>
    public required Func<uint> TellBlocked { get; init; }
    /// <summary>현재 섹션을 실행하고 존재 여부를 돌려준다.</summary>
    public required Func<string, bool> Section { get; init; }
    /// <summary>섹션이 존재할 때 현재 일시 팝업을 닫는다.</summary>
    public required Action CloseTransient { get; init; }
    /// <summary>섹션이 존재할 때 미션의 실제 가상 효과를 실행한다.</summary>
    public required Action OnSection { get; init; }
}

/// <summary>원본 미션의 단일 사건과 잠금 확정 순서다.</summary>
public static class MissionOutcomeEvent
{
    /// <summary>조건과 기존 잠금을 먼저 확인하고 안내 관문이 열렸을 때만 잠금을 확정한다.</summary>
    /// <param name="latch">원본 사건의 같은 DWORD 잠금이다.</param>
    /// <param name="condition">현재 사건의 판정 결과다.</param>
    /// <param name="name">데모 접두 없는 원본 섹션 이름이다.</param>
    /// <param name="hooks">현재 미션의 실제 안내 조회와 효과다.</param>
    /// <returns>이 호출이 사건을 처리하고 잠금을 썼으면 참이다.</returns>
    public static bool Execute(UIntBox latch, bool condition, string name, MissionOutcomeEventHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(latch);
        if (!condition || latch.Value != 0) return false;
        ArgumentNullException.ThrowIfNull(hooks);
        string section = (hooks.Demo() != 0 ? "Demo" : "") + name;
        if (hooks.TellBlocked() != 0) return false;
        if (hooks.Section(section)) { hooks.CloseTransient(); hooks.OnSection(); }
        latch.Value = 1; return true;
    }
}
