using System.Buffers.Binary;

// 현재 부모와 실제 Form 사슬의 원문 free/void 검사를 제공한다.
namespace Netstorm.Core.Original;

/// <summary>RawCheckingDiagnostics.h의004ad730이며 생성·공격·상태 변경을 실행하지 않는다.</summary>
public static class RawCheckingDiagnostics
{
    /// <summary>자산 부모와 비자산 Form의 현재 free/void만 검사한다. dead는 허용하며 손상/순환은 명시 오류다.</summary>
    public static bool CheckRawObjectForms(RawSidPool pool, int parent)
    {
        ReadOnlySpan<byte> raw = pool.Slot(parent);
        if (raw[10] <= 69 || (raw[11] & 5) != 0) return false;
        int next = BinaryPrimitives.ReadUInt16LittleEndian(raw[6..]), guard = 0;
        // 매번 실제 next WORD를 읽고 전체 물리 슬롯 수보다 긴 순환만 거부한다.
        while (next != 0)
        {
            if (next >= pool.Capacity || ++guard > pool.Capacity) throw new InvalidOperationException("checkForms 실제 물리 범위 밖/순환 체인");
            ReadOnlySpan<byte> child = pool.Slot(next);
            if ((child[11] & 5) != 0 || child[10] > 69) return false;
            next = BinaryPrimitives.ReadUInt16LittleEndian(child[4..]);
        }
        return true;
    }

    /// <summary>원문 ftol signed64 절삭처럼 유한 범위 밖은 0을 반환한다.</summary>
    private static int Integer(double value)
    {
        if (!double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0) return 0;
        return unchecked((int)(uint)(long)value);
    }

    /// <summary>원문 0041d770류가 float 경계에 0.999989986f를 더한 뒤 int→float→int로 저장하는 값을 계산한다.</summary>
    private static int StoredInteger(float value, bool upper)
    {
        // 상한 좌표를 올림처럼 처리하려고 더하는 1보다 조금 작은 값이다.
        const float UpperBias = 0.9999899864196777F;
        int first = Integer((double)value + (upper ? (double)UpperBias : 0.0));
        return Integer((float)first);
    }

    /// <summary>원본 0046b830 case1의 0041def0(flags0) 호출처럼 footprint 안 noIsland 소유자 불일치를 검사한다.</summary>
    /// <param name="pool">현재 SID 풀이다.</param>
    /// <param name="hash">현재 셀별 머리 SID 해시다.</param>
    /// <param name="types">현재 TYPE 표다.</param>
    /// <param name="parent">검사하는 Gun 부모 SID다.</param>
    /// <param name="footprint">부모의 float 발자국이다.</param>
    /// <param name="checking">원문 checking 현재 값이다.</param>
    /// <param name="noIslandType">현재 noIsland TYPE 번호다.</param>
    /// <param name="assertion">불일치 줄 번호(0xad)를 받을 진단 장치다. null이면 원문 예외를 낸다.</param>
    /// <remarks>2026-12-18 2.268에서 RawCampaignGunQueries 이식에 필요한 원문 검사 본체를 추가했다. 근거: cpppj src/o/RawCheckingDiagnostics.h의 DiagnoseRawGunIslandOwners다.</remarks>
    public static void DiagnoseRawGunIslandOwners(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types,
        int parent, SquidFootprint footprint, RawCheckingFlag checking, uint noIslandType, Action<uint>? assertion = null)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(checking);
        if (!checking) return;
        var finder = new RawSquidFinder(pool, hash, types);
        var area = new SquidSearchArea(StoredInteger(footprint.Left, false), StoredInteger(footprint.Top, false),
            StoredInteger(footprint.Right, true), StoredInteger(footprint.Bottom, true));
        int current = finder.Begin(area, 0);
        // 영역 객체 중 소유자가 다른 noIsland 객체가 있으면 진단을 알린다.
        while (current != 0)
        {
            if (pool.Slot(current)[10] == noIslandType && checking && pool.Slot(current)[34] != pool.Slot(parent)[34])
            {
                if (assertion is null) throw new InvalidOperationException("Gunprocess.cpp 0xad noIsland 원문 진단 미연결");
                assertion(0xad);
            }
            current = finder.Next();
        }
    }
}
