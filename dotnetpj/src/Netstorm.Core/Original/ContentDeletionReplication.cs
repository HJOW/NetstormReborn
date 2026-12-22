// 원격 전투의 내용물 삭제에서 서버의 선지급 억제 표시를 같은 삭제 패킷으로 전달한다.
namespace Netstorm.Core.Original;

/// <summary>
/// 벌프가 결정을 바닥에 내려놓는 삭제는 서버에서 지급하지 않는데(+22=1), 원본 삭제 패킷은 이 값을 싣지 않아
/// 상대에게 200 SP가 더해졌다. 삭제 플래그의 빈 상위 비트에 표시를 실어 보내고 수신 쪽이 삭제 전에 복원한다.
/// </summary>
/// <remarks>근거: cpppj/src/client/ContentDeletionReplication.h(CP1522). 11.01의 삭제 플래그 의미 확장이며
/// 패킷 길이·형식은 그대로다. 2026-12-22 2.376에서 DN-CP1522-1로 추가했다.</remarks>
public static class ContentDeletionReplication
{
    /// <summary>삭제 WORD의 4000 비트로 전달되는 억제 표식이다. 최근 삭제 표식의 하위 4비트와 겹치지 않는다.</summary>
    public const uint ContentPaidDeletion = 0x40000000u;

    /// <summary>10.78 내용물 Form의 가상표 기록값이다.</summary>
    private const uint PatchContentVtable = 0x512208u;

    /// <summary>슬롯 안 선지급 억제 표시의 위치다.</summary>
    private const int PaidOffset = 22;

    /// <summary>현재 가상표로 10.78의 내용물만 고른다. 다른 자산의 같은 위치를 지급 표시로 읽지 않는다.</summary>
    private static bool IsReplicatedContent(RawSidPool pool, int sid)
        => pool.Edition == OriginalEdition.Patch1078
            && System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(pool.Slot(sid)) == PatchContentVtable;

    /// <summary>서버에서 아직 반납되지 않은 내용물의 억제 표시를 삭제 플래그에 덧붙인다.</summary>
    /// <param name="pool">삭제하는 쪽의 객체 풀이다.</param>
    /// <param name="sid">삭제하는 객체 번호다.</param>
    /// <param name="flags">원래 삭제 플래그다.</param>
    /// <returns>억제된 내용물이면 표식을 더한 플래그, 아니면 원래 값이다.</returns>
    public static uint DeletionFlags(RawSidPool pool, int sid, uint flags)
        => IsReplicatedContent(pool, sid) && pool.Slot(sid)[PaidOffset] != 0 ? flags | ContentPaidDeletion : flags;

    /// <summary>원격 삭제 직전에 서버의 억제 표시를 복원한다. 표식이 없으면 원래 지급 판정을 유지한다.</summary>
    /// <param name="pool">수신한 쪽의 객체 풀이다.</param>
    /// <param name="sid">삭제할 객체 번호다.</param>
    /// <param name="flags">수신한 삭제 플래그다.</param>
    public static void RestorePaid(RawSidPool pool, int sid, uint flags)
    {
        if ((flags & ContentPaidDeletion) != 0 && IsReplicatedContent(pool, sid)) pool.AllocatedBytes(sid)[PaidOffset] = 1;
    }
}
