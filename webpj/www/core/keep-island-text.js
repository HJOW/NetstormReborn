// 21차 캠페인 "Twisted Tide" 의 화면 문구를 만드는 모듈이다. 문구 틀은 언어별 목록 대본(KeepIsland.<언어>)에서 읽어 자리표시 %1·%2 를 채운다. DOM 을 쓰지 않는다.
// 사용: keepIslandStatusText(status, (key) => data.get(`KeepIsland.${key}`)) → 위쪽 표시 줄(두 줄), fillKeepIslandResult(본문, waves, 구역, 문구, 최고 기록) → 실적을 채운 승패 창 본문, addKeepIslandEndless(본문, 문구, 상태) → 무한 모드 행을 더한 스테이지 목록.
// (2026-12-29 E3056: AGENTS.md 21차 캠페인 추가)
import { Config } from '../assets/config.js';
import { keepIslandClock } from './keep-island-waves.js';
import { KEEP_ISLAND_LIST } from './keep-island-setup.js';

// Game 메뉴의 "다음 웨이브 바로 시작" 행이 보내는 Tell 대상이다.
export const KEEP_ISLAND_NEXT_WAVE_TARGET = 'Patch1101.KeepIslandNextWave';

// 무한 모드 스테이지의 이름이다. 진행 값 `Done<이름>` 에는 완료 표시 대신 최고 웨이브를 적는다. (2027-01-01 E3093)
export const KEEP_ISLAND_ENDLESS = 'KeepIsland7';

// 유닛 메뉴의 업그레이드 행이 보내는 Tell 대상의 앞부분이다. 뒤에 `(유닛 번호)` 가 붙는다. (2026-12-29 E3066)
const UPGRADE_TARGET = 'Patch1101.KeepIslandUpgrade';

// 목록 대본에서 읽는 문구의 키이다.
const TEXT_KEYS = Object.freeze(['textWave', 'textCountdown', 'textEnemies', 'textNextWave', 'textPlayTime', 'textKills', 'textMoney', 'textReached', 'textBest', 'textWaveEndless', 'textEndless', 'textEndlessBest']);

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
    if (!status.waves) return `${fill(text('textWaveEndless'), status.wave)}\n${second}`; // 무한 모드는 전체 수가 없다.
    return `${fill(text('textWave'), Math.min(status.wave, status.waves), status.waves)}\n${second}`;
}

// 유닛 메뉴의 업그레이드 행 { cost, affordable, target } 을 만든다. state 는 KeepIslandUpgrades.state 의 결과이다. 지금 올릴 수 없으면(최대 레벨·진행 중·대상 아님) null 이라 행이 없다.
// 글은 워크샾의 업그레이드 행과 같은 원본 문구를 메뉴 본체가 만든다. (2026-12-29 E3066, E3067 에서 워크샾과 같은 모양으로 바꿈)
export function keepIslandUpgradeItem(sid, state) {
    return state?.reason === 'ready' || state?.reason === 'money' ? { cost: state.cost, affordable: state.reason === 'ready', target: `${UPGRADE_TARGET}(${sid})` } : null;
}

// Tell 대상에서 업그레이드할 유닛 번호를 읽는다. 다른 대상이면 null 이다. (2026-12-29 E3066)
export function parseKeepIslandUpgradeTarget(name) {
    const match = /^Patch1101\.KeepIslandUpgrade\((\d{1,5})\)$/u.exec(String(name)); return match ? Number(match[1]) : null;
}

// 승패 창 본문에 이번 판의 실적을 넣는다. target 은 대본의 구역 이름, text(키) 는 목록 대본의 문구, best 는 무한 모드의 최고 웨이브(무한 모드가 아니면 0)이다.
// 승리 창은 %KEEP_TIME%(플레이 시간)·%KEEP_KILLS%(파괴한 적 수)를 채우고 그 아래에 스톰파워를 더한다. 패배 창은 대본에 실적 줄이 없으므로 단추 앞에 시간·적·스톰파워·웨이브를 넣는다. 그 밖의 창은 그대로다.
// 여섯 스테이지의 대본을 고치지 않고 문구를 목록 대본의 새 키로 둔 것은, 이 기능을 모르는 판본에 채워지지 않은 표시가 보이지 않게 하려는 것이다. (2027-01-01 E3093)
export function fillKeepIslandResult(body, waves, target, text, best = 0) {
    if (!waves || typeof body !== 'string') return body;
    const name = String(target).toLowerCase(), clock = keepIslandClock(waves.elapsed), money = fill(text('textMoney'), waves.money ?? 0);
    if (name === 'succeeded') return body.replaceAll('%KEEP_TIME%', clock).replaceAll('%KEEP_KILLS%', `${waves.kills}<br>\n${money}`);
    if (name !== 'failed') return body;
    const lines = [fill(text('textPlayTime'), clock), fill(text('textKills'), waves.kills), money, fill(text('textReached'), waves.wave + 1)], button = body.indexOf('$Button=');
    if (best > 0) lines.push(fill(text('textBest'), best));
    return button < 0 ? body : `${body.slice(0, button)}<p>\n${lines.join('<br>\n')}\n${body.slice(button)}`;
}

// 스테이지 목록 본문의 마지막 스테이지 아래에 무한 모드 행을 넣는다. open 은 고를 수 있는지, best 는 지금까지의 최고 웨이브(없으면 0)이다. 승리가 없으므로 완료 표시 대신 최고 웨이브를 이름 옆에 보인다. (2027-01-01 E3093)
export function addKeepIslandEndless(body, text, { open, best }) {
    const last = body.lastIndexOf('$Checked='); if (last < 0 || body.includes(`,MissionBegin,${KEEP_ISLAND_ENDLESS},`)) return body;
    const end = body.indexOf('\n', last), at = end < 0 ? body.length : end + 1, label = best > 0 ? fill(text('textEndlessBest'), best) : text('textEndless');
    return `${body.slice(0, at)}${end < 0 ? '\n' : ''}$Checked=${label},MissionBegin,${KEEP_ISLAND_ENDLESS},0,${open ? 1 : 0}\n${body.slice(at)}`;
}
