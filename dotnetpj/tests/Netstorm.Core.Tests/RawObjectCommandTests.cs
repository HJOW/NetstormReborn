using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문10.78의160입력·현재 모드 단락·선택된 실제 가상 인수를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>CD160 차이를 같은 fixture에 보존하고10.78 본체만 검증한다.</summary>
public sealed class RawObjectCommandTests
{
    /// <summary>원문 데이터 표의 네 명령과 미등록 명령이다.</summary>
    private static readonly uint[] Commands = [0x030000af, 0x030000e2, 0x03000015, 0x0300006e, 0x030003fe];
    /// <summary>기대값과 분기 계산을 공유하지 않고 반환/가상 인수·현재 HP 보존을 대조한다.</summary>
    [Fact]
    public void Original160InputsMatchVirtualArgumentsAndUnchangedHitPoints()
    {
        var pool = new RawSidPool(24000); int count = 0, cd = 0;
        // 원문 판본 행을 구별하고 각 독립 입력을 실제 본체에 전달한다.
        foreach (string[] row in X86Fixture.Read("object-command"))
        {
            Assert.Equal(4, row.Length); if (row[0] != "originals") { Assert.Equal("originalCD", row[0]); cd++; continue; }
            uint[] input = row[1].Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(6, input.Length); Span<byte> raw = pool.RawSlot(50); raw.Fill(0xa5); BinaryPrimitives.WriteUInt32LittleEndian(raw[26..], input[4]); string trace = "-";
            var state = new ObjectCommandState { LocalOwner = () => input[5], Editor = () => input[2] != 0, Mission = () => input[3] != 0 };
            var command = new RawObjectCommand(pool, state, new()
            {
                Owner = (sid, owner) => { Assert.Equal(50, sid); trace = "owner:" + owner; }, Hit = (sid, amount, owner, attacker) => { Assert.Equal(50, sid); trace = $"hit:{unchecked((uint)amount)}:{owner}:{attacker}"; },
                Destroy = (sid, flags) => { Assert.Equal(50, sid); trace = "destroy:" + flags; }, Describe = sid => { Assert.Equal(50, sid); trace = "describe"; },
            });
            Assert.Equal(X86Fixture.UInt(row[2]), command.Command(50, Commands[input[0]] | input[1])); Assert.Equal(row[3], trace); Assert.Equal(input[4], BinaryPrimitives.ReadUInt32LittleEndian(pool.Slot(50)[26..])); count++;
        }
        Assert.Equal(160, count); Assert.Equal(160, cd);
    }
    /// <summary>같은 현재 모드의 단락 조회·제한된 Hurt/미처리와 선택된 경계 누락을 확인한다.</summary>
    [Fact]
    public void CurrentModesShortCircuitAndUnselectedEffectsRemainLazy()
    {
        var pool = new RawSidPool(24000); bool editor = false, mission = false; int reads = 0;
        var command = new RawObjectCommand(pool, new() { Editor = () => editor, Mission = () => { reads++; return mission; } }, new());
        Assert.Equal(0u, command.Command(0, uint.MaxValue)); Assert.Equal(1u, command.Command(0, 0x030000e2)); Assert.Equal(1, reads); editor = true; Assert.Throws<InvalidOperationException>(() => command.Command(0, 0x030000e2)); Assert.Equal(1, reads);
        editor = false; mission = true; Assert.Throws<InvalidOperationException>(() => command.Command(0, 0x030000e2)); Assert.Equal(2, reads);
    }
}
