// 대전 희생 보상 창(SacrificeMenu)의 기술 목록 행을 현재 전투 Session에서 만든다. 창과 메뉴는 공유 Tell 창이 그린다.
// 사용: editor.tellHooks의 expandSpecialMenu에서 sacrificeMenuItems(app, label, argument)를 돌려준다. 다른 목록이면 null이다. (2026-12-25 E3018)
import { GET_NEW_TECH_COMMAND, UPGRADE_ALTAR_COMMAND } from '../../../webpj/www/core/ritual-choice-input.js';

// 메뉴 행이 보내는 명령 번호의 원문 이름이다. 그 밖(제목 행)은 DoNothing이다.
const COMMAND_NAMES = new Map([[GET_NEW_TECH_COMMAND, 'GetNewTech'], [UPGRADE_ALTAR_COMMAND, 'UpgradeAltar']]);
// 보상 창의 단추·메뉴·제한시간이 보내는 세 명령 이름(소문자)이다.
export const SACRIFICE_CHOICES = new Set(['getnewtech', 'requeststormpower', 'upgradealtar']);

// *TECHLIST*는 전체, *THEMETECHLIST*는 상위 WORD의 원소만 붙인다. argument는 제단 SID(또는 원소<<16|SID)의 십진 글이다.
export function sacrificeMenuItems(app, label, argument) {
    const kind = label.toLowerCase(); if (kind !== '*techlist*' && kind !== '*themetechlist*') return null;
    const session = app._campaignWorld?.session(); if (!session) throw new Error('기술 목록의 현재 Session 없음');
    const value = Number.parseInt(argument, 10) | 0, items = [];
    session.appendSacrificeTechnology(kind === '*techlist*' ? value : value & 0xffff, kind === '*techlist*' ? null : value >> 16, {
        translate: (text) => app._resources.translate(text), separator: () => items.push({ kind: 'separator' }), reference: () => {},
        item: (text, command, parameter, enabled) => items.push({ kind: 'text', label: text, enabled: Boolean(enabled), command: { name: COMMAND_NAMES.get(command) ?? 'DoNothing', argument: String(parameter) } }),
    });
    return items;
}
