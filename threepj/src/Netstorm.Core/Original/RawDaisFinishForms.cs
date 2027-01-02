using System.Buffers.Binary;

// 다이스 삭제 시 제단의 실제 프로세스 중 희생 완료 사건을 순회한다.
namespace Netstorm.Core.Original;

/// <summary>제단에 부착된 Regular·SharedRegular 24를 같은 Host에서 찾는다.</summary>
public static class RawDaisFinishForms
{
    /// <summary>각 후보의 다음 링크를 먼저 저장하고 현재 프로세스 역할과 사건을 다시 읽는다. 프로세스가 아닌 Form(TYPE 10 미만의 화면 부품 등)은 건너뛴다.</summary>
    /// <remarks>2026-12-25 DN 2.472에서 건너뛰게 고쳤다. 원본 순회기의 가상 필터(0x503ac4 → 0x425e80 → 0x4b1bf0)는 TYPE이 10 이상이고 프로세스 끝보다 작을 때만 1을 돌려준다.
    /// 그전에는 예외로 옮겨, 제단에 메뉴나 비용 표시가 붙은 채 희생이 끝나면 게임이 종료됐다.</remarks>
    public static void Run(RawSidPool pool, SquidProcessHost host, int dais, int altar,
        Func<uint> regularType, Func<uint> sharedType, Action<int>? finish)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(regularType); ArgumentNullException.ThrowIfNull(sharedType);
        if (!ReferenceEquals(pool, host.Pool())) throw new ArgumentException("다이스 완료의 같은 Host 풀 필요");
        int current = BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(altar)[6..]);
        var visited = new HashSet<int>();
        // 각 완료 효과가 링크나 역할을 바꿔도 선행 저장한 다음 SID로 이동한다.
        while (current != 0)
        {
            if (current >= pool.Capacity || !visited.Add(current)) throw new InvalidOperationException("다이스 제단 프로세스 체인 손상");
            ReadOnlySpan<byte> raw = pool.Slot(current);
            int next = BinaryPrimitives.ReadUInt16LittleEndian(raw[4..]);
            byte type = raw[10];
            if (type >= 10 && type <= 69 && type < host.ProcessTypeEnd())
            {
                SquidProcess process = host.FromForm(current) ?? throw new InvalidOperationException("다이스 제단 실제 Kernel 프로세스 누락");
                if (pool.Slot(process.Form())[10] == regularType() || pool.Slot(process.Form())[10] == sharedType())
                {
                    if (process is not RegularProcess regular) throw new InvalidOperationException("다이스 제단 실제 Regular 필드 미복원");
                    if (regular.Event() == 24) (finish ?? throw new InvalidOperationException("다이스 제단 희생 완료 미연결"))(dais);
                }
            }
            current = next;
        }
    }
}
