using System.Buffers.Binary;

// cpppj/src/client/ClientChallengeImages.cpp의 이미지 복사와 장기 Animator TYPE을 제공한다.
namespace Netstorm.Client;

/// <summary>현재 CS가 소유한 이미지 배열의 원문 복사 순서를 유지한다.</summary>
public sealed partial class ClientChallengeGlobals
{
    /// <summary>참가자 섬의 현재 TYPE이다. CS 기록 초기화와 독립이다.</summary>
    public uint ParticipantType { get; set; } = 108;
    /// <summary>섬 애니메이터의 현재 프로세스 TYPE이다.</summary>
    public uint IslandAnimatorType { get; set; } = 52;
    /// <summary>카메라 애니메이터의 현재 프로세스 TYPE이다.</summary>
    public uint CameraAnimatorType { get; set; } = 53;

    /// <summary>선택한 현재 이미지 DWORD를 원문 바이트 순서로 읽는다.</summary>
    private static uint ImageWord(ReadOnlyMemory<byte> image, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(image.Span.Slice(offset, 4));
    /// <summary>선택한 현재 이미지 DWORD만 변경한다.</summary>
    private static void ImageWord(Memory<byte> image, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(image.Span.Slice(offset, 4), value);
    /// <summary>호스트에서 표현 가능한 실제 배열 길이를 얻는다.</summary>
    private static int ImageLength(uint length) => checked((int)length);

    /// <summary>DWORD를 먼저 복사하고 남은 바이트를 차례로 복사해 실패 이전의 쓰기를 유지한다.</summary>
    private static void CopyImageBytes(Memory<byte> target, ReadOnlyMemory<byte> source, uint length)
    {
        int offset = 0;
        // 원본 DWORD 단위 복사는 각 읽기가 성공한 뒤 같은 위치에 기록한다.
        for (uint words = length >> 2; words != 0; words--, offset += 4)
            BinaryPrimitives.WriteUInt32LittleEndian(target.Span.Slice(offset, 4), BinaryPrimitives.ReadUInt32LittleEndian(source.Span.Slice(offset, 4)));
        // 나머지 바이트도 선행한 쓰기를 되돌리지 않고 순서대로 복사한다.
        for (uint bytes = length & 3; bytes != 0; bytes--, offset++) target.Span[offset] = source.Span[offset];
    }

    /// <summary>대상을 먼저 비우고 현재 원본 이미지의 비트맵과 셰이프를 독립 할당으로 복사한다.</summary>
    /// <param name="target">같은 소유자의 실제 20바이트 대상 헤더다.</param>
    /// <param name="source">복사할 현재 20바이트 원본 헤더다. 자기 복사도 허용한다.</param>
    /// <param name="assertion">원본의 복귀 가능한 Image.cpp 진단이다.</param>
    public void CopyImage(Memory<byte> target, ReadOnlyMemory<byte> source, Action<string, uint>? assertion)
    {
        ClearArray(target);
        ImageWord(target, 8, ImageWord(source, 8)); ImageWord(target, 12, ImageWord(source, 12));
        if (ImageWord(source, 0) != 0)
        {
            uint width = ImageWord(source, 8), height = ImageWord(source, 12);
            if (ImageWord(target, 0) != 0)
                (assertion ?? throw new InvalidOperationException("CS Image 복사의 실제 진단 미연결"))("imageBits == NULL", 0x37);
            uint length = unchecked(width * height), token = AllocateArray(ImageLength(length));
            ImageWord(target, 12, height); ImageWord(target, 0, token); ImageWord(target, 8, width);
            ReadOnlyMemory<byte> input = ArrayBytes(ImageWord(source, 0)); Memory<byte> output = ArrayBytes(token);
            CopyImageBytes(output, input, length);
        }
        if (ImageWord(source, 4) != 0)
        {
            uint length = ImageWord(source, 16); ImageWord(target, 16, length);
            if (unchecked((int)length) > 0)
            {
                uint token = AllocateArray(ImageLength(length)), currentLength = ImageWord(target, 16);
                ImageWord(target, 4, token);
                ReadOnlyMemory<byte> input = ArrayBytes(ImageWord(source, 4)); Memory<byte> output = ArrayBytes(token);
                CopyImageBytes(output, input, currentLength);
            }
        }
    }
}
