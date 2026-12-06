// 메타 포인터의 폴링 강조와 모드6 바다 클릭 예약을 같은 실제 입력 FIFO에 연결한다.
using Netstorm.Client.Display;
using Netstorm.Core.Original;

namespace Netstorm.Client.Input;

// 원문 ClientMetaPointerInput의 화면 밖·잠금·모드 분기를 현재 선택·커서 장치에 연결한다.
public static class ClientMetaPointerInput
{
    /// <summary>항해 위치 예약 명령(chalsailpos)이다.</summary>
    /// <remarks>사용법은 모드6 분배 때 큐에 넣는다. cpppj client/GameMenuCommands.cpp의 chalsailpos와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint MetaSailPositionCommand = 0x0200006cu;

    /// <summary>원문 Pack의 사건 좌표 역투영 포장이다.</summary>
    /// <param name="x">역투영한 월드 가로다.</param>
    /// <param name="y">역투영한 월드 세로다.</param>
    /// <returns>가로 상위·세로 하위 WORD를 포장한 값이다.</returns>
    /// <remarks>사용법은 모드6 분배 때 호출한다. 원문처럼 유한·범위 밖은 0으로 자르고 하위 DWORD만 쓴 뒤 가로를 16비트 왼쪽으로 민다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint PackMetaSail(float x, float y)
    {
        uint lowX = unchecked((uint)RawCameraView.FtolLow(x));
        uint lowY = unchecked((uint)RawCameraView.FtolLow(y));
        return unchecked((lowX << 16) | (lowY & 0xffffu));
    }

    /// <summary>원문 Inside의 현재 폴링 좌표 영역 판정이다.</summary>
    /// <param name="view">현재 메타 지도 영역이다.</param>
    /// <param name="mouseX">현재 폴링한 화면 가로다.</param>
    /// <param name="mouseY">현재 폴링한 화면 세로다.</param>
    /// <returns>영역 안이면 참이다.</returns>
    /// <remarks>사용법은 모드6 분배 때 확인한다. 사건 좌표가 아니라 앞선 폴링 좌표를 읽는 원문 순서를 지킨다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsInsideMetaView(ScreenRect view, int mouseX, int mouseY)
    {
        return view.Left <= mouseX && mouseX < view.Right && view.Top <= mouseY && mouseY < view.Bottom;
    }

    /// <summary>원문 모드6의 빈 바다 클릭 분배다.</summary>
    /// <param name="evt">이번 클릭 사건이다.</param>
    /// <param name="view">현재 메타 지도 영역이다.</param>
    /// <param name="mouseX">앞선 폴링한 화면 가로다.</param>
    /// <param name="mouseY">앞선 폴링한 화면 세로다.</param>
    /// <param name="project">화면점을 월드점으로 바꾸는 실제 역투영이다.</param>
    /// <param name="pushCommand">같은 실제 입력 FIFO 예약이다.</param>
    /// <param name="highlight">현재 강조 모드 쓰기다.</param>
    /// <returns>모드6은 영역 밖에서도 소비하므로 항상 참이다.</returns>
    /// <remarks>사용법은 선택 모드가 6일 때 호출한다. 영역 안에서만 사건 좌표를 역투영·포장해 0x0200006c를 x=0·y=값으로 예약하고 강조를 끈다. 물리 입력이나 상태 직접 변경 대신 FIFO만 쓴다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMetaModeSix(InputEvent evt, ScreenRect view, int mouseX, int mouseY, Func<int, int, (float X, float Y)> project, Action<uint, int, int> pushCommand, Action<uint> highlight)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(pushCommand);
        ArgumentNullException.ThrowIfNull(highlight);
        if (IsInsideMetaView(view, mouseX, mouseY))
        {
            (float worldX, float worldY) = project(evt.X, evt.Y);
            uint packed = PackMetaSail(worldX, worldY);
            pushCommand(MetaSailPositionCommand, 0, unchecked((int)packed));
            highlight(0);
        }

        return true;
    }

    /// <summary>원문 Poll의 현재 이동 강조·실제 활성 커서 갱신이다.</summary>
    /// <param name="pointer">현재 폴링 사건이다.</param>
    /// <param name="lockDepth">조각을 든 깊이이며 0이면 미리보기가 없다.</param>
    /// <param name="mode">현재 선택 모드다.</param>
    /// <param name="selected">현재 선택 SID다.</param>
    /// <param name="mouseX">현재 폴링한 화면 가로다.</param>
    /// <param name="mouseY">현재 폴링한 화면 세로다.</param>
    /// <param name="updateCursor">조각이 없을 때 실제 커서 위치 갱신이다.</param>
    /// <param name="project">폴링 좌표를 월드점으로 바꾸는 실제 역투영이다.</param>
    /// <param name="highlight">모드2·5에서 같은 운반체 강조 본체다.</param>
    /// <remarks>사용법은 오버레이 뒤 매 프레임 호출한다. 창 밖이면 갱신하지 않고, 잠금이 풀리면 커서만 갱신하며, 모드2·5에서만 폴링 좌표를 절삭해 같은 선택 강조를 호출한다. 별도 프레임·통신 진행은 하지 않는다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void PollMetaPointer(InputEvent pointer, uint lockDepth, int mode, uint selected, int mouseX, int mouseY, Action<int, int> updateCursor, Func<int, int, (float X, float Y)> project, Action<uint, RawPathPoint, uint> highlight)
    {
        if ((pointer.Code & InputCode.Outside) != 0)
        {
            return;
        }

        if (lockDepth == 0)
        {
            ArgumentNullException.ThrowIfNull(updateCursor);
            updateCursor(pointer.X, pointer.Y);
            return;
        }

        if (mode == 2 || mode == 5)
        {
            ArgumentNullException.ThrowIfNull(project);
            ArgumentNullException.ThrowIfNull(highlight);
            (float worldX, float worldY) = project(mouseX, mouseY);
            (float truncatedX, float truncatedY) = RawCursorPosition.TruncatePoint(worldX, worldY);
            highlight(selected, new RawPathPoint(truncatedX, truncatedY), 0);
        }
    }
}
