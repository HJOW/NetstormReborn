// 영문 Editor에서도 시나리오의 한글 문구/이름을 배포판의 갈무리11로 표시한다. 번역/선택 언어는 바꾸지 않는다.
import { UnicodeFontProvider } from '../../../webpj/www/assets/unicode-font.js';
import { KOREAN_FONT_PATHS } from '../../../webpj/www/assets/korean-font-config.js';
import { createCanvasGlyphRasterizer } from '../../../webpj/www/platform/glyph-rasterizer.js';

// 같은 현재 FontSet에 필요한 두 로컬 글꼴만 준비한다. 늦은 완료로 다른 앱 세대의 글꼴을 바꾸지 않는다.
export async function prepareScenarioFonts(app) {
    const fonts = app._resources.fonts; if (fonts.unicode) return;
    const loader = app._assetLoader, document = app._root.ownerDocument;
    const read = (path) => { const entry = loader?.manifest?.files.find((item) => item.path === path); if (!entry) throw new Error('Scenario 로컬 글꼴 자산 부재:' + path); return loader.loadFile(entry); };
    const [regular, bold] = await Promise.all([read(KOREAN_FONT_PATHS.regular), read(KOREAN_FONT_PATHS.bold)]);
    const rasterizer = await createCanvasGlyphRasterizer({ document, regular, bold });
    if (app._resources?.fonts !== fonts) throw new Error('Scenario 글꼴 준비 중 앱 세대가 바뀌었습니다');
    fonts.unicode ??= new UnicodeFontProvider(rasterizer);
}
