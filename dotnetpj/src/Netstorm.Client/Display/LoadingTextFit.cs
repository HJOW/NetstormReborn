// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 LoadingTextFit 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>시작 로딩 화면의 글자가 화면을 벗어나거나 서로 겹치지 않게 크기를 정한다.</summary>
/// <remarks>
/// 로딩 글자는 원본처럼 포인트 크기라 Windows 화면 배율이 크면 화소 높이도 커진다. 논리 화면은 640까지 좁아질 수 있어 상한이 필요하다.
/// 배율 100%에서는 모든 언어의 문구가 상한 안에 들어가 전과 같다. 2027-01-03 DN-DPI-1(2.531)에서 추가했다.
/// </remarks>
public static class LoadingTextFit
{
    /// <summary>오른쪽 아래 두 줄이 쓸 수 있는 가장 넓은 폭이다. 왼쪽 아래의 NVIDIA 표기가 들어갈 절반을 남긴다.</summary>
    /// <param name="screenWidth">논리 화면의 폭이다.</param>
    /// <param name="margin">글자와 화면 가장자리 사이의 여백이다.</param>
    /// <returns>화소 단위의 폭이다.</returns>
    public static int TextLimit(int screenWidth, int margin) => screenWidth / 2 - 2 * margin;

    /// <summary>글자 폭이 자리보다 넓으면 그 비율만큼 높이를 줄인다.</summary>
    /// <param name="height">처음 정한 글자 높이다.</param>
    /// <param name="measured">그 높이로 잰 폭이다.</param>
    /// <param name="available">쓸 수 있는 폭이다.</param>
    /// <returns>자리에 들어가는 높이다. 이미 들어가면 처음 높이 그대로이고 1보다 작아지지 않는다.</returns>
    public static int Height(int height, int measured, int available)
        => measured <= available || measured <= 0 ? height : Math.Max(1, (int)((long)height * Math.Max(0, available) / measured));
}
