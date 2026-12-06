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

    /// <summary>보호 PE 이름표의 WipeOut/Ascend/Descend/ViewMeta만 조회하며 별칭을 추가하지 않는다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>네 명령값 중 하나며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. 이름표는 원문처럼 ASCII 대소문자만 무시한다. 원문 네 이름 이외에는 공통 조회를 계속한다. cpppj VortexCommandInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint VortexCommandScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = LowerHead(name);
        foreach ((string text, uint code) in Table)
        {
            if (text == key)
            {
                return code;
            }
        }

        return 0xffffffffu;
    }
}
