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

    /// <summary>원문은 현재 비영 전체 DWORD를 0으로 만들며 redraw 저장소가 flag 저장소보다 먼저다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="enabled">현재 진단 표시 DWORD이며 호출자가 보관한다.</param>
    /// <param name="worldRedraw">같은 월드 다시 그리기 DWORD이며 호출자가 보관한다.</param>
    /// <returns>DrawWater 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. 영역 finder·객체 표시 본체는 후속 단위에서 잇는다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchDrawWater(InputEvent input, ref uint enabled, ref uint worldRedraw)
    {
        if ((input.Code & 0x03ffffffu) != DrawWaterCommand)
        {
            return false;
        }

        if ((input.Code & InputCode.Release) != 0)
        {
            return true;
        }

        uint next = enabled == 0 ? 1u : 0u;
        worldRedraw = 1;
        enabled = next;
        return true;
    }
}
