// ModLanSnapshot.cpp처럼 검증 원문/신뢰 자료/구성을 같은 전투 값 사본으로 고정한다.
import {makeModLanConfig} from './mod-lan-config.js';
// JSON 자료의 모든 자식도 읽기 전용으로 만들고 caller 원문은 변경하지 않는다.
function freeze(value) { if(value&&typeof value==='object'){for(const child of Object.values(value))freeze(child);Object.freeze(value);}return value; } // 실제 값 트리만 순회하며 guest 함수는 받지 않는다.
// entry를 실행하지 않고 대기실→게임/복구까지 보유할 독립 값 사본을 반환한다.
export function freezeModLanSnapshot(packages,sources={}) { const copied=structuredClone(packages),trusted=copied.length?structuredClone(sources):{},config=makeModLanConfig(copied,trusted);return freeze({packages:copied,sources:trusted,config}); }
