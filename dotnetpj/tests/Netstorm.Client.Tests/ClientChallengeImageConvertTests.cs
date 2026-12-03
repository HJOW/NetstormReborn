using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 같은 CS 이미지 배열의 변환과 부분 실패를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 bitmap과 shape의 소유 순서 및 원문 진단을 검증한다.</summary>
public sealed class ClientChallengeImageConvertTests
{
    /// <summary>이미지 헤더의 DWORD를 읽는다.</summary>
    private static uint Word(byte[] image, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(offset));
    /// <summary>이미지 헤더의 DWORD를 쓴다.</summary>
    private static void Put(byte[] image, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(offset), value);

    /// <summary>crop 결과 shape만 같은 CS 배열에 남기고 임시 bitmap을 반납한다.</summary>
    [Fact]
    public void ConvertOwnsCroppedShapeAndReleasesBitmap()
    {
        var owner = new ClientChallengeGlobals(); byte[] header = new byte[20]; byte[] pixels = [1, 2, 0, 0, 0, 0];
        var reference = new RawImage(); reference.Convert(new TerrainBitmapInput(3, 2, (byte[])pixels.Clone()), true);
        owner.ConvertImage(header, new TerrainBitmapImage(3, 2, pixels), true, null);
        Assert.Equal((0u, 2u, 2u, 1u, reference.ShapeSize()), (Word(header, 0), Word(header, 4), Word(header, 8), Word(header, 12), Word(header, 16)));
        Assert.Throws<InvalidOperationException>(() => owner.ArrayBytes(1));
        Assert.Equal(reference.Shape().ToArray(), owner.ArrayBytes(2).ToArray());
        owner.ClearArray(header); Assert.Throws<InvalidOperationException>(() => owner.ArrayBytes(2));
    }

    /// <summary>기존 bitmap 진단이 복귀하면 기존 두 토큰을 선행 반납하지 않는다.</summary>
    [Fact]
    public void ExistingBitmapAssertsAndPreservesOldAllocations()
    {
        var owner = new ClientChallengeGlobals(); byte[] header = new byte[20]; uint oldBits = owner.AllocateArray(1), oldShape = owner.AllocateArray(1);
        Put(header, 0, oldBits); Put(header, 4, oldShape); var calls = new List<(string, uint)>();
        owner.ConvertImage(header, new TerrainBitmapImage(1, 1, [7]), false, (expression, line) => calls.Add((expression, line)));
        Assert.Equal(("imageBits == NULL", 0x40u), Assert.Single(calls));
        Assert.Equal(1, owner.ArrayBytes(oldBits).Length); Assert.Equal(1, owner.ArrayBytes(oldShape).Length);
        Assert.Equal(0u, Word(header, 0)); Assert.NotEqual(oldShape, Word(header, 4));
    }

    /// <summary>변환에 실패해도 앞서 등록한 bitmap과 헤더 크기는 보존한다.</summary>
    [Fact]
    public void InvalidBitmapKeepsEarlierAllocationAndHeader()
    {
        var owner = new ClientChallengeGlobals(); byte[] header = new byte[20];
        Assert.Throws<ArgumentException>(() => owner.ConvertImage(header, new TerrainBitmapImage(2, 2, [1, 2, 3]), false, null));
        Assert.Equal((1u, 0u, 2u, 2u), (Word(header, 0), Word(header, 4), Word(header, 8), Word(header, 12)));
        Assert.Equal(new byte[] { 1, 2, 3 }, owner.ArrayBytes(1).ToArray());
        owner.ClearArray(header);
    }

    /// <summary>기존 bitmap 진단 장치가 없으면 새 할당 전에 실패한다.</summary>
    [Fact]
    public void MissingDiagnosticFailsBeforeMutation()
    {
        var owner = new ClientChallengeGlobals(); byte[] header = new byte[20]; uint bits = owner.AllocateArray(1); Put(header, 0, bits);
        Assert.Throws<InvalidOperationException>(() => owner.ConvertImage(header, new TerrainBitmapImage(1, 1, [1]), false, null));
        Assert.Equal(bits, Word(header, 0)); Assert.Equal(1, owner.ArrayBytes(bits).Length);
    }
}
