using Netstorm.Client.Input;
using Netstorm.Client.Mission;

namespace Netstorm.Client.Scripting; // 전체 HTML과 메타가 공유하는 원본 명령 이름 표다.

/// <summary>cpppj UberGump의 HTML 명령 이름을 실제 입력 큐 코드로 조회한다.</summary>
public static class DialogScriptCommands
{
    /// <summary>ASCII 대소문자를 무시하고 원본 명령을 조회한다. 미등록 이름은 0xffffffff를 반환한다.</summary>
    /// <param name="name">HTML에서 읽은 원시 명령 이름.</param>
    public static uint Lookup(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        char[] key = name.ToCharArray();
        // 원본 stricmp의 ASCII 문자만 소문자로 바꾼다.
        for (int i = 0; i < key.Length; i++) if (key[i] is >= 'A' and <= 'Z') key[i] = (char)(key[i] + 32);
        uint command = new string(key) switch
        {
            "tell" => 0x02000095, "donothing" => 0x02000089, "startdemo" => 0x020000c0, "playintro" => RawIntroMenu.PlayIntroCommand,
            "config" => 0x0200006d, "warning" => 0x02000102, "viewspot" => 0x020000d9,
            "movedialog" => Gump.MoveDialog.Command, // 결과 창 등을 화면 가장자리로 옮긴다. (2026-12-25 DN 2.466)
            "setowner" => 0x020000cc, "salvage" => 0x0200005d,
            "send300bucks" => PlayerSendMoneyInput.SendFixed300Command, "send700bucks" => PlayerSendMoneyInput.SendFixed700Command,
            "sendbucks" => PlayerSendMoneyInput.SendFixed1000Command, "sendxbucks" => PlayerSendMoneyInput.SendCustomCommand,
            "sendallbucks2" => PlayerSendMoneyInput.SendAskAllCommand, "sendallbucks" => PlayerSendMoneyInput.SendConfirmAllCommand,
            "askeditfort" => 0x020000c9, "readfort" => 0x020000ca,
            "showtechnology" => 0x020000a0, "cheatalltechnology" => 0x02000028, "gettechnology" => 0x0200009f,
            "quitapp" => 0x02000001, "requestquitapp" => 0x02000094, "menujustclosed" => 0x020000be,
            "reloadtheams" => 0x02000123, "pause" => 0x020000cf, "techhelp" => 0x02000049,
            "getfulldeck" => 0x020000cd, "toggleminimap" => 0x02000037, "togglebottomgump" => 0x02000088,
            "addisland" => 0x02000022, "savegomain" => 0x020000cb, "telltip" => 0x020000eb,
            "newfort" => 0x02000079, "screenmodeabschange" => 0x02000030, "screenmodechange" => 0x02000002,
            "acceptscreenmodechange" => 0x020000e4, "serverforcebattlestart" => 0x020000f5,
            // 비정상 종료 뒤 "재접속을 시도할까요" 안내의 버튼과 서버 이전 명령이다. (2026-12-20 2.353)
            // 전투 결과 창(BattleOver1~6)의 Continue 단추다. 원본 이름 표의 Connect와 같은 번호다. (2026-12-23 2.393)
            "gomultiplayer" or "connect" => 0x020000c4,
            "delstatefile" => 0x020000ac, "statereconnect" => 0x020000ab, "forceserverdeath" => 0x020000a9, _ => 0xffffffff
        };
        if (command != 0xffffffff) return command;
        // 위 표에 없는 이름은 cpppj DialogScriptCode와 같은 순서로 미션 제어→기술 창→게임 메뉴 표에서 찾는다.
        // 2026-12-23 DN 2.394에서 이었다. 그전에는 ConfirmAlliance 같은 단추가 아무 일도 하지 않았다.
        command = MissionGuideInput.ControlScriptCode(name);
        if (command != 0xffffffff) return command;
        command = KnowledgeMenuScript.KnowledgeScriptCode(name);
        return command != 0xffffffff ? command : GameMenuCommands.GameMenuScriptCode(name);
    }
}
