// 21차 캠페인 "Keep Your Island Pure" 의 화면 문구를 만드는 모듈이다. 문구 틀은 언어별 목록 대본(KeepIsland.<언어>)에서 읽어 자리표시 %1·%2 를 채운다. DOM 을 쓰지 않는다.
// 사용: keepIslandStatusText(status, (key) => data.get(`KeepIsland.${key}`)) → 위쪽 표시 줄(두 줄), fillKeepIslandResult(본문, waves) → 플레이 시간·파괴한 적 수를 채운 승리 창 본문.
// (2026-12-29 E3056: AGENTS.md 21차 캠페인 추가)
import { Config } from '../assets/config.js';
import { keepIslandClock } from './keep-island-waves.js';
import { KEEP_ISLAND_LIST } from './keep-island-setup.js';

// Game 메뉴의 "다음 웨이브 바로 시작" 행이 보내는 Tell 대상이다.
export const KEEP_ISLAND_NEXT_WAVE_TARGET = 'Patch1101.KeepIslandNextWave';

// 유닛 메뉴의 업그레이드 행이 보내는 Tell 대상의 앞부분이다. 뒤에 `(유닛 번호)` 가 붙는다. (2026-12-29 E3066)
const UPGRADE_TARGET = 'Patch1101.KeepIslandUpgrade';

// 목록 대본에서 읽는 문구의 키이다.
const TEXT_KEYS = Object.freeze(['textWave', 'textCountdown', 'textEnemies', 'textNextWave', 'textUpgrade', 'textUpgradeBusy', 'textUpgradeMax']);

// 게임 데이터의 현재 언어 목록 대본에서 문구 틀을 읽어 { 키: 문구 } 로 돌려준다. 그 언어 파일이 없으면 게임 데이터의 규칙대로 영어를 읽는다.
export function readKeepIslandTexts(data) {
    const config = new Config(data.registry);
    try { data.loadFile(config, `\\D\\${KEEP_ISLAND_LIST}.${data.language}`); return Object.fromEntries(TEXT_KEYS.map((key) => [key, config.get(key) ?? ''])); } finally { config.dispose(); }
}

// 틀의 %1, %2 … 를 값으로 바꾼다.
function fill(template, ...values) { return template.replace(/%([1-9])/gu, (_all, digit) => String(values[digit - 1] ?? '')); }

// 진행 상태를 표시할 두 줄로 만든다: 웨이브 번호, 그리고 카운트다운 또는 남은 적 수이다. 승패가 난 뒤에는 빈 문자열이다.
export function keepIslandStatusText(status, text) {
    if (status.phase !== 'countdown' && status.phase !== 'wave') return '';
    const second = status.phase === 'countdown' ? fill(text('textCountdown'), keepIslandClock(status.countdown)) : fill(text('textEnemies'), status.remaining);
    return `${fill(text('textWave'), Math.min(status.wave, status.waves), status.waves)}\n${second}`;
}

// 유닛 메뉴의 업그레이드 행 { label, target, enabled } 을 만든다. state 는 KeepIslandUpgrades.state 의 결과이다. (2026-12-29 E3066)
export function keepIslandUpgradeItem(sid, state, text) {
    const label = state.reason === 'max' ? fill(text('textUpgradeMax'), state.level) : state.reason === 'busy' ? fill(text('textUpgradeBusy'), state.next) : fill(text('textUpgrade'), state.next, state.cost);
    return { label, target: `${UPGRADE_TARGET}(${sid})`, enabled: state.reason === 'ready' };
}

// Tell 대상에서 업그레이드할 유닛 번호를 읽는다. 다른 대상이면 null 이다. (2026-12-29 E3066)
export function parseKeepIslandUpgradeTarget(name) {
    const match = /^Patch1101\.KeepIslandUpgrade\((\d{1,5})\)$/u.exec(String(name)); return match ? Number(match[1]) : null;
}

// 승리 창 본문의 %KEEP_TIME% 과 %KEEP_KILLS% 를 이번 판의 값으로 바꾼다. waves 가 없으면 본문을 그대로 돌려준다.
export function fillKeepIslandResult(body, waves) {
    if (!waves || typeof body !== 'string') return body;
    return body.replaceAll('%KEEP_TIME%', keepIslandClock(waves.elapsed)).replaceAll('%KEEP_KILLS%', String(waves.kills));
}
