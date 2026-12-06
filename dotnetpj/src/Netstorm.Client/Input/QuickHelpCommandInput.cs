// 원문 CreateHelpList의 같은 전용 Help·지역 BaseFile·TYPE 순회를 조립한다.
namespace Netstorm.Client.Input;

// 파일 출력에도 실제 QuickHelp 몸체와 공통 Gump 수명을 사용한다.
public static class QuickHelpCommandInput
{
    /// <summary>00542964의 실제 일반 입력 명령이다.</summary>
    /// <remarks>사용법은 이름 조회 때 비교한다. 기본 메뉴 항목을 추가하지 않는다. cpppj client/QuickHelpList.h와 같고 GameMenuCommands.CreateHelpListCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint CreateHelpListCommand = 0x0200009cu;

    /// <summary>원문 543068 단일 이름 비교의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 앞부분이다.</returns>
    /// <remarks>사용법은 이름 조회 때 호출한다. 파일·TYPE·출력 본체는 후속 단위에서 잇는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static string LowerHead(string name)
    {
        int end = name.IndexOf('\0');
        string head = end < 0 ? name : name.Substring(0, end);
        char[] lowered = new char[head.Length];
        for (int index = 0; index < head.Length; index++)
        {
            char value = head[index];
            lowered[index] = value is >= 'A' and <= 'Z' ? (char)(value + 32) : value;
        }

        return new(lowered);
    }

    /// <summary>원문 543068의 단일 이름이며 입력 문자열의 첫 NUL까지만 비교한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>CreateHelpList 명령값이며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj QuickHelpList.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint CreateHelpListScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return LowerHead(name) == "createhelplist" ? CreateHelpListCommand : 0xffffffffu;
    }
}
