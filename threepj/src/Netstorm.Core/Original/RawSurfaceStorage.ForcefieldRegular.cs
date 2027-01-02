// RawSurfaceRitual.cpp의 보호막 정기만 같은 장기 물리와 현재 실제 효과에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>Session 교체 뒤에도 보존하는 보호막 정기 본체/현재 사제 역할이다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>현재 사제 TYPE와 checking 주소를 보유하는 같은 장기 상태다.</summary>
    private readonly ForcefieldRegularState _forcefieldState = new();
    /// <summary>현재 풀/해시/TYPE와 실제 Frame/삭제를 빌리는 단일 정기 본체다.</summary>
    private RawForcefieldRegular? _forcefieldRegular;
    /// <summary>원문 signed int 좌표 절삭의 정상 범위를 먼저 확인한다.</summary>
    private static int ForcefieldCell(float value)
    {
        if (!float.IsFinite(value) || (double)value < -2147483648.0 || (double)value >= 2147483648.0) throw new ArgumentOutOfRangeException(nameof(value), "다이스 삭제의 사각형 절삭 범위");
        return (int)value;
    }
    /// <summary>같은 현재 TYPE별 시작 단계와 실제 finder의 첫 일치/원래 float 절삭을 사용한다.</summary>
    private int FindForcefieldPriestType(float px, float py, uint type)
    {
        int x = ForcefieldCell(px), y = ForcefieldCell(py); if (type >= Types.Count) throw new ArgumentOutOfRangeException(nameof(type), "다이스 삭제의 현재 typed 조회 TYPE 범위");
        var finder = new RawSquidFinder(Pool, Hash, Types);
        // 표면/다리 TYPE만 단계0에서 시작하며 다른 TYPE는 실제 일반 해시부터 조회한다.
        for (int current = finder.Begin(new(x, y, x, y), (Types[(int)type].Flags2 & 6) == 0 ? 1u : 0u); current != 0; current = finder.Next())
            if (Pool.Slot(current)[10] == type) return current;
        return 0;
    }
    /// <summary>현재 역할/진단을 연결하고 실제 선택 전에는 프레임/삭제·finder를 실행하지 않는다.</summary>
    public RawForcefieldRegular ForcefieldRegular()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("보호막의 실제 Native 장치 미연결");
        if (_forcefieldRegular is null)
        {
            _forcefieldState.SharedPriestType = GameAux().PriestTypeBox; _forcefieldState.Debug = Checking();
            _forcefieldRegular = new(Pool, Hash, Types, _forcefieldState, new()
            {
                Advance = (parent, delta, flags) => { new RawFrameAdvance(Pool, Frames, FrameExecutor()).Advance(parent, delta, flags); },
                Destroy = (parent, flags) => { DestroyAsset(parent, flags); }, Assertion = AssertDisplay, FindTypeAt = FindForcefieldPriestType,
            });
        }
        _forcefieldState.Debug = Checking(); return _forcefieldRegular;
    }
}
