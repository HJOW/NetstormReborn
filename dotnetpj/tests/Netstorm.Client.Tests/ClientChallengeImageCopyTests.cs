using System.Buffers.Binary;
using Netstorm.Client;

// CS 이미지 할당과 실패 순서를 실제 장기 소유자에 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>Rig가 빌릴 이미지 깊은 복사와 반납 계약을 검증한다.</summary>
public sealed class ClientChallengeImageCopyTests
{
    /// <summary>이미지 헤더의 DWORD를 쓴다.</summary>
    private static void Put(byte[] image, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(offset), value);
    /// <summary>이미지 헤더의 DWORD를 읽는다.</summary>
    private static uint Word(byte[] image, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(offset));

    /// <summary>두 기존 할당을 반납한 다음 원본 비트맵과 셰이프를 독립 복사한다.</summary>
    [Fact]
    public void CopyOwnsIndependentBitmapAndShape()
    {
        var owner = new ClientChallengeGlobals(); byte[] source = new byte[20], target = new byte[20];
        uint bits = owner.AllocateArray(6), shape = owner.AllocateArray(7), oldBits = owner.AllocateArray(1), oldShape = owner.AllocateArray(1);
        new byte[] { 1, 2, 3, 4, 5, 6 }.CopyTo(owner.ArrayBytes(bits));
        new byte[] { 7, 8, 9, 10, 11, 12, 13 }.CopyTo(owner.ArrayBytes(shape));
        Put(source, 0, bits); Put(source, 4, shape); Put(source, 8, 3); Put(source, 12, 2); Put(source, 16, 7);
        Put(target, 0, oldBits); Put(target, 4, oldShape); owner.CopyImage(target, source, null);
        Assert.Throws<InvalidOperationException>(() => owner.ArrayBytes(oldBits));
        Assert.Throws<InvalidOperationException>(() => owner.ArrayBytes(oldShape));
        uint copiedBits = Word(target, 0), copiedShape = Word(target, 4);
        Assert.NotEqual(bits, copiedBits); Assert.NotEqual(shape, copiedShape);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, owner.ArrayBytes(copiedBits).ToArray());
        Assert.Equal(new byte[] { 7, 8, 9, 10, 11, 12, 13 }, owner.ArrayBytes(copiedShape).ToArray());
        Assert.Equal((3u, 2u, 7u), (Word(target, 8), Word(target, 12), Word(target, 16)));
        owner.ArrayBytes(bits).Span[0] = 99; Assert.Equal(1, owner.ArrayBytes(copiedBits).Span[0]);
        owner.ClearArray(target); Assert.Throws<InvalidOperationException>(() => owner.ArrayBytes(copiedBits));
        Assert.Throws<InvalidOperationException>(() => owner.ArrayBytes(copiedShape)); Assert.Equal(7u, Word(target, 16));
    }

    /// <summary>자기 복사는 먼저 비운 현재 헤더를 다시 읽으며 셰이프 크기만 보존한다.</summary>
    [Fact]
    public void SelfCopyClearsCurrentPointersBeforeReadingSource()
    {
        var owner = new ClientChallengeGlobals(); byte[] image = new byte[20];
        uint bits = owner.AllocateArray(2), shape = owner.AllocateArray(3);
        Put(image, 0, bits); Put(image, 4, shape); Put(image, 8, 2); Put(image, 12, 1); Put(image, 16, 3);
        owner.CopyImage(image, image, null);
        Assert.Equal((0u, 0u, 0u, 0u, 3u), (Word(image, 0), Word(image, 4), Word(image, 8), Word(image, 12), Word(image, 16)));
        Assert.Throws<InvalidOperationException>(() => owner.ArrayBytes(bits)); Assert.Throws<InvalidOperationException>(() => owner.ArrayBytes(shape));
    }

    /// <summary>부호 있는 셰이프 크기가 양수가 아니면 크기만 쓰고 배열을 확보하지 않는다.</summary>
    [Fact]
    public void NegativeShapeSizePreservesSizeWithoutAllocation()
    {
        var owner = new ClientChallengeGlobals(); byte[] source = new byte[20], target = new byte[20];
        uint shape = owner.AllocateArray(1); Put(source, 4, shape); Put(source, 8, 4); Put(source, 12, 5); Put(source, 16, uint.MaxValue);
        owner.CopyImage(target, source, null);
        Assert.Equal((0u, 0u, 4u, 5u, uint.MaxValue), (Word(target, 0), Word(target, 4), Word(target, 8), Word(target, 12), Word(target, 16)));
        Assert.Equal(1, owner.ArrayBytes(shape).Length);
    }

    /// <summary>짧은 원본은 이미 확보한 대상과 앞서 복사한 DWORD·바이트를 되돌리지 않는다.</summary>
    [Fact]
    public void ShortSourceKeepsPartialBitmapCopy()
    {
        var owner = new ClientChallengeGlobals(); byte[] source = new byte[20], target = new byte[20];
        uint bits = owner.AllocateArray(5); new byte[] { 1, 2, 3, 4, 5 }.CopyTo(owner.ArrayBytes(bits));
        Put(source, 0, bits); Put(source, 8, 7); Put(source, 12, 1);
        Assert.Throws<IndexOutOfRangeException>(() => owner.CopyImage(target, source, null));
        uint copy = Word(target, 0); Assert.NotEqual(0u, copy);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 0, 0 }, owner.ArrayBytes(copy).ToArray());
        Assert.Equal((7u, 1u), (Word(target, 8), Word(target, 12)));
    }
}
