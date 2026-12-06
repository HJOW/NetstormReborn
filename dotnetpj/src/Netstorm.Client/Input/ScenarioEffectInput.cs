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
}
