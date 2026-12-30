using System.Buffers.Binary;
using System.Text.Json;
using Netstorm.Core.Original;

// 다이스 삭제 후 Player SID 쌍의 원본 관측과 현재 base 재조회를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>패치판 다이스의 Player SID 정리와 공통 부모 호출을 검증한다.</summary>
public sealed class RawDaisPostDestroyTests
{
    /// <summary>기존 수명 관측의 패치 다이스 후처리 24행을 실제 Player 바이트에 비교한다.</summary>
    [Fact]
    public void MatchesNativePostRows()
    {
        int count = 0;
        // 제단 후처리와 CD의 별도 Player 계약은 이 검사 범위가 아니다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "daislifecycle-x86.tsv")))
        {
            if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;
            string[] row = line.Split('\t');
            using JsonDocument json = JsonDocument.Parse(row[1]); JsonElement input = json.RootElement;
            if (row[0] != "originals" || input.GetProperty("mode").GetString() != "dpost") continue;
            // JSON 입력에서 지정 키의 부호 없는 정수를 읽는다.
            uint Number(string key) => input.GetProperty(key).GetUInt32();
            var pool = new RawSidPool(24000, false); pool.RawSlot(5)[34] = (byte)Number("owner");
            byte[] records = Enumerable.Repeat((byte)0xa5, 9 * 0xb4).ToArray();
            // 각 플레이어의 grant와 SID 쌍을 독립 원본 입력대로 설정한다.
            for (int owner = 0; owner < 9; owner++)
            {
                int at = owner * 0xb4; records[at + 0x71] = (byte)Number("saved");
                BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at + 0x8c), Number("first"));
                BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at + 0x90), 123);
                BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at + 0x94), Number("second"));
                BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at + 0x98), 124);
            }
            string effect = ""; int reads = 0;
            RawDaisPostDestroy.Run(pool, 5, Number("flags"), new()
            {
                Players = () => { reads++; return new(records, records); },
                Post = (sid, flags) => effect = $"post:{sid},{flags}",
            });
            Assert.Equal(row[2], effect);
            var actual = new List<string>();
            // 원본이 내보낸 아홉 기록의 grant와 SID DWORD를 각각 읽는다.
            for (int owner = 0; owner < 9; owner++)
            {
                int at = owner * 0xb4;
                // 플레이어 기록의 지정 오프셋 DWORD를 읽는다.
                uint Field(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(at + offset));
                actual.Add($"{records[at + 0x71]},{Field(0x8c)},{Field(0x90)},{Field(0x94)},{Field(0x98)}");
            }
            Assert.Equal(row[4], string.Join(';', actual));
            int expectedReads = Number("owner") == 0 ? 0 : 1 + (Number("second") == 5 ? 2 : 0) + (Number("first") == 5 ? 1 : 0);
            Assert.Equal(expectedReads, reads);
            count++;
        }
        Assert.Equal(24, count);
    }

    /// <summary>각 기록 대여 뒤 바뀐 현재 owner와 base를 사용하고 공통 후처리는 마지막에 호출한다.</summary>
    [Fact]
    public void ReloadsCurrentOwnerAndPlayerBase()
    {
        var pool = new RawSidPool(24000, false); pool.RawSlot(5)[34] = 1;
        byte[][] records = Enumerable.Range(0, 4).Select(_ => new byte[9 * 0xb4]).ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(records[0].AsSpan(0xb4 + 0x94), 5);
        BinaryPrimitives.WriteUInt32LittleEndian(records[1].AsSpan(2 * 0xb4 + 0x94), 123);
        BinaryPrimitives.WriteUInt32LittleEndian(records[2].AsSpan(3 * 0xb4 + 0x8c), 5);
        BinaryPrimitives.WriteUInt32LittleEndian(records[3].AsSpan(4 * 0xb4 + 0x8c), 456);
        int reads = 0; bool post = false;
        RawDaisPostDestroy.Run(pool, 5, 0x48, new()
        {
            Players = () =>
            {
                int index = reads++; pool.RawSlot(5)[34] = (byte)(index + 1);
                return new(records[index], records[index]);
            },
            Post = (sid, flags) => { Assert.Equal(5, sid); Assert.Equal(0x48u, flags); post = true; },
        });
        Assert.True(post); Assert.Equal(4, reads);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(records[0].AsSpan(0xb4 + 0x94)));
        Assert.Equal(123u, BinaryPrimitives.ReadUInt32LittleEndian(records[1].AsSpan(2 * 0xb4 + 0x98)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(records[2].AsSpan(3 * 0xb4 + 0x8c)));
        Assert.Equal(456u, BinaryPrimitives.ReadUInt32LittleEndian(records[3].AsSpan(4 * 0xb4 + 0x90)));
    }

    /// <summary>재조회 실패는 첫 필드의 선행 지우기를 되돌리거나 공통 부모를 실행하지 않는다.</summary>
    [Fact]
    public void FailedReacquirePreservesFirstClear()
    {
        var pool = new RawSidPool(24000, false); pool.RawSlot(5)[34] = 1;
        byte[] records = new byte[9 * 0xb4];
        BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(0xb4 + 0x94), 5);
        int reads = 0; bool post = false;
        Assert.Throws<InvalidOperationException>(() => RawDaisPostDestroy.Run(pool, 5, 0, new()
        {
            Players = () => ++reads == 1 ? new(records, records) : throw new InvalidOperationException("재조회 중단"),
            Post = (_, _) => post = true,
        }));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(0xb4 + 0x94)));
        Assert.False(post);
    }
}
