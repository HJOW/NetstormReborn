using System.Buffers.Binary;

// 크랩 내용물 이동 수신의 현재 슬롯·패킷 재조회 순서를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>10.78 크랩 수신이 같은 내용물을 떼어 현재 부모에 부착하고 표시·소리를 실행한다.</summary>
public static class RawCarrierStealReceive
{
    /// <summary>실제 삭제가 아닌 기존 Form의 Unpop·부착·미리보기와 음향을 순서대로 호출한다.</summary>
    public static void Receive(RawSidPool pool, ReadOnlyMemory<byte> packet,
        Action<int, uint>? detach, Action<int, int, uint>? attach, Action<int>? preview, Action? sound)
    {
        ArgumentNullException.ThrowIfNull(pool);
        if (pool.Edition != OriginalEdition.Patch1078 || packet.Length < 8) throw new ArgumentException("크랩 수신의 10.78 풀과 8BYTE 필요");
        int content = BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[6..]);
        if ((pool.Slot(content)[11] & 1) != 0 || (pool.Slot(BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[4..]))[11] & 1) != 0) return;
        (detach ?? throw new InvalidOperationException("크랩 내용물의 실제 분리 미연결"))(content, 0);
        (attach ?? throw new InvalidOperationException("크랩 내용물의 실제 부착 미연결"))(content, BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[4..]), 0);
        (preview ?? throw new InvalidOperationException("크랩 내용물의 실제 미리보기 미연결"))(BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[4..]));
        (sound ?? throw new InvalidOperationException("크랩의 실제 전역 음향 미연결"))();
    }
}
