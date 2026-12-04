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
}
