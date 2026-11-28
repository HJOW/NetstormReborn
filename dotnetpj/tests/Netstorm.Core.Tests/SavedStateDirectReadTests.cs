using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 실제 DWORD/부분 Memory를 그대로 읽어 반환 길이나 임시 값 사본으로 쓰기를 잃지 않는지 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>Native 저장 상태 reader의 실제 주소·부분 쓰기·파일 반납과 BaseFile 암호 입력을 검증한다.</summary>
public sealed class SavedStateDirectReadTests
{
    /// <summary>자체 DWORD와 외부 DWORD 모두 read callback 안에서 즉시 바뀌고 같은 Player/이전 이름 부분 뷰에 출력한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DirectReadUpdatesActualDwordsAndPlayerSlices(bool borrowed)
    {
        byte[] file = SavedStateTestData.Build(); byte[] ownerBytes = new byte[4], records = Enumerable.Repeat((byte)0xa5, 9 * 180 + 16).ToArray(), previous = Enumerable.Repeat((byte)0xe5, 68).ToArray();
        var owner = borrowed ? new UIntBox(ownerBytes) : new UIntBox(); var identity = new UIntBox(); var tail = new[] { new UIntBox(), new UIntBox(), new UIntBox() };
        "Prior\0"u8.CopyTo(records.AsSpan(8 + 180 + 0x0c)); int position = 0, reads = 0, closes = 0, metadata = 0; bool immediate = false;
        int saved = RawSavedState.ReadSavedState(new byte[392], new()
        {
            Owner = () => owner, Subscriber = () => identity, PreviousHandle = () => previous.AsMemory(2, 64), Players = () => records.AsMemory(8, 9 * 180),
            Tail = [() => tail[0], () => tail[1], () => tail[2]],
        }, new()
        {
            Path = () => "test\0"u8.ToArray(), Exists = _ => 1, Open = (_, _, _, _) => 1,
            Read = (_, _, _, _, _) => throw new InvalidOperationException("Native 경로가 배열 어댑터를 선택함"),
            ReadDirect = (_, destination, _) =>
            {
                int count = Math.Min(destination.Length, file.Length - position); file.AsSpan(position, count).CopyTo(destination); position += count; reads++;
                if (reads == 3) { Assert.Equal(1u, owner.Value); immediate = true; }
            },
            Close = (_, _) => closes++, Pending = name => Assert.Equal("Restored", name), InitializeCore = core => RawPlayerCoreRecords.InitializePlayerCore(core),
            Metadata = (number, id, core) => { metadata++; Assert.Equal(100u + number, id); Assert.Equal((byte)number, core[0]); },
        });
        Assert.Equal(400, saved); Assert.True(immediate); Assert.Equal(1, closes); Assert.Equal(8, metadata); Assert.Equal(101u, identity.Value);
        Assert.Equal(new uint[] { 0x12345678, 0x81234567, 0x90abcdef }, tail.Select(box => box.Value));
        Assert.Equal("Prior\0"u8.ToArray(), previous.AsSpan(2, 6).ToArray()); Assert.All(previous[..2], value => Assert.Equal(0xe5, value)); Assert.All(previous[66..], value => Assert.Equal(0xe5, value));
        Assert.All(records[..8], value => Assert.Equal(0xa5, value)); Assert.All(records[^8..], value => Assert.Equal(0xa5, value));
        Assert.Equal("Player1\0"u8.ToArray(), records.AsSpan(8 + 180 + 0x0c, 8).ToArray()); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(8 + 180 + 0x50, 4)));
        Assert.Equal(0xa5, records[8 + 180 + 0x76]); if (borrowed) Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(ownerBytes));
    }
    /// <summary>부분 DWORD read가 던져도 현재 필드의 실제 접두는 즉시 남고 같은 파일을 한 번 닫는다.</summary>
    [Fact]
    public void DirectOwnerReadFailureKeepsWrittenBytes()
    {
        byte[] file = SavedStateTestData.Build(); var owner = new UIntBox(); int position = 0, reads = 0, closes = 0;
        Assert.Throws<IOException>(() => RawSavedState.ReadSavedState(new byte[392], new() { Owner = () => owner }, new()
        {
            Path = () => "test\0"u8.ToArray(), Exists = _ => 1, Open = (_, _, _, _) => 1, Pending = _ => { }, Close = (_, _) => closes++,
            ReadDirect = (_, destination, _) =>
            {
                int count = ++reads == 3 ? 2 : destination.Length; file.AsSpan(position, count).CopyTo(destination); position += count;
                if (reads == 3) { Assert.Equal(0xffff0001u, owner.Value); throw new IOException("부분 DWORD 중단"); }
            },
        }));
        Assert.Equal(0xffff0001u, owner.Value); Assert.Equal(1, closes);
    }
    /// <summary>부분 파일 암호 읽기는 부족 공급 뒤에도 이전 scratch 전체를 원래 키 위치로 XOR한다.</summary>
    [Fact]
    public void DirectBaseFileReadPreservesEncryptedPartialInput()
    {
        var state = new RawBaseFileState { File = 1, Flags = 1, Offset = 100, Key = 2, KeyLength = 3 }; byte[] scratch = Enumerable.Repeat((byte)0x40, 16).ToArray(), result = new byte[5];
        RawBaseFileIO.ReadBaseFileSpan(state, result, -1, new()
        {
            Tell = _ => 102, Key = (_, _) => new byte[] { 1, 2, 3 },
            ReadSpan = (_, bytes, size, count) => { Assert.Equal(5u, size); Assert.Equal(1u, count); bytes[0] = 0x10; bytes[1] = 0x20; },
        }, scratch);
        Assert.Equal(new byte[] { 0x13, 0x21, 0x42, 0x43, 0x41 }, result); Assert.Equal(result, scratch[..5]); Assert.All(scratch[5..], value => Assert.Equal(0x40, value));
    }
}
