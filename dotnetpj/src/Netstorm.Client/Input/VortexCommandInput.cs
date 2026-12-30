using Netstorm.Core.Original;

// 신전 가상 6c의 확인 WORD와 일반 Descend의 서버/지역 WORD를 실제 입력에서 보존한다.
namespace Netstorm.Client.Input;

// 같은 일반 입력 큐와 실제 현재 Session의 경계다.
public static class VortexCommandInput
{
    /// <summary>542f00·542f68·5430c0·542c20의 실제 이름표다.</summary>
    /// <remarks>사용법은 이름 조회 때 순서대로 비교한다. 별칭을 추가하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static readonly (string Name, uint Code)[] Table =
    [
        ("wipeout", 0x0300006fu),
        ("ascend", 0x0300007cu),
        ("descend", 0x030000a7u),
        ("viewmeta", 0x02000013u),
    ];

    /// <summary>이름표의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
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

    /// <summary>보호 PE 이름표의 WipeOut/Ascend/Descend/ViewMeta만 조회하며 별칭을 추가하지 않는다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>네 명령값 중 하나며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. 이름표는 원문처럼 ASCII 대소문자만 무시한다. 원문 네 이름 이외에는 공통 조회를 계속한다. cpppj VortexCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint VortexCommandScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = LowerHead(name);
        // 명령 이름 표에서 같은 이름의 명령 코드를 찾는다.
        foreach ((string text, uint code) in Table)
        {
            if (text == key)
            {
                return code;
            }
        }

        return 0xffffffffu;
    }

    /// <summary>도달한 실제 원문 효과만 요구한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="hook">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 미선택 경계는 요구하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("신전/Descend 입력의 실제 장치 미연결");

    /// <summary>보호 PE 5428b4/5428e8/542990의 명령이다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="command">y 낮은 WORD SID·높은 WORD 인자를 받는 실제 장치다.</param>
    /// <returns>신전 세 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. 화면 갱신·World 교체는 이 분배기의 효과가 아니다. 원문 사용자 입력의 현재 WORD 해석·단락 평가와 객체 반환 무시를 보존한다. cpppj VortexCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchVortexCommandInput(InputEvent input, Action<Sid, uint, ushort>? command)
    {
        uint code = input.Code & 0x03ffffffu;
        if (code != 0x0300006fu && code != 0x0300007cu && code != 0x030000a7u)
        {
            return false;
        }

        if ((input.Code & InputCode.Release) != 0)
        {
            return true;
        }

        uint parameter = unchecked((uint)input.Y);
        var target = new Sid(unchecked((ushort)parameter));
        if (target.Value != 0)
        {
            Need(command)(target, input.Code, unchecked((ushort)(parameter >> 16)));
        }

        return true;
    }

    /// <summary>서버 검증이 끝나도 현재 선택 전역은 쓰지 않는다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="command">비교할 현재 ViewMeta 명령값이다.</param>
    /// <param name="hooks">선택된 원문 분기에서만 요구하는 실제 장치다.</param>
    /// <returns>ViewMeta 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. signed 서버 WORD의 -1·목록 상한을 검사한다. cpppj VortexCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchViewMetaInput(InputEvent input, uint command, ViewMetaInputHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if ((input.Code & 0x03ffffffu) != command)
        {
            return false;
        }

        if ((input.Code & InputCode.Release) != 0)
        {
            return true;
        }

        int server = input.Y >> 16;
        if (server < -1 || server >= Need(hooks.ServerCount)())
        {
            Need(hooks.InvalidServer)();
        }
        else
        {
            Need(hooks.Descend)(unchecked((ushort)unchecked((uint)input.Y)));
        }

        return true;
    }
}

/// <summary>선택된 원문 분기에서만 실제 장치를 요구한다.</summary>
public sealed class ViewMetaInputHooks
{
    /// <summary>00458e60의 현재 시작 서버 행 개수다.</summary>
    /// <remarks>사용법은 ViewMeta 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<int>? ServerCount { get; init; }

    /// <summary>19번 로그 뒤 같은 Config curServer를 "0"으로 쓴다.</summary>
    /// <remarks>사용법은 서버 WORD가 -1 미만·목록 이상일 때 호출한다. 서버 선택을 여기서 바꾸지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? InvalidServer { get; init; }

    /// <summary>낮은 WORD 지역으로 004b3760을 요청한다.</summary>
    /// <remarks>사용법은 서버 WORD가 범위 안일 때 낮은 WORD로 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<ushort>? Descend { get; init; }
}
