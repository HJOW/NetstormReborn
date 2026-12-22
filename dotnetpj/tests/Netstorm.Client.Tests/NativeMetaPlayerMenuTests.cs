using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Gump;

namespace Netstorm.Client.Tests; // 전투 방 참가자 메뉴의 호출 순서를 검사한다.

/// <summary>cpppj <c>OpenMetaParticipantMenu</c>의 자기/다른 참가자 분기를 고정한다. 2026-12-23 RU-3a에서 추가했다.</summary>
public sealed class NativeMetaPlayerMenuTests
{
    /// <summary>자기 자신은 제목·나가기·정보 보기를 만들어 자기 객체 곁에 붙인다.</summary>
    [Fact]
    public void OwnRecordBuildsLeaveAndInfoItems()
    {
        var calls = new List<string>();
        NativeMetaPlayerMenu.Open(Record(7, "Ann", battle: 1, target: 99), 10, 20, Hooks(calls, me: 7));
        Assert.Equal(["begin", "title Player Ann\n", "item Leave this Battle 101 0", "item View your Player Info 102 7", "attachCurrent 99 10 20"], calls);
    }

    /// <summary>전투에 들어가 있지 않으면 나가기 항목이 없고, 다른 참가자는 개별 메뉴를 붙인다.</summary>
    [Fact]
    public void IdleRecordAndOtherParticipantUseTheirOwnBranches()
    {
        var calls = new List<string>();
        NativeMetaPlayerMenu.Open(Record(7, "Ann", battle: 0, target: 99), 1, 2, Hooks(calls, me: 7));
        Assert.DoesNotContain(calls, call => call.StartsWith("item Leave", StringComparison.Ordinal));
        calls.Clear();
        NativeMetaPlayerMenu.Open(Record(8, "Bob", battle: 1, target: 55), 3, 4, Hooks(calls, me: 7));
        Assert.Equal(["player 8", "attach 500 55 3 4 1 0"], calls);
    }

    /// <summary>참가자 기록 0xbc바이트를 만든다.</summary>
    private static byte[] Record(uint subscriber, string name, uint battle, uint target)
    {
        byte[] record = new byte[0xbc];
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x04), subscriber);
        Encoding.Latin1.GetBytes(name).CopyTo(record, 0x26);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0xa4), battle);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0xb8), target);
        return record;
    }

    /// <summary>호출을 글자로 적는 장치를 만든다.</summary>
    private static NativeMetaPlayerMenuHooks Hooks(List<string> calls, uint me) => new()
    {
        Subscriber = () => me,
        Root = () => 1,
        Command = address => address == 0x542714 ? 101u : 102u,
        Translate = text => text,
        BeginFancy = () => calls.Add("begin"),
        Title = text => calls.Add("title " + text),
        Item = (text, command, parameter) => calls.Add($"item {text} {command} {parameter}"),
        AttachCurrentObject = (target, x, y) => calls.Add($"attachCurrent {target} {x} {y}"),
        PlayerMenu = subscriber => { calls.Add("player " + subscriber); return 500; },
        AttachObject = (token, target, x, y, parent, mode) => calls.Add($"attach {token} {target} {x} {y} {parent} {mode}"),
    };
}
