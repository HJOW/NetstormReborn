namespace Netstorm.Client.Display; // 비트맵 표가 없는 외부 글꼴의 플랫폼 그리기 경계 영역이다.

/// <summary>외부 윤곽선 글꼴 한 글자를 그려 달라는 요청이다.</summary>
/// <param name="Face">글꼴 이름이다.</param>
/// <param name="File">프로세스 전용으로 등록할 글꼴 파일의 전체 경로다.</param>
/// <param name="Height">글꼴 생성에 넘기는 논리 높이다.</param>
/// <param name="Weight">굵기다. 일본어 화면은 언제나 400이다.</param>
/// <param name="Italic">기울임 여부다.</param>
/// <param name="Underline">밑줄 여부다.</param>
/// <param name="Strikeout">취소선 여부다.</param>
/// <param name="LatinAscent">함께 쓰는 라틴 글꼴의 기준선 위 높이다. 두 글꼴의 기준선을 맞춘다.</param>
/// <param name="LatinHeight">함께 쓰는 라틴 글꼴의 실제 높이다.</param>
/// <param name="CodePoint">유니코드 BMP 문자다.</param>
/// <remarks>근거: cpppj/src/client/BitmapFont.h의 ExtendedFontSpec. 2026-12-26 DN 2.475(DN-LANG-3)에서 추가했다.</remarks>
public readonly record struct OutlineGlyphRequest(string Face, string File, int Height, int Weight, bool Italic, bool Underline, bool Strikeout,
    int LatinAscent, int LatinHeight, uint CodePoint);

/// <summary>플랫폼이 그린 한 글자의 8비트 픽셀이다. 바탕은 32, 글자는 그 밖의 값이다.</summary>
/// <param name="Pixels">위 행부터 놓인 픽셀이다.</param>
/// <param name="Pitch">한 행의 바이트 간격이다.</param>
/// <param name="Width">글자 셰이프의 폭이다.</param>
/// <param name="Height">글자 셰이프의 높이다.</param>
/// <param name="Advance">왼쪽 여백·잉크·오른쪽 여백을 더한 전진 폭이다.</param>
/// <remarks>2026-12-26 DN 2.475(DN-LANG-3)에서 추가했다.</remarks>
public readonly record struct OutlineGlyphPixels(byte[] Pixels, int Pitch, int Width, int Height, int Advance);

/// <summary>윤곽선 글꼴 한 글자를 그리는 플랫폼 장치다. 그릴 수 없으면 null을 돌려준다.</summary>
/// <param name="request">글꼴·크기·글자 요청이다.</param>
/// <returns>그린 픽셀 또는 null이다.</returns>
public delegate OutlineGlyphPixels? OutlineGlyphSource(OutlineGlyphRequest request);
