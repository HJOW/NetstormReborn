// 시나리오와 객체 메뉴의 공통 명령을 현재 월드의 가상 6c에 전달한다.
namespace Netstorm.Client.Input;

// 원문 일반 입력의 메뉴와 독립적인 객체 관문이다.
public static class ScenarioObjectInput
{
    /// <summary>보호 PE에서 확인한 실제 이름표와 명령 번호다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 순서대로 비교한다. 친절한 별칭이나 시나리오 오자를 추가하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static readonly (string Name, uint Code)[] Table =
    [
        ("makemine", 0x030000afu),
        ("inflictdamage", 0x030000e2u),
        ("destroypiece", 0x03000015u),
        ("turntoobelisk", 0x030000ceu),
        ("meltdown", 0x030000f8u),
    ];

    /// <summary>원본 스크립트 이름의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 앞부분이다.</returns>
    /// <remarks>사용법은 이름 조회 때 호출한다. 분배 본체는 후속 단위에서 잇는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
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

    /// <summary>원본 스크립트 이름 비교는 ASCII 대소문자를 무시한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>다섯 명령값 중 하나며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. 원문 이름만 같은 번호로 변환한다. cpppj ScenarioObjectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint ScenarioObjectScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = LowerHead(name);
        foreach ((string label, uint command) in Table)
        {
            if (key == label)
            {
                return command;
            }
        }

        return 0xffffffffu;
    }

    /// <summary>메뉴 버튼의 명령 허용과 일반 입력 분배가 같은 표를 사용한다.</summary>
    /// <param name="command">검사할 명령값이다.</param>
    /// <returns>다섯 명령 중 하나면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 분류 때 호출한다. 같은 번호의 입력 플래그만 제거한다. cpppj ScenarioObjectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsScenarioObjectCommand(uint command)
    {
        command &= 0x03ffffffu;
        foreach ((string _, uint value) in Table)
        {
            if (command == value)
            {
                return true;
            }
        }

        return false;
    }
}
