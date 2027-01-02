using System.Buffers.Binary;

// 원본 의식 선택 패킷의 현재 내용물 교체 순서를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>10.78 의식 선택 수신에서 기존 선택을 지우고 현재 요청 종류를 부착한다.</summary>
public static class RawRitualChoice
{
    /// <summary>현재 패킷과 같은 풀의 내용물 검색·생성·가상 삭제를 사용한다.</summary>
    public static void Receive(RawSidPool pool, ContainedFinderState state, RawContainedCreate create,
        ReadOnlyMemory<byte> packet, Action<int, uint>? destroy)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(create);
        if (pool.Edition != OriginalEdition.Patch1078 || !ReferenceEquals(create.Pool, pool) || packet.Length < 10)
            throw new ArgumentException("의식 선택의 10.78 동일 풀과 10BYTE 필요");
        int parent = BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[4..]);
        if ((pool.Slot(parent)[11] & 1) != 0) return;
        var finder = new RawContainedFinder(pool, state);
        // 탐색기는 다음 링크를 삭제 전에 저장하고 각 현재 후보의 선택 비트를 검사한다.
        for (int form = finder.Begin(parent); form != 0; form = finder.Next())
        {
            if ((pool.Slot(form)[20] & 4) == 0) continue;
            pool.AllocatedBytes(form)[22] = 1;
            (destroy ?? throw new InvalidOperationException("의식 선택의 실제 가상 삭제 미연결"))(form, 0);
        }
        uint kind = BinaryPrimitives.ReadUInt32LittleEndian(packet.Span[6..]);
        _ = create.Create(parent, kind, 0, 4, 0, 1);
    }
}
