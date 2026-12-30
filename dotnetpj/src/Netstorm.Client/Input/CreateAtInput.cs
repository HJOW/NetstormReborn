// 일반 CreateAt 이름/전체 DWORD 인자를 같은 현재 Runtime 생성 부모에 연결한다.
namespace Netstorm.Client.Input;

// 미노출 관리 명령의 기본 UI 노출은 추가하지 않는다.
public static class CreateAtInput
{
    /// <summary>00542a74의 실제 일반 명령이다.</summary>
    /// <remarks>사용법은 이름 조회 때 비교한다. cpppj client/CreateAtInput.h와 같고 GameMenuCommands.CreateAtCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint CreateAtCommand = 0x020000e0u;

    /// <summary>원문 이름표의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 앞부분이다.</returns>
    /// <remarks>사용법은 이름 조회 때 첫 NUL 뒤를 원문 이름으로 해석하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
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

    /// <summary>원문 이름표의 ASCII 대소문자 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>CreateAt 명령값이며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj CreateAtInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint CreateAtScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return LowerHead(name) == "createat" ? CreateAtCommand : 0xffffffffu;
    }

    /// <summary>Guide/Gump/release 뒤 Editor OR mission이며 param2의 문자열 토큰을 그대로 전달한다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="editor">편집 모드면 참이다.</param>
    /// <param name="mission">미션 중이면 참이다.</param>
    /// <param name="create">실제 현재 Runtime 생성 부모다.</param>
    /// <returns>CreateAt 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. Console/정지/로컬 소유자 조건을 새로 붙이지 않는다. cpppj CreateAtInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchCreateAtInput(InputEvent input, bool editor, bool mission, Action<uint>? create)
    {
        if ((input.Code & 0x03ffffffu) != CreateAtCommand)
        {
            return false;
        }

        if ((input.Code & InputCode.Release) != 0 || (!editor && !mission))
        {
            return true;
        }

        if (create is null)
        {
            throw new InvalidOperationException("CreateAt의 실제 현재 Runtime 생성 부모 미연결");
        }

        create(unchecked((uint)input.Y));
        return true;
    }
}
