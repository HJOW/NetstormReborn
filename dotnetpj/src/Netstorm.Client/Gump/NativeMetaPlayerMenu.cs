using System.Buffers.Binary;
using System.Text;

namespace Netstorm.Client.Gump; // 전투 방 참가자를 눌렀을 때의 메뉴를 작성한다.

/// <summary>참가자 메뉴가 원문 위치에서 차례로 부르는 장치들이다. 2026-12-23 RU-3a에서 추가했다.</summary>
public sealed class NativeMetaPlayerMenuHooks
{
    /// <summary>현재 내 구독자 번호(원문 540c74)다.</summary>
    public required Func<uint> Subscriber { get; init; }
    /// <summary>현재 루트 Gump(원문 563e38)다.</summary>
    public required Func<uint> Root { get; init; }
    /// <summary>명령 전역(542714·542960)의 현재 값을 읽는다.</summary>
    public required Func<uint, uint> Command { get; init; }
    /// <summary>현재 언어 번역이다.</summary>
    public required Func<string, string> Translate { get; init; }
    /// <summary>controlled 스택에 새 메뉴를 만든다.</summary>
    public required Action BeginFancy { get; init; }
    /// <summary>현재 메뉴에 제목을 더한다.</summary>
    public required Action<string> Title { get; init; }
    /// <summary>현재 메뉴에 글자, 명령, 인자를 가진 항목을 더한다.</summary>
    public required Action<string, uint, uint> Item { get; init; }
    /// <summary>현재 메뉴를 객체 곁에 붙이고 스택에서 뺀다.</summary>
    public required Action<uint, int, int> AttachCurrentObject { get; init; }
    /// <summary>다른 참가자의 메뉴를 완성해 토큰을 돌려준다.</summary>
    public required Func<uint, uint> PlayerMenu { get; init; }
    /// <summary>완성된 메뉴(토큰, 객체, x, y, 부모, 방식)를 객체 곁에 붙인다.</summary>
    public required Action<uint, uint, float, float, uint, uint> AttachObject { get; init; }
}

/// <summary>전투 방 참가자 메뉴의 자기/다른 사람 분기다.</summary>
/// <remarks>근거: cpppj <c>client/NativeMetaPlayerMenu.cpp</c>의 <c>OpenMetaParticipantMenu</c>(원문 004785f0). 2026-12-23 RU-3a에서 추가했다.</remarks>
public static class NativeMetaPlayerMenu
{
    /// <summary>참가자 기록의 구독자 번호 위치다.</summary>
    private const int SubscriberOffset = 0x04;
    /// <summary>참가자 기록의 NUL로 끝나는 이름 위치다.</summary>
    private const int NameOffset = 0x26;
    /// <summary>전투에 들어가 있는지를 나타내는 DWORD 위치다.</summary>
    private const int BattleOffset = 0xa4;
    /// <summary>참가자를 나타내는 월드 객체 번호 위치다.</summary>
    private const int ObjectOffset = 0xb8;

    /// <summary>참가자 기록 하나의 메뉴를 열고 그 객체 곁에 붙인다. 활성 여부는 호출자가 판정한다.</summary>
    /// <param name="record">현재 CS의 참가자 기록이다.</param>
    /// <param name="x">누른 화면 x 좌표다.</param>
    /// <param name="y">누른 화면 y 좌표다.</param>
    /// <param name="hooks">메뉴 작성 장치다.</param>
    public static void Open(ReadOnlySpan<byte> record, int x, int y, NativeMetaPlayerMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint subscriber = BinaryPrimitives.ReadUInt32LittleEndian(record[SubscriberOffset..]);
        if (subscriber != hooks.Subscriber())
        {
            // 다른 참가자는 게임 메뉴와 같은 개별 참가자 메뉴를 쓴다.
            uint menu = hooks.PlayerMenu(subscriber);
            uint parent = hooks.Root();
            hooks.AttachObject(menu, BinaryPrimitives.ReadUInt32LittleEndian(record[ObjectOffset..]), x, y, parent, 0);
            return;
        }

        hooks.BeginFancy();
        if (subscriber != 0)
        {
            ReadOnlySpan<byte> bytes = record[NameOffset..];
            int end = bytes.IndexOf((byte)0);
            if (end < 0) throw new InvalidOperationException("참가자 메뉴 이름의 NUL이 없습니다.");
            string title = hooks.Translate("Player %s\n").Replace("%s", Encoding.Latin1.GetString(bytes[..end]), StringComparison.Ordinal);
            if (title.Length >= 256) throw new InvalidOperationException("참가자 메뉴 제목이 256바이트를 넘습니다.");
            hooks.Title(title);
        }

        if (BinaryPrimitives.ReadUInt32LittleEndian(record[BattleOffset..]) != 0)
            hooks.Item(hooks.Translate("Leave this Battle"), hooks.Command(0x542714), 0);
        string info = hooks.Translate("View your Player Info");
        uint command = hooks.Command(0x542960);
        hooks.Item(info, command, subscriber);
        hooks.AttachCurrentObject(BinaryPrimitives.ReadUInt32LittleEndian(record[ObjectOffset..]), x, y);
    }
}
