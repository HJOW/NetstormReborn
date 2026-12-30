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

    /// <summary>실제 선택된 하위 물리만 요구한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="hook">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 빈 writer를 정상 토글로 세지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T NeedAiInput<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("AI 진단 입력 실제 경계 미연결");

    /// <summary>원문 DWORD 읽기 폭을 보존한다.</summary>
    /// <param name="bytes">현재 BYTE 행이다.</param>
    /// <param name="offset">읽을 오프셋이다.</param>
    /// <returns>낮은 BYTE부터 조립한 DWORD다.</returns>
    /// <remarks>사용법은 토큰·진단 DWORD 조회 때 호출한다. 현재 BYTE만 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static uint AiInputWord(byte[] bytes, int offset)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (offset < 0 || offset > bytes.Length || bytes.Length - offset < 4)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "AI 진단 현재 DWORD 물리 범위");
        }

        uint value = 0;
        // 4바이트를 리틀 엔디언으로 합쳐 32비트 값을 만든다.
        for (int index = 0; index < 4; index++)
        {
            value |= (uint)bytes[offset + index] << (8 * index);
        }

        return value;
    }

    /// <summary>같은 현재 본문+0xb00과 실제 진단 DWORD만 쓰며 원문 추가 관문을 합성하지 않는다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="state">현재 Player·brain·진단 저장소 장치다.</param>
    /// <remarks>사용법은 뗌이 아닐 때 분배에서 호출한다. 원문 raw child의 두 독립 if와 각 선택 지점의 부분 쓰기·실패를 보존한다. cpppj AiDebugCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void ApplyAiDebugCommandState(InputEvent input, AiDebugInputState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        uint code = input.Code & 0x03ffffffu;
        if (code == AiReportingCommand && NeedAiInput(state.Metamap)() == 0 && input.Y > 0)
        {
            uint owner = unchecked((uint)input.Y);
            if (owner >= 9)
            {
                throw new ArgumentOutOfRangeException(nameof(input), "AI Reporting Player owner 물리 범위");
            }

            uint token = AiInputWord(NeedAiInput(state.Player)(owner), 0xb0);
            if (token != 0)
            {
                byte[] body = NeedAiInput(state.Body)(token);
                uint value = AiInputWord(body, 0xb00) == 0 ? 1u : 0u;
                // 바꾼 보고 플래그 값을 본문의 0xb00 위치에 4바이트로 쓴다.
                for (int index = 0; index < 4; index++)
                {
                    body[0xb00 + index] = unchecked((byte)(value >> (8 * index)));
                }
            }
        }

        if (code == DebugSwitchCommand)
        {
            uint address = unchecked((uint)input.Y);
            uint value = NeedAiInput(state.ReadDebug)(address);
            NeedAiInput(state.WriteDebug)(address, value == 29 ? 99u : 29u);
        }
    }

    /// <summary>뗌은 모드·Player·포인터 resolver를 읽지 않고 소비만한다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="state">현재 Player·brain·진단 저장소 장치다.</param>
    /// <returns>두 진단 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. cpppj AiDebugCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchAiDebugCommandInput(InputEvent input, AiDebugInputState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!IsAiDebugCommand(input.Code))
        {
            return false;
        }

        if ((input.Code & InputCode.Release) == 0)
        {
            ApplyAiDebugCommandState(input, state);
        }

        return true;
    }
}

/// <summary>현재 Player·brain·진단 저장소만 빌리고 장치를 열지 않는다.</summary>
public sealed class AiDebugInputState
{
    /// <summary>AIReporting만 현재 MP 관문을 읽으며 양성 새 검사는 하지 않는다.</summary>
    /// <remarks>사용법은 보고 토글 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? Metamap { get; init; }

    /// <summary>현재 owner의 Player 1620BYTE 중 한 행이다.</summary>
    /// <remarks>사용법은 보고 토글 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, byte[]>? Player { get; init; }

    /// <summary>같은 생존 brain 토큰의 본문이며 새 사본을 만들지 않는다.</summary>
    /// <remarks>사용법은 토큰이 비영일 때 읽고 같은 DWORD를 덮어쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, byte[]>? Body { get; init; }

    /// <summary>알려진 안정 전역의 현재 DWORD를 주소 식별자로 읽는다.</summary>
    /// <remarks>사용법은 전환 명령 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, uint>? ReadDebug { get; init; }

    /// <summary>동일 주소 식별자의 실제 저장소에 원시 29/99를 쓴다.</summary>
    /// <remarks>사용법은 전환 명령 진입 때 쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, uint>? WriteDebug { get; init; }
}
