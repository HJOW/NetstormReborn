// 10.78 LAN 희생의 사망 안내 Tell과 noIsland 랭크 상승(원문 0044fa00)을 현재 장치에 연결한다.
// 근거: cpppj o/RawDaisMultiplayer.cpp(CP1564~1565), dotnetpj 같은 경계. 미션·스커미시(missionPost)에서는 Dais가 이 경로를 부르지 않는다.
// 2026-12-24 WB E3010(EL-CP1564-1)에서 추가했다.
import { displayTextCodec } from '../assets/display-text.js';

// 원문 004cef50의 owner0 기본과 1..8 색 코드다.
const COLORS = Object.freeze(['~q', '~l', '~r', '~w', '~u', '~s', '~y', '~d', '~a']);

// 9 Player 표(각 180BYTE)의 +12부터 32BYTE NUL 이름을 표시 문자로 읽는다. NUL이 없으면 원문 범위 오류다.
function playerName(players, owner) {
    if (!(players instanceof Uint8Array) || players.length !== 9 * 180 || owner < 0 || owner > 8) throw new RangeError('희생 안내의 실제 9 Player 범위');
    const bytes = players.subarray(owner * 180 + 12, owner * 180 + 44), end = bytes.indexOf(0);
    if (end < 0) throw new RangeError('희생 안내 Player 이름의 NUL 누락');
    return displayTextCodec.decode(bytes.subarray(0, end));
}

// Dais 알림({kind, originalOwner, currentOwner, status})을 원문 Tell 이름으로 만든다.
// 사용: Stormpower/Upgrade는 고정 섹션, LocalPriestDead는 MultiplayerPriestDead(현재 색, 현재 이름, TeamFinished), OtherPriestDead는 MultiplayerOtherPriestDead(원래 색, 원래 이름, 현재 색, 현재 이름).
export function daisSacrificeTell(notice, players) {
    if (notice?.kind === 'Stormpower') return 'SacrificeForStormpower';
    if (notice?.kind === 'Upgrade') return 'AltarUpgrade';
    const killer = playerName(players, notice.currentOwner);
    let text;
    if (notice.kind === 'LocalPriestDead') text = `MultiplayerPriestDead(${COLORS[notice.currentOwner]},${killer},${notice.status | 0})`;
    else if (notice.kind === 'OtherPriestDead') text = `MultiplayerOtherPriestDead(${COLORS[notice.originalOwner]},${playerName(players, notice.originalOwner)},${COLORS[notice.currentOwner]},${killer})`;
    else throw new Error('희생 안내의 알려지지 않은 요청');
    if (displayTextCodec.encode(text).length >= 256) throw new RangeError('희생 안내 원문 256BYTE 초과');
    return text;
}

// 선택된 효과 위치에서만 장치를 요구한다(미선택 분기의 장치는 먼저 요구하지 않는다).
function need(hook) { if (typeof hook !== 'function') throw new Error('멀티 희생 후반의 선택 장치 미연결'); return hook; }

// 원문 0044fa00. Core+4 rank를 최대값으로 제한해 1 올리고 Chat 랭크 접두를 갱신한다. 인수가 0이 아니면 여기서 끝난다.
// 인수 0이면 기술 부모의 flags 4/10 내용물을 지우고 기본 기술 3개·테마 기술 1개(subscriber%3)를 보장한 뒤 NewRank(rank+1) Tell → snapshot → 복구 저장 순서다.
// hooks: core() → 현재 쓰기 가능한 Core(rank는 +4), maximumRank(), refreshRank(), clearTechnology(), ensureBaseTechnology(index 0..2), subscriber(), ensureThemeTechnology(theme), tell(name), snapshot(), saveReconnect().
export function advanceLocalRank(argument, hooks) {
    const core = () => { const bytes = need(hooks.core)(); if (!(bytes instanceof Uint8Array) || bytes.length < 5) throw new RangeError('랭크 상승의 실제 Core BYTE 부족'); return bytes; };
    const before = core()[4], maximum = need(hooks.maximumRank)() | 0;
    core()[4] = maximum < before + 1 ? (need(hooks.maximumRank)() & 255) : ((core()[4] + 1) & 255);
    need(hooks.refreshRank)();
    if (argument) return;
    need(hooks.clearTechnology)();
    // templeProduct·Archer·기본 TYPE 세 개의 원래 호출 순서다.
    for (let index = 0; index < 3; index += 1) need(hooks.ensureBaseTechnology)(index);
    need(hooks.ensureThemeTechnology)((need(hooks.subscriber)() >>> 0) % 3);
    need(hooks.tell)(`NewRank(${core()[4] + 1})`);
    need(hooks.snapshot)(); need(hooks.saveReconnect)();
}
