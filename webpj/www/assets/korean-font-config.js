// 한국어 글꼴의 등록 이름이다. FontFace와 Canvas 글꼴 목록이 같은 이름을 참조한다.
export const KOREAN_FONT_FAMILY = 'Galmuri11';

// Canvas 밖의 단추·입력 창이 쓰는 글꼴 목록이다. 앞의 글꼴에 없는 글자만 뒤의 글꼴로 그리므로
// 한글 글꼴이 있는 기기의 모양은 그대로이고, 없는 기기(Linux 등)에서는 게임이 적재한 갈무리11이 한글을 그린다. (2026-12-28 E3041)
export const UI_FONT_FAMILY = `"Segoe UI", "Malgun Gothic", sans-serif, "${KOREAN_FONT_FAMILY}"`;

// 한국어 글꼴과 라이선스의 데이터 루트 기준 경로이다. 자산 준비와 브라우저 적재가 함께 사용한다.
export const KOREAN_FONT_PATHS = Object.freeze({
    regular: 'fonts/Galmuri11.woff2',
    bold: 'fonts/Galmuri11-Bold.woff2',
    license: 'fonts/Galmuri11-LICENSE.txt',
});
