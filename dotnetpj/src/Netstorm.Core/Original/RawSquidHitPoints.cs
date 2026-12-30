// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawSquidHitPoints 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>
/// 일반 자산의 HP 를 raw 슬롯에 쓰는 몸체(원본 SetRawSquidHitPoints, 004adca0 ↔ CD 004aed20).
/// 패치판은 26 번 자리에 signed DWORD, CD 는 signed WORD 를 쓴다.
/// 근거: cpppj/src/o/RawSquidHitPoints.cpp (W03 삭제·수명 여덟째 조각, 2026-10-21).
/// </summary>
public static class RawSquidHitPoints
{
    /// <summary>슬롯 안 HP 필드의 위치.</summary>
    private const int HealthOffset = 26;

    /// <summary>
    /// 일반 자식의 HP 를 현재 raw 슬롯에 쓴다. 10.78 은 signed DWORD 를 쓴다.
    /// </summary>
    /// <param name="pool">대상 슬롯 풀.</param>
    /// <param name="sid">대상 슬롯 번호.</param>
    /// <param name="value">쓸 HP 값.</param>
    public static void Set(RawSidPool pool, int sid, int value)
    {
        ArgumentNullException.ThrowIfNull(pool);
        Span<byte> raw = pool.AllocatedBytes(sid);
        // 현재 판본의 하위DWORD/WORD만 써 인접 stale BYTE를 보존한다
        uint bits = unchecked((uint)value);
        int width = pool.Edition == OriginalEdition.Patch1078 ? 4 : 2;
        // 판본의 HP 폭만큼 낮은 바이트부터 쓴다.
        for (int i = 0; i < width; i++)
        {
            raw[HealthOffset + i] = (byte)(bits >> (i * 8));
        }
    }
}
