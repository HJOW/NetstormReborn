using Netstorm.Client.Gump;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 메시지의 현재 이름 주소/판본/색·기한 추가 경계 검증 영역이다.

/// <summary>원문 이름 조회/음향/번역 효과가 바꾸는 현재 필드와 지원 판본을 확인한다.</summary>
public sealed class MessageGumpBranchTests
{
    /// <summary>세 원문 이름의 같은 실제 고정 물리를 공급하고 전체 메시지 소유 효과만 관찰한다.</summary>
    [Fact]
    public void AlliesReadCurrentFirstNameAndSecondPlayerAfterTranslation()
    {
        var node = new MessageGumpNode(); byte[] first = new byte[40], second = new byte[40]; "before\0"u8.CopyTo(first); "second\0"u8.CopyTo(second); List<int> names = []; string? shown = null;
        var hooks = new MessageGumpHooks { Node = _ => node, ConstructText = _ => { }, Challenge = () => 0, PlayerName = _ => { },
            PlayerText = owner => { names.Add(owner); if (names.Count > 1) "current\0"u8.CopyTo(first); return names.Count == 1 ? first : second; }, WarningSound = () => { },
            Translate = value => { node.Parameter = 3; return value; }, Style = (_, value) => shown = value, WallSeconds = () => 2.5, Idle = (_, _) => { }, Fit = (_, _, _) => { } };
        new MessageGump(new(), hooks).Construct(1, 7, 1, 2); Assert.Equal(new[] { 1, 3 }, names); Assert.Equal("~E~bcurrent~w and ~rsecond~w are now Allies", shown); Assert.Equal(12.5, node.Deadline);
    }
    /// <summary>
    /// 피격·Spell 획득(12~14)은 원문 문구·10초 기한·Idle, Cheated(15)는 경고음 뒤 현재 Player 색·이름·기한 없음이며 19는 거부한다.
    /// </summary>
    /// <remarks>근거: cpppj MessageGump.cpp(1566, PE 004d2cdc·00516098/74/58·004d074a). 2026-12-24 DN 2.442에서 추가했다.</remarks>
    [Theory]
    [InlineData(12, 1, "~E~rYour island is under attack!", 0, 12.5, 1)]
    [InlineData(13, 1, "~E~rYour units are under attack!", 0, 12.5, 1)]
    [InlineData(14, 1, "~E~rA Spell was collected ", 0, 12.5, 1)]
    [InlineData(15, 3, "~E~wcurrent~w Cheated", 1, 0, 0)]
    public void AttackSpellAndCheatedKindsFollowOriginal(int kind, int player, string expected, int sounds, double deadline, int idles)
    {
        var node = new MessageGumpNode(); byte[] name = new byte[40]; "before\0"u8.CopyTo(name); string? shown = null; int sound = 0, idle = 0;
        var hooks = new MessageGumpHooks { Node = _ => node, ConstructText = _ => { }, Challenge = () => 0, PlayerName = _ => { },
            PlayerText = _ => name, WarningSound = () => { sound++; "current\0"u8.CopyTo(name); },
            Translate = value => value, Style = (_, value) => shown = value, WallSeconds = () => 2.5, Idle = (_, _) => idle++, Fit = (_, _, _) => { } };
        new MessageGump(new(), hooks).Construct(1, kind, player, 0);
        Assert.Equal(expected, shown); Assert.Equal(sounds, sound); Assert.Equal(deadline, node.Deadline); Assert.Equal(idles, idle);
        Assert.Throws<InvalidOperationException>(() => new MessageGump(new(), hooks).Construct(1, 19, 1, 0));
    }
    /// <summary>CD1~11의 문구·경고음/영구·10초 기한을 PATCH 종류와 구별한다.</summary>
    [Theory]
    [InlineData(1, "~wServer not responding", true, 0)]
    [InlineData(2, "~wname not responding", true, 0)]
    [InlineData(3, "~wname is present", false, 10)]
    [InlineData(4, "~wname sent you Storm Power", true, 10)]
    [InlineData(5, "~wname has disconnected", true, 10)]
    [InlineData(6, "~wname wishes to declare a Draw", false, 10)]
    [InlineData(7, "~wname and name are now Allies", true, 10)]
    [InlineData(8, "~wname and name have broken their Alliance.", true, 10)]
    [InlineData(9, "~wGame started!", false, 10)]
    [InlineData(10, "~wGame completed!", false, 10)]
    [InlineData(11, "~wGame Paused!", false, 0)]
    public void CdKindsKeepTheirOwnTextSoundAndDeadline(int kind, string expected, bool sound, double deadline)
    {
        var create = new GumpCreateState(); create.Collection.Edition = OriginalEdition.Cd1072; var node = new MessageGumpNode { Reserved = 123, Trailing = 456 }; string? shown = null; int sounds = 0;
        new MessageGump(create, new() { Node = _ => node, ConstructText = _ => { }, Challenge = () => 0, PlayerName = _ => { }, PlayerText = _ => "name\0"u8.ToArray(), Translate = value => value, Style = (_, value) => shown = value, WallSeconds = () => 0, WarningSound = () => sounds++, Idle = (_, _) => { }, Fit = (_, _, _) => { } }).Construct(1, kind, 1, 2);
        Assert.Equal(MessageGump.CdVtable, node.Vtable); Assert.Equal(expected, shown); Assert.Equal(sound ? 1 : 0, sounds); Assert.Equal(deadline, node.Deadline); Assert.Equal((123u, 456u), (node.Reserved, node.Trailing));
    }
    /// <summary>비활성 메타 이름은 빈 주소이며 active 기록의 현재 주소는 복제하지 않는다.</summary>
    [Fact]
    public void ChallengeNameUsesCurrentBackingAndDiagnosticBeforeRecord()
    {
        var challenge = new ClientChallengeGlobals(); Assert.Throws<IOException>(() => challenge.ParticipantNameBytes(0, (_, line) => { Assert.Equal(0x48cu, line); throw new IOException(); })); Assert.True(challenge.Prepare()); Assert.Equal(new byte[] { 0 }, challenge.ParticipantNameBytes(1).ToArray());
        Memory<byte> record = challenge.Participant(1); record.Span[0x64] = 1; "before\0"u8.CopyTo(record.Span[0x26..]); ReadOnlyMemory<byte> name = challenge.ParticipantNameBytes(1); "after\0"u8.CopyTo(record.Span[0x26..]); Assert.Equal("after", MessageTextFormat.CurrentName(name));
    }
}
