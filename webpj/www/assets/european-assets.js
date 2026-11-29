// 유럽어는 원본 Windows-1252 비트맵 글리프와 공통 UTF-8 본문을 함께 사용한다.
import { decodeOriginalText } from './text-encoding.js';
import { XlatTable } from './xlat.js';

// 현재 지원하는 유럽 언어다. 공개 자산 묶음 이름/본문 확장자와 같다.
export const EUROPEAN_LANGUAGES = Object.freeze(['german', 'french', 'spanish']);

// 내려받은 번역표와 본문을 느슨한 파일로 제공한다. 글꼴용 외부 접속은 필요 없다.
export function buildEuropeanSupport(files, language) {
    if (!EUROPEAN_LANGUAGES.includes(language)) throw new RangeError('지원하지 않는 유럽 언어');
    const bytes = files.get(`d/xlat.${language}`);
    if (!bytes) throw new Error(`필수 번역표 누락: ${language}`);
    const translations = new XlatTable(decodeOriginalText(bytes));
    return Object.freeze({ translate: (text) => translations.translate(text), translations,
        languageFiles: new Map([...files].filter(([name]) => name.endsWith(`.${language}`))) });
}
