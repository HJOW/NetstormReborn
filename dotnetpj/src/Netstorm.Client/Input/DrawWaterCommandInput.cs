// DrawWater 일반 명령의 원문 이름표를 같은 Client 상태에 연결한다.
namespace Netstorm.Client.Input;

// 일반 물결 배경 선택과 구별되는 원문의 진단 사각형 표시 명령이다.
public static class DrawWaterCommandInput
{
    /// <summary>00542760의 실제 명령이며 기본 메뉴 항목을 추가하지 않는다.</summary>
    /// <remarks>사용법은 이름 조회 때 비교한다. cpppj client/DrawWater.h와 같고 GameMenuCommands.DrawWaterCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint DrawWaterCommand = 0x0200001au;

    /// <summary>실제 원문 이름표의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 앞부분이다.</returns>
    /// <remarks>사용법은 이름 조회 때 호출한다. 영역 finder·객체 표시 본체(RawDrawWater)는 후속 단위에서 잇는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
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

    /// <summary>실제 원문 이름표의 ASCII 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>DrawWater 명령값이며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint DrawWaterScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return LowerHead(name) == "drawwater" ? DrawWaterCommand : 0xffffffffu;
    }
}
