using System.Buffers.Binary;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 CursorBitmapTests 형식이 있다.
namespace Netstorm.Assets.Tests;

/// <summary>원본 커서의 네 픽셀 조합, 행 순서, 핫스팟과 손상 데이터 거부를 검사한다.</summary>
public sealed class CursorBitmapTests
{
    /// <summary>검정·흰색·투명·반전이 같은 행에 들어 있는 작은 원본 형식 커서.</summary>
    private static byte[] Fixture()
    {
        var data = new byte[68];
        BinaryPrimitives.WriteUInt16LittleEndian(data, 3);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(2), 1);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4), 40);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(8), 8);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(12), 4);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(16), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(18), 1);
        data[48] = data[49] = data[50] = 255;
        // DIB는 아래 행부터 저장한다. 위 행 앞 네 픽셀에 네 가지 조합을 배치한다.
        data[56] = 0x50;
        data[60] = 255;
        data[64] = 0x30;
        return data;
    }

    /// <summary>투명과 반전을 구분하며 아래 행을 위 행으로 오인하지 않는다.</summary>
    [Fact]
    public void Parse_PreservesFourPixelModesAndHotspot()
    {
        CursorBitmap cursor = CursorBitmap.Parse(Fixture());
        Assert.Equal((8, 2, 3, 1), (cursor.Width, cursor.Height, cursor.HotX, cursor.HotY));
        Assert.Equal(new byte[] { 0x9f, 0 }, cursor.Data);
        Assert.Equal(new byte[] { 0xcf, 0 }, cursor.Mask);
    }

    /// <summary>잘린 데이터와 그림 밖 핫스팟을 거부한다.</summary>
    [Fact]
    public void Parse_RejectsTruncationAndInvalidHotspot()
    {
        byte[] bytes = Fixture();
        Assert.Throws<InvalidDataException>(() => CursorBitmap.Parse(bytes.AsSpan(0, 50)));
        Assert.Throws<InvalidDataException>(() => CursorBitmap.Parse(bytes.AsSpan(0, 67)));
        bytes[0] = 8;
        Assert.Throws<InvalidDataException>(() => CursorBitmap.Parse(bytes));
    }

    /// <summary>
    /// 동봉된 원본 커서 리소스 18개(그림 번호 3~20)의 크기와 핫스팟을 확인한다.
    /// 핫스팟은 원본 실행 파일의 RT_CURSOR 머리말 값이며 5·6·7·8·20 은 실행 중 커서와의 픽셀 대조로도 확인했다.
    /// 2026-10-10: 다섯 개에서 원본 커서 표 전체로 넓혔다.
    /// </summary>
    /// <param name="resource">그림 리소스 번호 (RT_CURSOR)</param>
    /// <param name="hotX">핫스팟 x</param>
    /// <param name="hotY">핫스팟 y</param>
    [Theory]
    [InlineData(3, 15, 14)]
    [InlineData(4, 16, 15)]
    [InlineData(5, 16, 16)]
    [InlineData(6, 16, 16)]
    [InlineData(7, 16, 16)]
    [InlineData(8, 10, 6)]
    [InlineData(9, 16, 10)]
    [InlineData(10, 16, 15)]
    [InlineData(11, 16, 16)]
    [InlineData(12, 16, 16)]
    [InlineData(13, 16, 15)]
    [InlineData(14, 16, 16)]
    [InlineData(15, 16, 15)]
    [InlineData(16, 16, 16)]
    [InlineData(17, 15, 13)]
    [InlineData(18, 12, 9)]
    [InlineData(19, 15, 15)]
    [InlineData(20, 16, 16)]
    public void OriginalResources_KeepTheirDimensionsAndHotspots(int resource, int hotX, int hotY)
    {
        CursorBitmap cursor = CursorBitmap.Parse(File.ReadAllBytes(OriginalData.RequireFile($"cursors/RT_CURSOR_{resource}.bin")));
        Assert.Equal((32, 32, hotX, hotY), (cursor.Width, cursor.Height, cursor.HotX, cursor.HotY));
        Assert.Equal(128, cursor.Data.Length);
        Assert.Equal(128, cursor.Mask.Length);
    }
}
