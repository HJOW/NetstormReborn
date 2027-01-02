// 원문 MakeAi 이름과 Editor OR missionPost 일반 입력 관문을 실제 현재 부모에 연결한다.
namespace Netstorm.Client.Input;

// Guide/Gump/뗌 뒤, Console/공통 정지보다 앞인 원문 명령이다.
public static class MakeAiCommandInput
{
    /// <summary>005429d0의 실제 초기 명령 DWORD다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/MakeAiCommandInput.h와 같고 GameMenuCommands.MakeAiCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint MakeAiCommand = 0x020000b7u;

    /// <summary>원문 이름 비교의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 앞부분이다.</returns>
    /// <remarks>사용법은 이름 조회 때 로케일·키 하위 BYTE 비교 대신 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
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

    /// <summary>ASCII 대소문자를 무시하는 같은 이름표다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>MakeAi 명령값이며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj MakeAiCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint MakeAiCommandScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return LowerHead(name) == "makeai" ? MakeAiCommand : 0xffffffffu;
    }

    /// <summary>분류 전에 수식 비트를 제거한 정확한 명령값만 받는다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <returns>MakeAi 명령이면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 분류 때 호출한다. 정확한 일반 명령 DWORD를 구별한다. cpppj MakeAiCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsMakeAiCommand(uint code) => code == MakeAiCommand;

    /// <summary>도달한 경계만 지연 검증한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="hook">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 무동작 분기에 불필요한 장치를 요구하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("MakeAi 입력의 실제 부모 미연결");

    /// <summary>명령 뗌 뒤 현재 Editor/missionPost를 순서대로 읽는다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="hooks">현재 모드와 실제 MakeAi 부모 장치다.</param>
    /// <returns>MakeAi 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. Editor가 비영이면 missionPost는 읽지 않는다. cpppj MakeAiCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMakeAiCommandInput(InputEvent input, MakeAiCommandHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (!IsMakeAiCommand(input.Code & 0x03ffffffu))
        {
            return false;
        }

        if ((input.Code & InputCode.Release) != 0)
        {
            return true;
        }

        if (Need(hooks.Editor)() != 0 || Need(hooks.MissionPost)() != 0)
        {
            Need(hooks.MakeAi)(unchecked((uint)input.Y));
        }

        return true;
    }
}

/// <summary>선택 분기에서 현재 모드를 읽고 원문 param2 전체를 전달한다.</summary>
public sealed class MakeAiCommandHooks
{
    /// <summary>현재 Editor 모드 DWORD다.</summary>
    /// <remarks>사용법은 분배 진입 때 먼저 읽는다. 비영이면 missionPost는 읽지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? Editor { get; init; }

    /// <summary>현재 missionPost 모드 DWORD다.</summary>
    /// <remarks>사용법은 Editor가 영일 때만 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? MissionPost { get; init; }

    /// <summary>417fa0의 실제 부모이며 자체 battle 관문과 현재 AI 수명을 유지한다.</summary>
    /// <remarks>사용법은 Editor OR missionPost일 때 원문 param2 전체를 전달한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? MakeAi { get; init; }
}
