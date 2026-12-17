using System.Buffers.Binary;

// 운반체가 서 있는 다리 프레임의 실제 위험 표시를 현재 지면에서 조회한다.
namespace Netstorm.Core.Original;

/// <summary>10.78 크랩 정기와 운반체 낙하가 공유하는 위험 칸 판정이다.</summary>
public static class RawCarrierNeedsEscape
{
    /// <summary>원본 0.9999F 보정과 signed64 절삭 뒤 하위 signed32를 보존한다.</summary>
    private static int Cell(float value)
    {
        double adjusted = (double)value + (double)0.9999f;
        if (!double.IsFinite(adjusted) || adjusted < -9223372036854775808d || adjusted >= 9223372036854775808d)
            return 0;
        return unchecked((int)(uint)(long)adjusted);
    }

    /// <summary>현재 256×256 지면의 다리 TYPE과 현재 프레임 코드의 위험 비트 0x20을 반환한다.</summary>
    /// <param name="pool">지면 SID와 같은 실제 풀이다.</param>
    /// <param name="types">현재 188개 TYPE이다.</param>
    /// <param name="frames">현재 188개 프레임 코드표다.</param>
    /// <param name="surface">현재 256×256 지면 SID 표다.</param>
    /// <param name="x">현재 논리 X 좌표다.</param>
    /// <param name="y">현재 논리 Y 좌표다.</param>
    public static uint Check(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types,
        IReadOnlyList<RiftTypeFrames> frames, ReadOnlySpan<ushort> surface, float x, float y)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(frames);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != 188 || surface.Length != 65536)
            throw new ArgumentException("운반체 위험 칸의 10.78 풀·현재 TYPE·프레임·지면 크기 오류");
        int ix = Cell(x), iy = Cell(y);
        if (ix < 0 || iy < 0 || ix >= 256 || iy >= 256) return 0;
        int sid = surface[iy * 256 + ix];
        if (sid == 0) return 0;
        ReadOnlySpan<byte> raw = pool.Slot(sid);
        int type = raw[10];
        if (type >= types.Count) throw new ArgumentOutOfRangeException(nameof(surface), "운반체 위험 칸의 현재 TYPE 범위 오류");
        if ((types[type].Flags2 & 4) == 0) return 0;
        uint frame = BinaryPrimitives.ReadUInt32LittleEndian(raw[36..]);
        IReadOnlyList<RiftFrameCode> codes = frames[type].Codes;
        if (frame >= codes.Count) throw new ArgumentOutOfRangeException(nameof(surface), "운반체 위험 칸의 현재 프레임 범위 오류");
        return (uint)(codes[(int)frame].Flags & 0x20);
    }
}
