// 메인 프로세스가 쓰는 DOM/Node 비의존 편집 목록 모델을 CommonJS 호스트 번들로 제공한다.
import { SoloMapCatalog } from '../../../webpj/www/editor/solo-map-catalog.js';
import { createSoloMapListState } from '../../../webpj/www/editor/raw-solo-map-list.js';
import { damagedNsmapFort, decodeNsmap, NsmapError } from '../../../webpj/www/editor/nsmap-document.js'; // 22차 새 맵 파일이다. (2026-12-31 EL-NSMAP-2)

// 사용자 홈 정책의 목록은 원문50개 상한을 제거하며 실제 파일/언어/설정은 메인이 제공한다.
export function createEditorCatalogModel(effects) { return new SoloMapCatalog(effects, { state: createSoloMapListState({ limit: 0x7fffffff }) }); }
// nsmap 바이트에서 목록이 읽을 지도를 꺼낸다. 열 수 없는 파일은 report로 이유를 알리고 손상 표시가 나는 빈 지도를 준다. 새 버전에서 만든 파일도 같다. (2026-12-31 EL-NSMAP-2)
export function editorMapListFort(bytes, report) { try { return decodeNsmap(bytes).fort; } catch (error) { if (!(error instanceof NsmapError)) throw error; report(error.message); return damagedNsmapFort(); } }
