using System.Buffers.Binary;

// 건설 환불6ch·취소2fh 형식과 현재 예측 조각의 전체 삭제를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>취소 수신이 빌리는 같은 실제 물리/현재 Canon 역할이며 World 소유권을 만들지 않는다.</summary>
public sealed class ConstructionFailureWorld
{
    /// <summary>현재 후보와 삭제가 공유하는 실제 SID 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>현재 후보를 찾는 같은 공간 해시다.</summary>
    public RawSquidHash Hash { get; }
    /// <summary>칸마다 발자국을 다시 읽는 현재 TYPE 표다.</summary>
    public IReadOnlyList<OriginalTypeRecord> Types { get; }
    /// <summary>진입에서 선택하는 같은 프레임 메타다.</summary>
    public IReadOnlyList<PriestPlainCanonType> Frames { get; }
    /// <summary>실제 호출자가 준비한 같은 여덟 역할 저장소다.</summary>
    public ReadOnlyMemory<uint> PatternTypes { get; }
    /// <summary>각 후보에서 비교하는 현재 받침 TYPE다.</summary>
    public Func<uint> NoIslandType { get; }
    /// <summary>같은 Client의 현재 Canon checking/진단 장치다.</summary>
    public CanonDecoderDiagnostics? Diagnostics { get; }
    /// <summary>원문 참조와 span8의 관리 코드 계약만 확인하고 게임값을 조회/초기화하지 않는다.</summary>
    public ConstructionFailureWorld(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<PriestPlainCanonType> frames, ReadOnlyMemory<uint> patternTypes, Func<uint> noIslandType, CanonDecoderDiagnostics? diagnostics = null)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(noIslandType);
        if (patternTypes.Length != 8) throw new ArgumentException("건설 취소 Canon 역할8개 필요", nameof(patternTypes));
        Pool = pool; Hash = hash; Types = types; Frames = frames; PatternTypes = patternTypes; NoIslandType = noIslandType; Diagnostics = diagnostics;
    }
}

/// <summary>RawConstructionFailurePackets.cpp의 원문 폭·현재 후보/TYPE 재조회와 삭제 flags8을 보존한다.</summary>
public static class RawConstructionFailurePackets
{
    /// <summary>실제11BYTE 환불 패킷을 패딩 없이 쓰고 signed 금액 비트를 보존한다.</summary>
    public static byte[] WriteMoney(ConstructionMoneyNotice notice)
    {
        byte[] packet = [1, 0x6c, 11, 0, notice.Player, notice.Source, notice.Kind, 0, 0, 0, 0]; BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(7), notice.Amount); return packet;
    }
    /// <summary>실제15BYTE 취소 패킷에 원래 float 비트와 하위 BYTE 세 인자를 쓴다.</summary>
    public static byte[] WriteReject(ConstructionRejectNotice notice)
    {
        byte[] packet = [1, 0x2f, 15, 0, 0, 0, 0, 0, 0, 0, 0, 0, notice.Type, notice.Argument, notice.Direction]; BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(4), notice.X); BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(8), notice.Y); return packet;
    }
    /// <summary>칸마다 모든 matching abstract를 현재 일반 finder와 실제 삭제 가상으로 정리한다.</summary>
    public static void ReceiveReject(ReadOnlySpan<byte> packet, ConstructionFailureWorld world, Action<int, uint>? destroy)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (packet.Length < 15 || world.Pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("건설 취소의 실제 PATCH15BYTE 계약", nameof(packet));
        uint type = packet[12];
        if (type >= world.Types.Count || type >= world.Frames.Count) throw new ArgumentOutOfRangeException(nameof(packet), "건설 취소 현재 TYPE 범위");
        PriestPlainCanonType meta = world.Frames[(int)type]; CanonDecoder decoder = CanonTypeDecoder.DecodeCanonType(meta.Frames, meta.DefaultFrame, world.PatternTypes.Span, new(type, packet[13], packet[14], BinaryPrimitives.ReadSingleLittleEndian(packet[4..]), BinaryPrimitives.ReadSingleLittleEndian(packet[8..]), false), world.Pool.Edition, world.Diagnostics);
        // 각 현재 칸에서 현재 TYPE 발자국과 일반 flags0 finder를 선택한다.
        for (; decoder.Valid(); decoder.Advance())
        {
            OriginalTypeRecord record = world.Types[(int)type]; SquidSearchArea area = RawConstructionClear.CellArea(decoder.X(), decoder.Y(), record.FootX, record.FootY); var finder = new RawSquidFinder(world.Pool, world.Hash, world.Types);
            // 삭제가 현재 슬롯/체인을 바꿔도 finder가 미리 잡은 다음 후보까지 계속한다.
            for (int sid = finder.Begin(area); sid != 0; sid = finder.Next())
            {
                ReadOnlySpan<byte> raw = world.Pool.Slot(sid);
                if ((raw[40] & 1) != 0 && (raw[10] == type || raw[10] == world.NoIslandType()))
                {
                    if (destroy is null) throw new InvalidOperationException("건설 취소의 실제 삭제 가상 미연결");
                    destroy(sid, 8);
                }
            }
        }
    }
}
