// 메인 프로세스가 쓰는 DOM/Node 비의존 편집 목록 모델을 CommonJS 호스트 번들로 제공한다.
import { SoloMapCatalog } from '../editor/solo-map-catalog.js';
import { createSoloMapListState } from '../editor/raw-solo-map-list.js';

// 사용자 홈 정책의 목록은 원문50개 상한을 제거하며 실제 파일/언어/설정은 메인이 제공한다.
export function createEditorCatalogModel(effects) { return new SoloMapCatalog(effects, { state: createSoloMapListState({ limit: 0x7fffffff }) }); }
