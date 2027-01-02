// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 KoreanFontFamily 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>
/// 한국어 표시에 쓰는 외부 갈무리11 비트맵 글꼴의 공통 이름·파일·격자다.
/// 사용법: 게임 실행 파일 옆 fonts 디렉토리의 파일을 <see cref="EmbeddedBitmapFont.Load"/>로 읽고,
/// 한글 확장 글자는 <see cref="CellWidth"/> 폭과 <see cref="BaselineAbove"/> 기준선 위 줄 수로 그린다.
/// 2026-12-05 1.794에서 AGENTS.md의 갈무리11 지정과 cpppj D8 결정(칸12·기준선12)을 DN R8 6차 선행 장치로 추가했다.
/// </summary>
public static class KoreanFontFamily
{
    /// <summary>표시 설정의 한국어 글꼴 이름이다.</summary>
    public const string Name = "Galmuri11";

    /// <summary>일반 비트맵 TTF의 실행 파일 상대 경로다.</summary>
    public const string RegularFile = "fonts/Galmuri11Bitmap-Regular-2.40.4.ttf";

    /// <summary>굵은 비트맵 TTF의 실행 파일 상대 경로다.</summary>
    public const string BoldFile = "fonts/Galmuri11Bitmap-Bold-2.40.4.ttf";

    /// <summary>한글 확장 글자의 고정 칸 전진 폭(픽셀)이다.</summary>
    public const int CellWidth = 12;

    /// <summary>확장 글자 기준선 위로 확보하는 줄 수다. 작은 슬롯에서도 윗줄이 잘리지 않게 한다.</summary>
    public const int BaselineAbove = 12;
}
