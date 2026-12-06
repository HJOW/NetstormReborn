// 일반 입력의 글꼴/음질 변경을 기존 현재 캐시·Config·장치 수명에 전달한다.
namespace Netstorm.Client.Input;

// Guide/Gump/공통 release 뒤이며 Console·정지 앞인 두 명령이다.
public static class PresentationCommandInput
{
    /// <summary>00542764의 실제 초기 DWORD다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/PresentationCommandInput.h와 같고 GameMenuCommands.ChangeFontFaceCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ChangeFontFaceCommand = 0x0200001bu;

    /// <summary>00542a68의 실제 초기 DWORD다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/PresentationCommandInput.h와 같고 GameMenuCommands.ChangeSoundQualityCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ChangeSoundQualityCommand = 0x020000ddu;

    /// <summary>원문 이름의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 앞부분이다.</returns>
    /// <remarks>사용법은 이름 조회 때 호출한다. 분배·글꼴 재생성 본체는 후속 단위에서 잇는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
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

    /// <summary>두 원문 이름의 실제 명령값만 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>두 명령값 중 하나며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj PresentationCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint PresentationCommandScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = LowerHead(name);
        if (key == "changefontface")
        {
            return ChangeFontFaceCommand;
        }

        if (key == "changesoundquality")
        {
            return ChangeSoundQualityCommand;
        }

        return 0xffffffffu;
    }

    /// <summary>분류 전에 수식 비트를 제거한 일반 명령값 두 개를 구별한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <returns>두 명령 중 하나면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 분류 때 호출한다. 원문처럼 마스크 없이 정확한 일반 명령 DWORD를 구별하며 키·다른 명령의 하위 BYTE와 혼동하지 않는다. cpppj PresentationCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsPresentationCommand(uint code) => code == ChangeFontFaceCommand || code == ChangeSoundQualityCommand;
}
