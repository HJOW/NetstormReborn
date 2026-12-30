// CPP 컨트롤러와 같은 명시 파일 장치/공개 호출만 실행하는 검사 지원이다. 기대값은 계산하지 않는다.
import { EditorScenarioFiles } from '../src/editor/editor-scenario-files.js';
import { EditorScenarioController } from '../src/editor/editor-scenario-controller.js';

// 문자열은 ASCII TSV의 UTF-8 hex로 기록한다.
const hex = (text) => Buffer.from(text, 'utf8').toString('hex');
// 원본 입력과 사용자 저장/실패/삭제를 구별한다. 실제 파일 정책/컨트롤러는 제품 구현을 사용한다.
export function makeScenarioControllerMemory(sample, bytes) {
    const work = new Map(), archive = new Map(), deleted = new Set(), state = { writes: 0, fail: false, korean: ['korean', 'fallback'].includes(sample.mode) };
    if (bytes !== null) (sample.mode === 'archive' ? archive : work).set(sample.mode === 'korean' ? 'D/MAP.korean' : 'D/MAP.english', Uint8Array.from(bytes));
    if (sample.mode === 'deleted') deleted.add('D/MAP.english');
    const read = (path) => work.get(path) ?? (deleted.has(path) ? null : archive.get(path) ?? null);
    const files = new EditorScenarioFiles({ read, deleted: (path) => deleted.has(path), write: (path, value) => { if (state.fail) throw new Error('명시 atomic 실패'); work.set(path, Uint8Array.from(value)); state.writes++; }, paths: (map) => ({ requested: 'D/' + map + (state.korean ? '.korean' : '.english'), english: 'D/' + map + '.english' }) });
    return { files, work, archive, deleted, state, read };
}
// Native 도구와 동일한 모든 페이지/고정 필드 요청·조작·저장 결과를 기록한다.
export function scenarioControllerRows(sample, bytes) {
    const memory = makeScenarioControllerMemory(sample, bytes), controller = new EditorScenarioController(memory.files, 'MAP', { localOwner: sample.owner ?? 1, knownTechnology: (name) => ['Priest', 'Temple', 'sunWalker', 'windBattery'].includes(name) }), rows = [];
    const state = (phase) => { const current = memory.read(controller.path()); rows.push(['state', phase, Number(controller.dirty()), hex(controller.map()), hex(controller.path()), memory.state.writes, current === null ? '-' : Buffer.from(current).toString('hex')].join('\t')); };
    // 지정 시점의 13개 페이지 항목을 순서대로 읽어 관측 행에 남기고, 실패하면 거부로 적는다.
    const views = (phase) => {
        for (const page of [0, 1, 2, 3, 10, 11, 12, 13, 14, 15, 16, 17, 18]) { // 같은13페이지의 실제 순서를 관측한다.
            try { const items = controller.page(page, (owner) => [2, 7].includes(owner)); for (const [at, item] of items.entries()) rows.push(['page', phase, page, at, hex(item.label), item.command, item.parameter, Number(item.enabled)].join('\t')); } // 메뉴 행을 임의 정렬하지 않는다.
            catch { rows.push(['pageerror', phase, page, 'rejected'].join('\t')); }
        }
        const fields = Array.from({ length: 12 }, (_, field) => field);
        for (let owner = 1; owner <= 8; owner++) for (let index = 0; index < 15; index++) fields.push(owner * 32 + index); // 실제 owner별 고정15필드다.
        for (let index = 0; index < 15; index++) fields.push(0x200 + index); // 공통 필드의 독립 ID다.
        fields.push(0x1000, 12, 31, 47, 0x20f, 0xffffffff);
        for (const field of fields) { // 기존 긴/지원 불가 초기값의 거부도 기록한다.
            try { const request = controller.edit(field); rows.push(['edit', phase, field, hex(request.key), hex(request.title), hex(request.initial), request.maximum, Number(request.multiline)].join('\t')); }
            catch { rows.push(['editerror', phase, field, 'rejected'].join('\t')); }
        }
    };
    state('initial'); views('initial');
    for (const [index, [command, field = 0, value = '']] of (sample.actions ?? []).entries()) { // 같은 순서/실패 경계를 실제 제품 공개 API에 전달한다.
        try {
            if (command === 'apply') controller.apply(field, value); else if (command === 'inherit') controller.inherit(field); else if (command === 'save') controller.save(field !== 0);
            else if (command === 'fail') memory.state.fail = field !== 0; else if (command === 'external') memory.work.set(controller.path(), new Uint8Array(Buffer.from(value)));
            else if (command === 'erase') { memory.work.delete(controller.path()); memory.deleted.add(controller.path()); } else if (command === 'page') controller.page(field); else throw new Error('검사 동작 부재');
            rows.push(['operation', index, '-'].join('\t'));
        } catch { rows.push(['operation', index, 'rejected'].join('\t')); }
        state(index);
    }
    views('final'); return rows.join('\n') + '\n';
}
// 예외 메시지만 언어별 거부로 정규화한다. 값/메뉴/저장 바이트는 그대로 비교한다.
export function normalizeScenarioControllerRows(text) {
    return text.replace(/\r\n/gu, '\n').trimEnd().split('\n').map((line) => { const row = line.split('\t'); if (['pageerror', 'editerror'].includes(row[0]) || (row[0] === 'operation' && row.at(-1) !== '-')) row[row.length - 1] = 'rejected'; return row.join('\t'); }).join('\n') + '\n';
}
