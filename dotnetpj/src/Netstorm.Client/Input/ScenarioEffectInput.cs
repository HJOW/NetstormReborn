// 시나리오의 일반 연기·화면 번개·명시 무동작 명령을 같은 일반 입력에 연결한다.
namespace Netstorm.Client.Input;

// 메뉴/대본이 공유하는 원문 명령이다.
public static class ScenarioEffectInput
{
    /// <summary>원문 이름표 5427cc의 연기 명령 번호다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/ScenarioEffectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint SmokeCommand = 0x02000035u;

    /// <summary>원문 이름표 5429cc의 번개 명령 번호다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. cpppj client/ScenarioEffectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint LightningCommand = 0x020000b6u;

    /// <summary>원문 이름표 542acc의 무작위 포 생성 명령 번호다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. 일반 대본 입력은 원문처럼 무동작이다. cpppj client/ScenarioEffectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint RandomGunsCommand = 0x020000f6u;

    /// <summary>00543418→00542b3c의 실제 등록 이름·명시 제외 코드다.</summary>
    /// <remarks>사용법은 이름 조회·분류 때 비교한다. 일반 대본 입력은 원문처럼 무동작이며 개발자 F7의 실제 객체·프로세스 덤프와 구별한다. cpppj client/ScenarioEffectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint DumpSquidsCommand = 0x0200011bu;

    /// <summary>원문 등록 철자의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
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

    /// <summary>원문 등록 철자를 사용하며 다른 도움말·진단 명령의 별칭을 추가하지 않는다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>네 명령값 중 하나며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj ScenarioEffectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint ScenarioEffectScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = LowerHead(name);
        if (key == "startsmoke")
        {
            return SmokeCommand;
        }

        if (key == "lightning")
        {
            return LightningCommand;
        }

        if (key == "createrandomguns")
        {
            return RandomGunsCommand;
        }

        if (key == "dumpsquids")
        {
            return DumpSquidsCommand;
        }

        return 0xffffffffu;
    }

    /// <summary>UI 버튼 허용과 입력 소비가 같은 네 코드를 사용한다.</summary>
    /// <param name="command">검사할 명령값이다.</param>
    /// <returns>네 명령 중 하나면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 분류 때 호출한다. 플래그를 제외해 확인한다. cpppj ScenarioEffectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsScenarioEffectCommand(uint command)
    {
        command &= 0x03ffffffu;
        return command == SmokeCommand || command == LightningCommand || command == RandomGunsCommand || command == DumpSquidsCommand;
    }

    /// <summary>실제 도달한 표시 경계만 요구한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="hook">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 호출되지 않는 장치는 허용하지만 선택된 부모의 누락은 조용한 성공으로 바꾸지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("시나리오 표시의 실제 장치 미연결");

    /// <summary>원문 두 생성 호출에는 메뉴·소유자·Edit·미션 관문이 없다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="hooks">실제 표시 경계 장치다.</param>
    /// <returns>네 표시 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. 두 제외 이름은 실제 일반 입력에서 효과 없이 제외하며 조회·덤프 장치를 호출하지 않는다. cpppj ScenarioEffectInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchScenarioEffectInput(InputEvent input, ScenarioEffectInputHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint code = input.Code & 0x03ffffffu;
        if (!IsScenarioEffectCommand(code))
        {
            return false;
        }

        if ((input.Code & InputCode.Release) != 0 || code == RandomGunsCommand || code == DumpSquidsCommand)
        {
            return true;
        }

        if (code == SmokeCommand)
        {
            Need(hooks.Smoke)(unchecked((uint)input.Y), 0, 0);
        }
        else
        {
            int width = Need(hooks.Width)();
            uint parent = Need(hooks.Technology)();
            Need(hooks.Lightning)(parent, [0, 60], [width, 60], 20.0f);
        }

        return true;
    }
}

/// <summary>실제 현재 월드와 표시 생성 부모 사이의 원문 관문이다.</summary>
public sealed class ScenarioEffectInputHooks
{
    /// <summary>004a8660의 전체 부모 인자와 두 0 오프셋이다.</summary>
    /// <remarks>사용법은 연기 분기 진입 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, int, int>? Smoke { get; init; }

    /// <summary>기술 조회 전에 읽는 현재 00531860 화면 폭이다.</summary>
    /// <remarks>사용법은 번개 분기에서 기술보다 먼저 읽는다. 기술 조회 효과가 폭을 바꿔도 원문 선행 push 값을 사용한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<int>? Width { get; init; }

    /// <summary>0048fc60의 현재 기술 부모 조회이며 새 객체 생성으로 대체하지 않는다.</summary>
    /// <remarks>사용법은 번개 분기에서 폭 다음에 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? Technology { get; init; }

    /// <summary>00472770의 부모·시작·종료·수명이다.</summary>
    /// <remarks>사용법은 번개 분기 끝에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, int[], int[], float>? Lightning { get; init; }
}
