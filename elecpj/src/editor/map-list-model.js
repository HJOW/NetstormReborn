// 커스텀 맵 목록 창의 검색과 페이지 계산, 여섯 언어 문구다. 화면과 파일을 다루지 않는다. cpppj client/MapListModel과 같은 규칙이며 shared/editor-map-list 표본으로 맞춘다. (2027-01-01 EL-MAPLIST-1)
// 사용: mapListView(names, query, page, rows) → { page, pages, found, rows: [원래 번호] }, mapListPhrase('Search', 'korean') → '검색'.
import { NSMAP_LANGUAGES } from '../../../webpj/www/editor/nsmap-document.js';

export const MAP_LIST_ROW_HEIGHT = 17; // 메뉴 한 줄의 픽셀 높이다.
const MINIMUM_ROWS = 10, MAXIMUM_ROWS = 25, RESERVED = 200; // 최소·최대 줄 수와, 목록 말고 제목·검색 칸·버튼이 쓰도록 남기는 화면 높이다.
// 이름 → [영어, 한국어, 일본어, 독일어, 프랑스어, 스페인어]다. 순서는 NSMAP_LANGUAGES와 같다.
export const MAP_LIST_PHRASES = Object.freeze({
    Title: ['Load Battle Map', '전투 맵 불러오기', '戦闘マップを読み込む', 'Schlachtkarte laden', 'Charger la carte de bataille', 'Cargar mapa de batalla'],
    Search: ['Search', '검색', '検索', 'Suche', 'Recherche', 'Buscar'],
    Empty: ['No matching maps', '맞는 맵이 없습니다', '一致するマップがありません', 'Keine passenden Karten', 'Aucune carte trouvée', 'No hay mapas coincidentes'],
    Create: ['Create New Map', '새 맵 만들기', '新しいマップを作成', 'Neue Karte erstellen', 'Créer une nouvelle carte', 'Crear nuevo mapa'],
    Cancel: ['Cancel', '취소', 'キャンセル', 'Abbrechen', 'Annuler', 'Cancelar'],
});
// 그 언어의 문구다. 모르는 언어는 영어로 준다.
export function mapListPhrase(name, language) { const at = NSMAP_LANGUAGES.indexOf(language); return MAP_LIST_PHRASES[name][at < 0 ? 0 : at]; }

// 논리 화면 높이에 맞는 한 페이지의 줄 수다.
export function mapListPageRows(height) { return Math.min(MAXIMUM_ROWS, Math.max(MINIMUM_ROWS, Math.trunc((height - RESERVED) / MAP_LIST_ROW_HEIGHT))); }
// 비교를 위해 영문 대문자를 소문자로, 밑줄을 공백으로 바꾼다. 그 밖의 글자는 그대로 둔다.
function fold(text) { return text.replace(/[A-Z]/gu, (letter) => letter.toLowerCase()).replaceAll('_', ' '); }
// 목록을 거르고 page번째 페이지를 만든다. 검색어 앞뒤의 공백은 무시하고, page가 범위를 벗어나면 가까운 끝으로 맞춘다.
export function mapListView(names, query, page, rows) {
    const key = fold(query).replace(/^ +| +$/gu, ''), found = [];
    names.forEach((name, index) => { if (fold(name).includes(key)) found.push(index); }); // 원래 순서를 지킨다.
    const pages = Math.max(1, Math.ceil(found.length / rows)), current = Math.min(Math.max(page, 0), pages - 1);
    return { page: current, pages, found: found.length, rows: found.slice(current * rows, (current + 1) * rows) };
}
