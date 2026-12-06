// 실제 413d50의 현재 brain reporting 토글과 알려진 진단 DWORD 주소 해석을 공유한다.
namespace Netstorm.Client.Input;

// 원문 임의 32비트 포인터를 호스트 주소로 역참조하지 않는다.
public static class AiDebugCommandInput
{
    /// <summary>00542a34의 보호 PE 초기값이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/AiDebugCommandInput.h와 같고 GameMenuCommands.AiReportingCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint AiReportingCommand = 0x020000d0u;

    /// <summary>00542a38의 보호 PE 초기값이다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/AiDebugCommandInput.h와 같고 GameMenuCommands.DebugSwitchCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint DebugSwitchCommand = 0x020000d1u;

    /// <summary>원문 이름표의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 앞부분이다.</returns>
    /// <remarks>사용법은 이름 조회 때 호출한다. 상태 적용·분배 본체는 후속 단위에서 잇는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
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

    /// <summary>실제 등록 두 이름만 ASCII 대소문자 무시로 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>두 명령값 중 하나며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. 원문 이름표에는 두 이름만 있으며 임의 별칭을 만들지 않는다. cpppj AiDebugCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint AiDebugCommandScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = LowerHead(name);
        if (key == "togglereporting")
        {
            return AiReportingCommand;
        }

        if (key == "toggledebug")
        {
            return DebugSwitchCommand;
        }

        return 0xffffffffu;
    }

    /// <summary>원래 사건·수식 비트 포함 값도 동일한 두 명령으로 분류한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <returns>두 명령 중 하나면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 분류 때 호출한다. 분류 시에도 원문과 같이 최상위 수식·뗌 비트만 제거한다. cpppj AiDebugCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsAiDebugCommand(uint code)
    {
        code &= 0x03ffffffu;
        return code == AiReportingCommand || code == DebugSwitchCommand;
    }
}
