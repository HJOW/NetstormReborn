// 원문 ChangePal/ChangePriority/SetFortType의 현재 설정·공유 DWORD·State/Notify 순서를 보존한다.
namespace Netstorm.Client.Input;

// Guide/Gump/뗌 뒤이며 일반 Console/정지 검사보다 앞인 세 일반 명령이다.
public static class ConfigurationCommandInput
{
    /// <summary>54279c의 원문 등록값이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/ConfigurationCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ChangePalCommand = 0x02000029u;

    /// <summary>54291c의 원문 등록값이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/ConfigurationCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ChangePriorityCommand = 0x0200008au;

    /// <summary>542a10의 원문 등록값이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/ConfigurationCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint SetFortTypeCommand = 0x020000c7u;

    /// <summary>실제 세 등록 이름과 명령값이다.</summary>
    /// <remarks>사용법은 조회·분류 때 순서대로 비교한다. 추측 별칭·기본 메뉴 항목을 추가하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static readonly (string Name, uint Code)[] Table =
    [
        ("changepal", ChangePalCommand),
        ("changepriority", ChangePriorityCommand),
        ("setforttype", SetFortTypeCommand),
    ];

    /// <summary>원문 stricmp와 같은 ASCII 이름 비교다.</summary>
    /// <param name="value">검사할 문자다.</param>
    /// <returns>소문자로 바꾼 문자다.</returns>
    /// <remarks>사용법은 이름 조회 때 ASCII 대소문자만 무시한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static char AsciiLower(char value) => value is >= 'A' and <= 'Z' ? (char)(value + 32) : value;

    /// <summary>실제 세 이름만 ASCII 대소문자를 무시하고 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>세 명령값 중 하나며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj ConfigurationCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint ConfigurationCommandScriptCode(string name)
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

    /// <summary>원문 전체 명령번호를 비교한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <returns>세 명령 중 하나면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 분류 때 호출한다. 상위 사건 플래그를 제외한 26비트 전체를 비교하며 키의 낮은 BYTE로 대신하지 않는다. cpppj ConfigurationCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsConfigurationCommand(uint code)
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
