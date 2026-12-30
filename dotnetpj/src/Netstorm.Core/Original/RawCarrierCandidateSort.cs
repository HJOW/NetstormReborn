// 운반 후보 평가기가 쓰는 원본 비교기와 CRT 정렬의 동률 순서를 복원한다.
namespace Netstorm.Core.Original;

// 후보 정렬 모듈을 담는 네임스페이스다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.
// 근거: cpppj o/RawCarrierCandidateSort.h/.cpp의 RawCarrierCandidateSort다.

// 428020은 요소의 SID 값이 아니라 qsort가 전달한 요소 주소를 SID처럼 계산한다.
// 근거: cpppj o/RawCarrierCandidateSort.h/.cpp의 RawCarrierCandidateSort다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.
public sealed class RawCarrierCandidateSort
{
    /// <summary>비교기 구간 스택의 원본 30항목 경계다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private const int StackCapacity = 30;

    /// <summary>작은 구간 선택 정렬로 바꾸는 원본 8개 경계다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private const int SmallRange = 8;

    /// <summary>매 비교마다 현재 물리 raw/용량을 읽는 동일 월드다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>같은 PATCH 물리풀을 빌린다.</summary>
    /// <param name="pool">매 비교마다 읽는 동일 월드 풀이다.</param>
    public RawCarrierCandidateSort(RawSidPool pool)
    {
        ArgumentNullException.ThrowIfNull(pool);
        if (pool.Edition != OriginalEdition.Patch1078)
        {
            throw new ArgumentException("운반 후보 정렬의 판본 오류", nameof(pool));
        }

        _pool = pool;
    }

    /// <summary>같은 실제 풀 연결을 확인한다.</summary>
    /// <returns>이 몸체가 쓰는 슬롯 풀이다.</returns>
    public RawSidPool Pool => _pool;

    /// <summary>후보 값/슬롯 정렬 의도로 고치지 않고 실제 unsigned WORD 차이를 보존한다.</summary>
    /// <param name="first">비교할 첫 SID 값이다.</param>
    /// <param name="second">비교할 둘째 SID 값이다.</param>
    /// <returns>첫 WORD에서 둘째 WORD를 뺀 값이며 둘 다 범위 밖이면 0이다.</returns>
    /// <remarks>2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가했다.
    /// 원문은 qsort 요소 주소를 SID처럼 계산하나 관리 힙에서는 호스트 주소를 재현할 수 없으므로 SID 값을 직접 해석한다.
    /// 엄격한 최소 선택(동률이면 먼저 온 후보 유지)의 의미는 보존한다.</remarks>
    public int Compare(uint first, uint second)
    {
        bool validFirst = first >= 1 && first < (uint)_pool.Capacity;
        bool validSecond = second >= 1 && second < (uint)_pool.Capacity;
        if (!validFirst && !validSecond)
        {
            return 0;
        }

        if (!validFirst)
        {
            return 1;
        }

        if (!validSecond)
        {
            return -1;
        }

        return Word(first) - Word(second);
    }

    /// <summary>같은 현재 raw+8의 unsigned WORD를 읽는다.</summary>
    /// <param name="sid">조회할 SID 값이다.</param>
    /// <returns>부호 없는 WORD 값이다.</returns>
    private int Word(uint sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(unchecked((int)sid));
        if (raw.Length < 10)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), "운반 후보 비교기의 raw WORD 범위 오류");
        }

        return raw[8] | (raw[9] << 8);
    }

    /// <summary>4e6010/4e5fa0의 폭4 정렬이다. 같은 키의 교환·pivot 이동·작은 구간 처리도 원문 순서다.</summary>
    /// <param name="candidates">정렬할 SID 값 목록이다. 같은 순서로 직접 바꾼다.</param>
    /// <remarks>2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가했다.
    /// 원본의 재귀 대신 큰 구간을 30쌍 스택에 두고 작은 구간부터 처리한다. 비교 키만 값 해석으로 바꾸고 제어 흐름은 유지한다.</remarks>
    public void Sort(IList<uint> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        if (candidates.Count < 2)
        {
            return;
        }

        if (candidates.Count > 0x3fffffff)
        {
            throw new ArgumentOutOfRangeException(nameof(candidates), "운반 후보 정렬의 32비트 폭 초과");
        }

        // 두 후보 위치를 비교기로 비교한 결과를 돌려준다.
        int CompareAt(int first, int second) => Compare(candidates[first], candidates[second]);
        // 폭4의 바이트 교환과 같은 DWORD 교환이며 비교기는 교환 뒤 현재 위치를 다시 받는다.
        void Swap(int first, int second)
        {
            if (first != second)
            {
                (candidates[first], candidates[second]) = (candidates[second], candidates[first]);
            }
        }

        var pending = new (int First, int Last)[StackCapacity];
        int depth = 0;
        int low = 0, high = candidates.Count - 1;
        // 정렬이 끝난 구간은 스택에서 다음 구간을 꺼내고, 두 구간이면 작은 쪽부터 반복한다.
        for (; ; )
        {
            if (high - low + 1 <= SmallRange)
            {
                // 4e5fa0은 엄격한 >로 최대 위치를 고른 뒤 끝과 교환하므로 동률도 회전한다.
                for (int last = high; last > low; --last)
                {
                    int maximum = low;
                    // 현재 마지막 위치까지 비교하며 SID 값은 전혀 읽지 않는다.
                    for (int probe = low + 1; probe <= last; ++probe)
                    {
                        if (CompareAt(probe, maximum) > 0)
                        {
                            maximum = probe;
                        }
                    }

                    Swap(maximum, last);
                }
            }
            else
            {
                int middle = low + ((high - low + 1) / 2);
                if (CompareAt(low, middle) > 0) Swap(low, middle);
                if (CompareAt(low, high) > 0) Swap(low, high);
                if (CompareAt(middle, high) > 0) Swap(middle, high);
                int left = low, right = high;
                // 4e6140: pivot 앞/뒤의 전진 조건과 pivot 교환 뒤 재배치를 보존한다.
                for (; ; )
                {
                    if (middle > left)
                    {
                        // pivot 전까지는 <=인 요소를 지나간다.
                        do
                        {
                            ++left;
                        } while (left < middle && CompareAt(left, middle) <= 0);
                        if (middle > left) goto ScanRight;
                    }

                    // pivot을 만났거나 지났으면 상한까지 같은 조건으로 전진한다.
                    do
                    {
                        ++left;
                    } while (left <= high && CompareAt(left, middle) <= 0);
                ScanRight:
                    // 오른쪽은 pivot 위치에서 멈추며 엄격한 >인 위치만 지나간다.
                    do
                    {
                        --right;
                    } while (right > middle && CompareAt(right, middle) > 0);
                    if (left > right) break;
                    Swap(left, right);
                    if (middle == right) middle = left;
                }

                ++right;
                if (middle < right)
                {
                    // pivot 오른쪽 동률 구간의 끝을 제외한다.
                    do
                    {
                        --right;
                    } while (right > middle && CompareAt(right, middle) == 0);
                    if (middle < right) goto PartitionDone;
                }

                // pivot 왼쪽도 같은 키를 제외하되 low는 다시 비교하지 않는다.
                do
                {
                    --right;
                } while (right > low && CompareAt(right, middle) == 0);
            PartitionDone:
                // 현재 큰 구간만 저장한다. 원문의 signed 길이 비교를 요소 인덱스로 표현한다.
                void Push(int first, int last)
                {
                    if (depth == pending.Length) throw new InvalidOperationException("운반 후보 정렬의 구간 스택 초과");
                    pending[depth++] = (first, last);
                }

                if (right - low >= high - left)
                {
                    if (low < right) Push(low, right);
                    if (left < high) { low = left; continue; }
                }
                else
                {
                    if (left < high) Push(left, high);
                    if (low < right) { high = right; continue; }
                }
            }

            if (depth == 0) break;
            (low, high) = pending[--depth];
        }
    }
}
