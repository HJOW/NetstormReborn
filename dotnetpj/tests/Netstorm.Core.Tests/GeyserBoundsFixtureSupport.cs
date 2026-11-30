using System.Buffers.Binary;
using Netstorm.Core.Original;

// 두 원문 fixture가 공유하는 입력 프레임/기록 형식만 구성하고 범위를 계산하지 않는다.
namespace Netstorm.Core.Tests;

/// <summary>기대값과 구별한 실제188TYPE/프레임·WORD/DWORD 입력 지원이다.</summary>
internal static class GeyserBoundsFixtureSupport
{
    /// <summary>원문DWORD 문자열을 문화권에 관계없이 같은 순서로 직렬화한다.</summary>
    internal static string Words(params uint[] values) => string.Join(',', values.Select(value => value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    /// <summary>입력BYTE/WORD/DWORD의 지정 폭만 기록한다.</summary>
    internal static void Put(Span<byte> raw, int offset, uint value, int width = 4)
    {
        if (width == 1) raw[offset] = unchecked((byte)value); else if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], unchecked((ushort)value)); else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    }
    /// <summary>실제 패턴이 조회할 방향A~P/변형0~10의 명시 입력과 두 TYPE 발자국을 준비한다.</summary>
    internal static RiftTypeFrames[] Frames(OriginalTypeRecord[] types, int footX, int footY, bool missing, byte flags = 0)
    {
        RiftTypeFrames[] frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(); List<RiftFrameCode> codes = [];
        if (!missing)
        {
            // 각 현재 방향의 입력 코드만 만들며 실제 탐색은 CanonDecoder가 수행한다.
            for (byte side = (byte)'A'; side <= (byte)'P'; side++)
            {
                // 원문이 준비한 실제 variation0~10을 그대로 공급한다.
                for (byte number = 0; number < 11; number++) codes.Add(new(side, (byte)'P', number, flags));
            }
        }
        // 진단 효과가 선택할 두 타입 모두 동일 입력을 가진다.
        foreach (int type in new[] { 107, 108 }) { types[type].FootX = footX; types[type].FootY = footY; frames[type] = new(codes); }
        return frames;
    }
}
