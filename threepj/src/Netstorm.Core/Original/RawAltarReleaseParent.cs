// 제단 해방의 저장된 다이스와 현재 진단·공간 효과의 순서를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>제단 해방 부모가 선택하는 실제 조회·진단·공간 장치다.</summary>
public sealed class AltarReleaseParentHooks
{
    /// <summary>진단 전에 제단 위치의 다이스를 조회한다.</summary>
    public Func<int, int>? FindDais { get; set; }
    /// <summary>호출할 때마다 제단의 현재 방향을 읽는다.</summary>
    public Func<int, int>? Direction { get; set; }
    /// <summary>금지 방향의 원본 진단을 전달한다.</summary>
    public Action<string, string, uint>? Assertion { get; set; }
    /// <summary>저장한 다이스가 현재 풀 범위에 있는지 판정한다.</summary>
    public Func<int, bool>? Valid { get; set; }
    /// <summary>유효한 다이스의 사제를 해방한다.</summary>
    public Action<int>? Release { get; set; }
    /// <summary>제단을 기존 공간에서 제거한다.</summary>
    public Action<int, uint>? Unpop { get; set; }
    /// <summary>현재 제단의 P 프레임을 표시 통지 없이 쓴다.</summary>
    public Action<int>? PlainP { get; set; }
    /// <summary>제단을 현재 프레임으로 다시 배치한다.</summary>
    public Action<int, uint>? Repop { get; set; }
}

/// <summary>패치판 제단 해방 부모의 선택된 장치와 호출 순서다.</summary>
public static class RawAltarReleaseParent
{
    /// <summary>실제로 선택된 장치만 요구하며 앞선 효과를 되돌리지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate
        => hook ?? throw new InvalidOperationException("제단 해방 부모의 선택된 실제 장치 미연결");

    /// <summary>저장한 다이스를 해방한 뒤 제단의 현재 P 프레임과 공간을 복구한다.</summary>
    public static void Run(int altar, RawCheckingFlag checking, AltarReleaseParentHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(checking);
        ArgumentNullException.ThrowIfNull(hooks);
        int dais = Need(hooks.FindDais)(altar);
        if (checking.IsEnabled && (Need(hooks.Direction)(altar) == 12 || Need(hooks.Direction)(altar) == 11))
            Need(hooks.Assertion)("!isInvisibleFrame() && !isSacrifice()", @".\Dais.cpp", 0x578);
        if (Need(hooks.Valid)(dais)) Need(hooks.Release)(dais);
        Need(hooks.Unpop)(altar, 0);
        Need(hooks.PlainP)(altar);
        Need(hooks.Repop)(altar, 0);
    }
}
