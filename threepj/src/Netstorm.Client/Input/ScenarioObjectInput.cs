using Netstorm.Core.Original;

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
    /// <remarks>사용법은 이름 조회 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static string LowerHead(string name)
    {
        int end = name.IndexOf('\0');
        string head = end < 0 ? name : name.Substring(0, end);
        char[] lowered = new char[head.Length];
        // 명령 이름의 첫 부분을 ASCII 소문자로 바꾼다.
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
        // 명령 이름 표에서 같은 이름의 시나리오 객체 명령 코드를 찾는다.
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
        // 코드가 시나리오 객체 명령 표에 있는지 확인한다.
        foreach ((string _, uint value) in Table)
        {
            if (command == value)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>현재 대상은 y의 낮은 WORD이며 메뉴·현재 선택·소유자는 추가 실행 조건이 아니다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="objectInput">실제 현재 가상 6c 입력이며 SID와 전체 사건 코드를 받는다.</param>
    /// <returns>다섯 객체 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. 원문 4d6f09는 객체 반환값을 읽지 않고 사건의 y를 다시 읽는다. cpppj ScenarioObjectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchScenarioObjectInput(InputEvent input, Func<Sid, uint, uint>? objectInput)
    {
        if (!IsScenarioObjectCommand(input.Code))
        {
            return false;
        }

        if ((input.Code & InputCode.Release) != 0)
        {
            return true;
        }

        var target = new Sid(unchecked((ushort)unchecked((uint)input.Y)));
        if (target.Value != 0)
        {
            if (objectInput is null)
            {
                throw new InvalidOperationException("시나리오 객체 명령의 현재 가상 입력 미연결");
            }

            objectInput(target, input.Code);
        }

        return true;
    }
}
