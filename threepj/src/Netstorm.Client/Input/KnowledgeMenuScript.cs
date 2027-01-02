// 원본 ShowTechnology의 기술 이름표를 같은 실제 명령값에 연결한다.
namespace Netstorm.Client.Input;

// 원본 이름 표의 ShowTechnology/CheatAllTechnology/ShowTecSideMenu/ShowTecMenu2를 조회한다.
public static class KnowledgeMenuScript
{
    /// <summary>보호 00542974의 실제 스크립트/사제/F6 명령이다.</summary>
    /// <remarks>사용법은 이름 조회 때 비교한다. cpppj client/RawKnowledgeMenu.h와 같고 GameMenuCommands 주소표의 0x020000a0과 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ShowTechnologyCommand = 0x020000a0u;

    /// <summary>보호 명령표 00542798의 원본 코드다.</summary>
    /// <remarks>사용법은 이름 조회 때 비교한다. cpppj client/ThemeTechnologyCommand.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint CheatAllTechnologyCommand = 0x02000028u;

    /// <summary>원문 542970의 실제 기술 지급 입력이다.</summary>
    /// <remarks>사용법은 이름 조회 때 비교한다. cpppj client/ThemeTechnologyCommand.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint GetTechnologyCommand = 0x0200009fu;

    /// <summary>원문 이름 전체를 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 이름이다.</returns>
    /// <remarks>사용법은 이름 조회 때 호출한다. 세 기술 명령도 원본 ASCII 이름 비교를 공유한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static string LowerAll(string name)
    {
        char[] lowered = new char[name.Length];
        // 명령 이름의 ASCII 대문자를 소문자로 바꾼 글자 배열을 만든다.
        for (int index = 0; index < name.Length; index++)
        {
            char value = name[index];
            lowered[index] = value is >= 'A' and <= 'Z' ? (char)(value + 32) : value;
        }

        return new(lowered);
    }

    /// <summary>원본 이름 표의 다섯 이름을 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>다섯 명령값 중 하나며 미등록은 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. 실제 5434a8/b0의 등록 이름만 추가하며 기존 F6는 바꾸지 않는다. cpppj RawKnowledgeMenu.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint KnowledgeScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string lower = LowerAll(name);
        if (lower == "showtecsidemenu")
        {
            return GameMenuCommands.ShowTecSideMenuCommand;
        }

        if (lower == "showtecmenu2")
        {
            return GameMenuCommands.ShowTecMenu2Command;
        }

        if (lower == "gettechnology")
        {
            return GetTechnologyCommand;
        }

        if (lower == "showtechnology")
        {
            return ShowTechnologyCommand;
        }

        if (lower == "cheatalltechnology")
        {
            return CheatAllTechnologyCommand;
        }

        return 0xffffffffu;
    }
}
