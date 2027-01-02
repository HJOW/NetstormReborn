// 일반 입력의 글꼴/음질 변경을 기존 현재 캐시·Config·장치 수명에 전달한다.
using Netstorm.Client.Display;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 PresentationCommandInput, PresentationCommandHooks 형식이 있다.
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

    /// <summary>기존 FontStore가 글리프를 파기하기 전에 host Renderer의 주소 캐시를 명시 반납한다.</summary>
    /// <param name="fonts">기존 글꼴 참조를 유지한 채 캐시를 다시 만드는 실제 소유자다.</param>
    /// <param name="renderer">글리프 셰이프 주소로 저장한 압축 해제 이미지의 현재 소비자다.</param>
    /// <param name="face">요청한 글꼴 이름이다.</param>
    /// <remarks>사용법은 글꼴 변경 확정 때 호출한다. 이전 글리프 주소가 재사용되기 전에 표시 캐시를 반납하고 같은 FontStore를 재생성한다. 원문에는 없는 호스트 표시 캐시의 수명 처리다. cpppj PresentationCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void RebuildPresentationFonts(FontStore fonts, Renderer renderer, string? face)
    {
        ArgumentNullException.ThrowIfNull(fonts);
        ArgumentNullException.ThrowIfNull(renderer);
        renderer.ClearDecodedImages();
        fonts.Rebuild(face);
    }

    /// <summary>도달한 분기의 누락만 명시 오류로 거부한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="hook">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 빈 성공으로 원문 효과를 건너뛰지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T NeedPresentation<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("글꼴/음질 명령의 실제 경계 미연결");

    /// <summary>공통 뗌과 선택 분기의 실패 순서를 보존해 현재 부모로 전달한다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="hooks">선택한 원문 분기의 실제 경계다.</param>
    /// <returns>두 표시 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. cpppj PresentationCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchPresentationCommandInput(InputEvent input, PresentationCommandHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint code = input.Code & 0x03ffffffu;
        if (!IsPresentationCommand(code))
        {
            return false;
        }

        if ((input.Code & InputCode.Release) != 0)
        {
            return true;
        }

        if (code == ChangeFontFaceCommand)
        {
            string? face = NeedPresentation(hooks.FontFace)(input.Y);
            NeedPresentation(hooks.RebuildFonts)(face);
            int height = NeedPresentation(hooks.Height)();
            int width = NeedPresentation(hooks.Width)();
            NeedPresentation(hooks.Invalidate)(0, 0, width, height, 0);
            string current = NeedPresentation(hooks.CurrentFontFace)();
            NeedPresentation(hooks.Set)("fontFaceName", current);
            return true;
        }

        NeedPresentation(hooks.CloseSound)();
        NeedPresentation(hooks.Config)("soundQuality=" + input.Y.ToString());
        NeedPresentation(hooks.Sound)("priestmove.wav", 0, 0, 0, 0, 0);
        return true;
    }
}

/// <summary>선택한 원문 분기에서만 실제 경계를 요구한다.</summary>
public sealed class PresentationCommandHooks
{
    /// <summary>4a2df0의 현재 OS 목록 인덱스이며 범위 밖은 NULL을 뜻한다.</summary>
    /// <remarks>사용법은 글꼴 분기 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<int, string?>? FontFace { get; init; }

    /// <summary>NULL은 Arial, 유효 빈 이름은 빈 이름으로 같은 장기 FontStore를 재생성한다.</summary>
    /// <remarks>사용법은 글꼴 분기에서 조회 직후 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string?>? RebuildFonts { get; init; }

    /// <summary>캐시 재생성 뒤 현재 화면 높이이며 원문은 H를 먼저 읽는다.</summary>
    /// <remarks>사용법은 글꼴 분기에서 재생성 뒤 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<int>? Height { get; init; }

    /// <summary>캐시 재생성 뒤 현재 화면 폭이다.</summary>
    /// <remarks>사용법은 글꼴 분기에서 높이 다음에 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<int>? Width { get; init; }

    /// <summary>499370의 전체 화면 0/0/W/H/0을 전달한다.</summary>
    /// <remarks>사용법은 글꼴 분기에서 크기 조회 뒤 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<int, int, int, int, uint>? Invalidate { get; init; }

    /// <summary>전체 dirty 뒤 4a2e30의 현재 최대 31BYTE 이름이다.</summary>
    /// <remarks>사용법은 글꼴 분기에서 무효화 뒤 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<string>? CurrentFontFace { get; init; }

    /// <summary>4414d0의 실제 Config Set/동기 알림이다.</summary>
    /// <remarks>사용법은 글꼴 분기 끝에서 현재 이름으로 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string, string>? Set { get; init; }

    /// <summary>4a8ef0의 기존 음악 스레드 합류·버퍼/장치 종료 부모다.</summary>
    /// <remarks>사용법은 음질 분기 진입 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? CloseSound { get; init; }

    /// <summary>441580의 실제 설정문 파서다.</summary>
    /// <remarks>사용법은 음질 분기에서 signed %d 서식으로 호출한다. 장치는 허용 0..3으로 낮추고 Config 원시 값은 보존한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string>? Config { get; init; }

    /// <summary>재해석 성공 뒤 priestmove.wav와 다섯 0을 기존 SoundPlayer에 넘긴다.</summary>
    /// <remarks>사용법은 음질 분기 끝에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string, int, int, int, int, int>? Sound { get; init; }
}
