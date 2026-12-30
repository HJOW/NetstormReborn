// 원문 일반 입력의 화면 저장/URL 별칭/Run/강조/명시 SID 보기만 기존 부모에 연결한다.
namespace Netstorm.Client.Input;

// Guide/Gump/뗌 뒤이며 일반 Console/정지 관문보다 앞이다.
public static class UtilityCommandInput
{
    /// <summary>542768의 기존 원문 등록 명령이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/UtilityCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint TakeScreenShotCommand = 0x0200001cu;

    /// <summary>542860의 기존 원문 등록 명령이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/UtilityCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint UrlAliasCommand = 0x0200005au;

    /// <summary>542a5c의 기존 원문 등록 명령이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/UtilityCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint RunCommand = 0x020000dau;

    /// <summary>542714의 고정 모드 6 등록 명령이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. param2를 읽지 않고 고정 ChalSailPos 모드 6을 전달한다. cpppj client/UtilityCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint MoveIslandCommand = 0x02000006u;

    /// <summary>54299c의 param2 전체 DWORD SID 등록 명령이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/UtilityCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint LookAtSidCommand = 0x020000aau;

    /// <summary>원문 이름표의 다섯 쌍이다.</summary>
    /// <remarks>사용법은 조회·분류 때 순서대로 비교한다. 별칭을 추측 추가하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static readonly (string Name, uint Code)[] Table =
    [
        ("takescreenshot", TakeScreenShotCommand),
        ("urlalias", UrlAliasCommand),
        ("run", RunCommand),
        ("moveisland", MoveIslandCommand),
        ("lookatsid", LookAtSidCommand),
    ];

    /// <summary>원문 stricmp의 ASCII 이름 비교다.</summary>
    /// <param name="value">검사할 문자다.</param>
    /// <returns>소문자로 바꾼 문자다.</returns>
    /// <remarks>사용법은 이름 조회 때 ASCII 대소문자만 무시한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static char AsciiLower(char value) => value is >= 'A' and <= 'Z' ? (char)(value + 32) : value;

    /// <summary>원문 다섯 등록 이름만 ASCII 대소문자를 무시하고 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>다섯 명령값 중 하나며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj UtilityCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint UtilityCommandScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        char[] lowered = new char[name.Length];
        // 명령 이름을 ASCII 소문자로 바꿔 조회용으로 만든다.
        for (int index = 0; index < name.Length; index++)
        {
            lowered[index] = AsciiLower(name[index]);
        }

        string key = new(lowered);
        // 명령 이름 표에서 일치하는 이름의 코드를 찾는다.
        foreach ((string text, uint code) in Table)
        {
            if (key == text)
            {
                return code;
            }
        }

        return 0xffffffffu;
    }

    /// <summary>상위 입력 표시만 제외하고 명령 번호 전체를 비교한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <returns>다섯 명령 중 하나면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 분류 때 호출한다. 하위 BYTE만 같은 문자·마우스는 명령으로 취급하지 않는다. cpppj UtilityCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsUtilityCommand(uint code)
    {
        code &= 0x03ffffffu;
        // 코드가 설정 명령 표에 있는지 확인한다.
        foreach ((string _, uint value) in Table)
        {
            if (code == value)
            {
                return true;
            }
        }

        return false;
    }
}
