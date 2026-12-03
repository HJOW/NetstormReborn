using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 현재 CS 배열에 원본 bitmap 변환 결과를 소유시킨다.
namespace Netstorm.Client;

/// <summary>참가자 그림의 실제 bitmap과 shape 변환을 장기 CS에 연결한다.</summary>
public sealed partial class ClientChallengeGlobals
{
    /// <summary>입력 bitmap을 현재 CS 배열과 원본 crop/RLE shape로 변환한다.</summary>
    public void ConvertImage(Memory<byte> target, TerrainBitmapImage bitmap, bool crop, Action<string, uint>? assertion)
    {
        if (ImageWord(target, 0) != 0)
            (assertion ?? throw new InvalidOperationException("CS Image 변환의 실제 진단 미연결"))("imageBits == NULL", 0x40);
        byte[] pixels = bitmap.Pixels;
        uint bits = AllocateArray(pixels.Length);
        ImageWord(target, 0, bits); ImageWord(target, 8, unchecked((uint)bitmap.Width)); ImageWord(target, 12, unchecked((uint)bitmap.Height));
        CopyImageBytes(ArrayBytes(bits), pixels, unchecked((uint)pixels.Length));
        var image = new RawImage(); image.Convert(new TerrainBitmapInput(bitmap.Width, bitmap.Height, pixels), crop);
        ImageWord(target, 16, image.ShapeSize());
        uint shape = AllocateArray(ImageLength(ImageWord(target, 16))); ImageWord(target, 4, shape);
        CopyImageBytes(ArrayBytes(shape), image.Shape().ToArray(), ImageWord(target, 16));
        ImageWord(target, 8, unchecked((uint)image.Width())); ImageWord(target, 12, unchecked((uint)image.Height()));
        uint currentBits = ImageWord(target, 0);
        if (currentBits != 0 && !_arrays.Remove(currentBits)) throw new InvalidOperationException("CS Image 변환의 실제 bitmap free 미등록");
        ImageWord(target, 0, 0);
    }
}
