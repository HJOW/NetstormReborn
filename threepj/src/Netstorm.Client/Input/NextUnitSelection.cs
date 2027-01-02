using Netstorm.Core.Original;

// 원본 N 키의 다음 이동 유닛 검색과 선택/카메라/정지 순서를 같은 실제 풀에 적용한다.
namespace Netstorm.Client.Input;

// 이동 가능 TYPE의 실제 물리 순서와 입력 부모의 호출 순서를 공유한다.
public sealed class NextUnitSelectionHooks
{
    /// <summary>검색 전 소유자를 캡처하고 가운데 이동 뒤 정지를 새로 읽는다. 원문 localOwner·paused다.</summary>
    /// <remarks>사용법은 검색 시작과 가운데 이동 뒤 정지 판정 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? LocalOwner { get; init; }

    /// <summary>검색 전 소유자를 캡처하고 가운데 이동 뒤 정지를 새로 읽는다. 원문 localOwner·paused다.</summary>
    /// <remarks>사용법은 검색 시작과 가운데 이동 뒤 정지 판정 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? Paused { get; init; }

    /// <summary>004d5c90의 세 DWORD를 생략하지 않는다.</summary>
    /// <remarks>사용법은 후보 확정 때마다 강제 선택·활성화 값과 함께 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, uint, uint>? Select { get; init; }

    /// <summary>00433ba0을 첫 선택 성공 여부와 무관하게 호출한다.</summary>
    /// <remarks>사용법은 후보 확정 뒤 항상 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Center { get; init; }

    /// <summary>Shift 비영 값일 때 실제 004da6b0(candidate,1)을 호출한다.</summary>
    /// <remarks>사용법은 다중 선택 갈래에서만 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, uint>? Multiple { get; init; }
}

// 004da880의 현재 기본 선택 뒤 검색→한 번 순환→선택/가운데/정지/후속 선택이다.
public static class NextUnitSelection
{
    /// <summary>도달한 실제 장치만 요구한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="callback">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 각 분기에서 실제 효과를 내기 직전에 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("다음 유닛 선택의 실제 장치 미연결");

    /// <summary>현재 풀 슬롯의 비정렬 DWORD를 읽는다.</summary>
    /// <param name="pool">같은 실제 10.78 풀이다.</param>
    /// <param name="sid">읽을 현재 DWORD SID다.</param>
    /// <returns>같은 슬롯의 실제 물리다.</returns>
    /// <remarks>사용법은 후보의 필드 조회마다 호출한다. 넓은 DWORD를 WORD로 조용히 접지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static ReadOnlySpan<byte> Raw(RawSidPool pool, uint sid)
    {
        if (sid == 0 || sid >= (uint)pool.Capacity || sid > ushort.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(sid), "다음 유닛 선택의 현재 SID 물리 범위");
        return pool.Slot(unchecked((int)sid));
    }

    /// <summary>현재 TYPE의 이동 가능 여부를 호출 시점마다 다시 읽는다.</summary>
    /// <param name="pool">같은 실제 10.78 풀이다.</param>
    /// <param name="types">같은 실제 188TYPE 표다.</param>
    /// <param name="sid">조회할 현재 DWORD SID다.</param>
    /// <returns>이동 가능 TYPE이면 참이다.</returns>
    /// <remarks>사용법은 후보 판정마다 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static bool Mobile(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, uint sid)
    {
        uint type = Raw(pool, sid)[10];
        if (type >= (uint)types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "다음 유닛 선택의 현재 TYPE 범위");
        return (types[(int)type].Flags2 & 0x30000u) != 0;
    }

    /// <summary>원본은 정지 중에도 검색과 첫 선택/가운데 이동을 수행한다.</summary>
    /// <param name="pool">같은 실제 10.78 풀이다.</param>
    /// <param name="types">같은 실제 188TYPE 표다.</param>
    /// <param name="selected">현재 선택 SID이며 같은 장기 선택 owner를 호출자가 보관한다.</param>
    /// <param name="add">Shift 다중 선택 값이며 비영이면 다중 갈래를 탄다.</param>
    /// <param name="hooks">선택·가운데·정지·다중의 실제 장치다.</param>
    /// <remarks>사용법은 N 키와 Ctrl+F5에서 호출한다. 원본 iterator의 상한은 검색 시작 때 저장하고 free 슬롯만 건너뛴다. 2026-12-07 H-1f3a3c에서 추가됐고 cpppj/src/client/NextUnitSelection.cpp와 같다.</remarks>
    public static void SelectNextMovingUnit(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, ref uint selected, uint add, NextUnitSelectionHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188)
            throw new ArgumentException("다음 유닛 선택의 10.78 풀/TYPE 계약 오류", nameof(types));
        uint previous = selected;
        // 앞선 선택이 해제된 슬롯이면 원문처럼 0에서 다시 시작한다.
        if (previous != 0 && (Raw(pool, previous)[11] & 1u) != 0) previous = 0;
        uint owner = Need(hooks.LocalOwner)();
        int end = pool.Capacity;
        // 0040eb40과 같은 선행 증가·free 건너뛰기다.
        static uint Advance(RawSidPool pool, uint sid, int end)
        {
            sid++;
            // 비어 있는 슬롯을 건너뛰어 다음에 쓰이는 SID를 찾는다.
            while (sid < (uint)end && (Raw(pool, sid)[11] & 1u) != 0) sid++;
            return sid;
        }
        // 소유자 BYTE와 캡처한 전체 DWORD를 비교하고 실패하면 다음 후보를 읽는다.
        uint Find(uint sid)
        {
            // 소유자가 같고 이동할 수 있는 다음 유닛을 끝까지 찾는다.
            while (sid != 0 && sid < (uint)pool.Capacity)
            {
                if (Raw(pool, sid)[34] == owner && Mobile(pool, types, sid)) return sid;
                sid = Advance(pool, sid, end);
            }
            return 0;
        }
        uint candidate = Find(Advance(pool, 1, end));
        if (previous != 0)
        {
            candidate = Advance(pool, previous, end);
            candidate = Find(candidate);
        }
        if (candidate == 0)
        {
            candidate = Advance(pool, 1, end);
            candidate = Find(candidate);
        }
        if (candidate == 0) return;
        Need(hooks.Select)(candidate, 0, 1);
        Need(hooks.Center)(candidate);
        if (Need(hooks.Paused)() != 0) return;
        if (add != 0)
        {
            if (!Mobile(pool, types, candidate)) return;
            if (selected != 0 && (Raw(pool, selected)[11] & 1u) == 0 && Mobile(pool, types, selected))
            {
                Need(hooks.Multiple)(candidate, 1);
                return;
            }
        }
        Need(hooks.Select)(candidate, 0, 1);
    }
}
