// 대전에서 사제를 제단에 바친 뒤 여는 보상 창의 기술 목록과 선택 요청을 현재 Session에 연결한다(cpppj RawCampaignSession::AppendTechnologyMenu·RitualChoiceInputs, DN HostSession.SacrificeMenu.cs와 같은 조회).
// 사용: session.appendSacrificeTechnology(제단SID, 원소|null, { translate, item, separator, reference }) / session.dispatchRitualChoice({ code, x, y }).
// 미션에서는 보상 창이 열리지 않으므로 멀티플레이 전투에서만 쓰인다. (2026-12-25 E3018: 목록과 선택이 연결되지 않아 보상 창이 비어 있었다)
import { TechnologyListMenu } from '../ui/technology-list-menu.js';
import { GET_NEW_TECH_COMMAND, UPGRADE_ALTAR_COMMAND, constructRitualChoicePacket, dispatchRitualChoiceInput } from './ritual-choice-input.js';
import { RawObjectMenuInfo } from './raw-object-menu-info.js';
import { rawPathSurfaceAt } from './raw-path-surface.js';

// 원문 snprintf 버퍼 크기(NUL 포함)다.
const LABEL_BYTES = 256;
// 섬이 아닌 지면에 원문이 돌려주는 번호다.
const NO_ISLAND = 127;

// 서식의 첫 자리만 바꾼다. 번역문이 자리 순서를 바꾸지 않는다는 원문 printf 전제와 같다.
const replaceFirst = (pattern, mark, value) => { const at = pattern.indexOf(mark); return at < 0 ? pattern : pattern.slice(0, at) + String(value) + pattern.slice(at + mark.length); };
// 원문 256바이트 칸을 넘는 행을 거부한다.
const bounded = (text) => { if (text.length >= LABEL_BYTES) throw new RangeError('기술 목록의 원문 256BYTE 서식 범위'); return text; };

// 살아 있는 Session owner와 메뉴 작성 장치로 목록 작성기를 만들어 한 번 채운다. theme가 null이면 네 원소와 업그레이드·스톰 파워 행까지 모두 붙인다.
// ui = { translate(text), item(label, command, parameter, enabled), separator(), reference(target) } 이다.
export function appendSacrificeTechnology(live, target, theme, ui) {
    if (!live().loaded) throw new Error('설치 전 실제 원소 기술 목록 요청');
    const slot = (sid) => { const { pool } = live().core; if (!(sid > 0) || sid > 65535 || sid >= pool.capacity) throw new RangeError('기술 목록의 현재 SID 범위'); return pool.slot(sid); };
    const view = (bytes) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength), aux = () => live().world.storage.gameAux;
    const type = (number) => { const { types } = live().core; if (number >= types.length) throw new RangeError('기술 목록의 현재 TYPE 범위'); return types[number]; };
    // 랭크 아이콘 TYPE의 B·C 프레임 수로 상한을 구한다(advanceLocalRank와 같은 규칙).
    const maximumRank = () => { const { frames } = live().core, icon = live().daisState.noIslandType; return (Math.imul(frames[icon].run('B').count, frames[icon].run('C').count) - 1) | 0; };
    const menu = new TechnologyListMenu({
        typeCount: () => live().core.types.length, type, priestType: () => aux().priestType, templeProduct: () => live().templeProduct,
        nuggetType: () => aux().nuggetType, noIslandType: () => live().daisState.noIslandType, currentTechnology: () => live().player.currentTechnology(),
        level: (sid) => { slot(sid); return live().rewardCount(sid) >>> 0; }, poolCapacity: () => live().core.pool.capacity,
        owns: (parent, kind) => { slot(parent); const found = live().priests.carrier.findContained(parent, 4, kind, 0); return found ? view(slot(found)).getUint16(18, true) : 0; },
        surface: (sid) => { const raw = view(slot(sid)); return rawPathSurfaceAt(live().core.hash, raw.getFloat32(14, true), raw.getFloat32(18, true)); },
        // 플레이어 기록의 주소를 먼저 고르고 본섬 값은 섬을 읽은 뒤에 읽는다.
        homeIsland: () => { const at = live().playerState.battleOwner * 0xb4 + 0x78; return () => view(live().players).getUint32(at, true); },
        island: (sid) => { const raw = slot(sid), flags = type(raw[10]).flags2 >>> 0; return (flags & 0x1000006) === 0 || (flags & 4) !== 0 ? NO_ISLAND : view(raw).getUint16(8, true); },
        assertion: (line) => live().world.storage.assertDisplay('level', '\\Ns\\O\\Ui.cpp', line),
        translate: ui.translate, description: (number) => ui.translate(type(number).description), themeName: (index) => ui.translate(RawObjectMenuInfo.themeName(index)),
        format: (pattern, name, level) => bounded(replaceFirst(replaceFirst(pattern, '%s', name), '%d', level)),
        formatString: (pattern, text) => bounded(replaceFirst(pattern, '%s', text)), formatNumber: (pattern, value) => bounded(replaceFirst(pattern, '%d', value)),
        item: ui.item, separator: ui.separator, reference: ui.reference,
        learnCommand: () => GET_NEW_TECH_COMMAND, upgradeCommand: () => UPGRADE_ALTAR_COMMAND, doNothingCommand: () => 0,
        rank: () => { const o = live(); return o.coreDataGlobals.read(o.playerState, Number(Boolean(o.core.ownerMode.challenge)), { assertion: (line) => o.world.storage.assertDisplay('_myCoreData == &lastKnownCoreData', '\\Ns\\O\\Player.cpp', line) })[4]; }, maximumRank,
    });
    if (theme === null) menu.appendAll(target); else menu.appendTheme(target, theme);
}

// 보상 선택 명령을 방금 바친 제단과 현재 전송으로 서버에 요청한다. 소비하면 true다. dais는 마지막으로 사제를 놓은 제단을 읽는다.
export function dispatchSacrificeChoice(live, event, dais, send) {
    return dispatchRitualChoiceInput(event, {
        dais, nuggetType: () => live().world.storage.gameAux.nuggetType, daisType: () => live().world.storage.gameAux.daisType,
        assertion: (line) => live().world.storage.assertDisplay('dais', '\\Ns\\O\\UserInput.cpp', line), construct: constructRitualChoicePacket, send,
    });
}
