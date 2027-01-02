// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 WindowPlacement 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>전체 화면에서 창으로 돌아올 때 창을 놓을 자리를 정한다.</summary>
/// <remarks>전에는 전체 화면의 (0,0)에 그대로 남아 제목 표시줄이 화면 위로 나갔다. 2027-01-03 DN-WINPOS-1(2.532)에서 추가했다.</remarks>
public static class WindowPlacement
{
    /// <summary>창 안쪽의 왼쪽 위 좌표를 구한다.</summary>
    /// <param name="saved">전체 화면으로 가기 전의 안쪽 좌표다. 처음부터 전체 화면이었으면 null이다.</param>
    /// <param name="client">창 안쪽의 폭과 높이다.</param>
    /// <param name="border">왼쪽·위·오른쪽·아래 테두리 두께다. 위는 제목 표시줄을 포함한다.</param>
    /// <param name="display">화면의 폭과 높이다.</param>
    /// <returns>기억한 자리가 있으면 그대로, 없으면 테두리까지 포함해 화면 가운데다. 창이 화면보다 커도 제목 표시줄은 화면 안에 둔다.</returns>
    public static (int X, int Y) AfterFullscreen((int X, int Y)? saved, (int Width, int Height) client,
        (int Left, int Top, int Right, int Bottom) border, (int Width, int Height) display)
        => saved ?? (border.Left + Math.Max(0, (display.Width - client.Width - border.Left - border.Right) / 2),
            border.Top + Math.Max(0, (display.Height - client.Height - border.Top - border.Bottom) / 2));
}
