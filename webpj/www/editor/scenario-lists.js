// 시나리오의 `;` 목록(가진 지식, 허용·금지 유닛, 동맹, 행동 방식)을 그림판과 표에서 누른 대로 고치는 규칙이다. 화면과 문서를 다루지 않는다.
// 사용: toggleTechnology('all', '', units, 'bulf') → 벌프만 뺀 목록. setAllowed('deny;bulf', 'bulf', true) → ''. 모르는 항목은 지우지 않는다.
// (2027-01-01 WB04-E3095, WB-PANEL-3)

// 글자를 비교할 때 쓰는 이름이다. 원본처럼 ASCII 대소문자를 구분하지 않는다.
const fold = (text) => text.toLowerCase();
// 목록을 항목으로 나눈다. 원본 해석기는 첫 빈 항목에서 멈춘다.
export function splitList(text) { const items = text.split(';'), end = items.indexOf(''); return end < 0 ? items : items.slice(0, end); }

// 가진 지식 목록에 이 유닛이 드는지다. all은 묶음이 있는 유닛(unit.common)을 모두 뜻한다.
export function hasTechnology(text, unit) { const items = splitList(text).map(fold); return items.includes(fold(unit.name)) || Boolean(unit.common) && items.includes('all'); }
// 유닛 하나를 켜거나 끈다. all에서 하나를 끄면 나머지를 이름으로 풀어 쓴다. units는 화면에 나온 모든 유닛이다.
export function toggleTechnology(text, units, unit, on) {
    let items = splitList(text); if (on === hasTechnology(text, unit)) return text;
    if (on) return [...items, unit.name].join(';');
    if (items.some((item) => fold(item) === 'all')) { const named = new Set(items.map(fold)); items = items.flatMap((item) => fold(item) === 'all' ? units.filter((entry) => entry.common && !named.has(fold(entry.name))).map((entry) => entry.name) : [item]); } // 이미 이름으로 적힌 것은 두 번 쓰지 않는다.
    return items.filter((item) => fold(item) !== fold(unit.name)).join(';');
}

// 허용·금지 목록을 앞에서부터 적용해 이 유닛을 지을 수 있는지 본다. 원본과 같이 allow로 시작하고 뒤의 항목이 이긴다.
export function isAllowed(text, name) {
    let allow = true, result = true;
    for (const item of splitList(text).map(fold)) { if (item === 'allow') allow = true; else if (item === 'deny') allow = false; else if (item === 'all' || item === fold(name)) result = allow; } // all은 모든 유닛이다.
    return result;
}
// 유닛 하나의 허용을 바꾼다. 다른 항목과 순서는 그대로 두고, 뜻이 없어진 allow·deny만 정리한다.
export function setAllowed(text, name, allowed) {
    if (isAllowed(text, name) === allowed) return text; const word = allowed ? 'allow' : 'deny'; let items = splitList(text).filter((item) => fold(item) !== fold(name));
    if (isAllowed(items.join(';'), name) !== allowed) { const mode = items.map(fold).filter((item) => item === 'allow' || item === 'deny').at(-1) ?? 'allow'; if (mode !== word) items.push(word); items.push(name); } // 지우는 것만으로 부족할 때만 끝에 더한다.
    items = items.filter((item, index) => !['allow', 'deny'].includes(fold(item)) || index + 1 < items.length && !['allow', 'deny'].includes(fold(items[index + 1]))); // 바로 뒤에 항목이 없는 것은 뜻이 없다.
    return items.join(';');
}

// 동맹 번호 목록에서 번호 하나를 켜거나 끈다. 같은 번호가 여럿이면 모두 지운다.
export function setAlly(text, owner, on) { const items = splitList(text).filter((item) => Number.parseInt(item, 10) !== owner); return (on ? [...items, String(owner)] : items).join(';'); }

// 행동 방식 목록에서 능력 하나를 정한다. shared는 공통값까지 적용한 상태이며, 그것과 같으면 항목을 지워 공통값을 따르게 한다. `!이름`은 끄기다.
export function setAbility(text, name, on, shared) { const items = splitList(text).filter((item) => fold(item.replace(/^!/u, '')) !== fold(name)); return (on === shared ? items : [...items, (on ? '' : '!') + name]).join(';'); }
// 목록을 순서대로 적용한 뒤의 켜짐이다. initial은 적용하기 전의 상태다.
export function abilityOn(text, name, initial) { let on = initial; for (const item of splitList(text)) if (fold(item.replace(/^!/u, '')) === fold(name)) on = item[0] !== '!'; return on; }
