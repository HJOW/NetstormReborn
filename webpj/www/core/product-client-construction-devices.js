// 실제 Client 건설 설정·화면·생산·안내 장치를 호출 시점의 같은 앱에서 선택한다.
import { currentAllocationBytes } from './current-allocation-bytes.js';
import { decodeOriginalText } from '../assets/text-encoding.js';
import { formatWarningMessage } from '../ui/message-gump.js';

// 원본 Player 간헐천 범위 진단의 enum 순서다.
const BOUNDS_DESCRIPTIONS = Object.freeze(['참여하지 않은 Player', 'metamap PlayerId', '전투 밖 배치', 'Player1..8 범위', 'Canon 프레임 부재']);

// 실제 선택 위치에서 현재 Client 장치가 없으면 명시 오류로 남긴다.
function need(value, message) { if (!value) throw new Error(message); return value; }

// 사용: buildProductConstructionDevices(app). 구성 시 World·Player·난수나 UI를 조회하지 않는다.
export function buildProductConstructionDevices(app) {
    if (!app || typeof app !== 'object') throw new TypeError('제품 건설 장치의 실제 앱 필요');
    return {
        configInt: (key, fallback) => need(app._gameData, '건설 설정의 실제 Client 미연결').readInt(key, fallback).value | 0,
        wallSeconds: () => need(app._gameClock, '건설의 실제 벽시계 미연결').wallSeconds(),
        refresh: () => { need(app._clientRenderer, '건설의 실제 Renderer 미연결').invalidateAll(); },
        negativeQuantity: () => { console.error('로컬 간헐천 원본 진단: reps >= 0'); },
        boundsAssertion: code => { if (!Number.isInteger(code) || code < 0 || code >= BOUNDS_DESCRIPTIONS.length) throw new RangeError('Player 간헐천 범위 진단 번호 오류'); console.error(`Player 간헐천 범위 원본 진단: ${BOUNDS_DESCRIPTIONS[code]}`); },
        allocationBytes: currentAllocationBytes,
        themeMode: () => need(app._gameData, '영역의 실제 설정 미연결').readInt('theammode', 1).value >>> 0,
        refreshProduction: () => { need(app._clientGump, '영역 생산 갱신의 실제 Gump 미연결').input().route(0x02000003, 0, 0, true); },
        format: formatWarningMessage,
        tell: text => { need(app._mainMenu, '건설 비용 안내의 실제 현재 Tell UI 미연결'); app._openTell(decodeOriginalText(Uint8Array.from(text, letter => letter.charCodeAt(0)))); },
    };
}
