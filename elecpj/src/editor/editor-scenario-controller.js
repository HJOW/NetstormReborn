// cpppj EditorScenarioController의 페이지·입력·상속·저장 정책을 같은 실제 파일/모델에 연결한다.
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { EditorScenarioFiles } from './editor-scenario-files.js';
import { EditorScenarioModel, SCENARIO_ORDINARY_KEYS } from './editor-scenario-model.js';

// 원문 일반 명령과 겹치지 않는 명시 Scenario 확장 여섯 명령이다.
export const EditorScenarioCommand = Object.freeze({ Open: 0x0300e100, Page: 0x0300e101, Edit: 0x0300e102, Save: 0x0300e103, Discard: 0x0300e104, Inherit: 0x0300e105 });
// 메뉴 관문은 확장 명령 범위만 허용하고 인접 원문 명령을 통과시키지 않는다.
export function isEditorScenarioCommand(code) { return Number.isInteger(code) && code >= EditorScenarioCommand.Open && code <= EditorScenarioCommand.Inherit; }
// 고정 AI 필드 ID의 순서다. 모델의 순회 순서와 별개이며 owner*32+index를 바꾸지 않는다.
const AI_FIELDS = Object.freeze(['Name', 'StartMoney', 'Tech', 'Off', 'Color', 'AllyList', 'Enemy', 'NoTemple', 'Ability', 'BridgeDrawRate', 'StuffRefreshRate', 'TimeBetweenMoves', 'GeyserAttachments', 'MaxInHand', 'Collectors']);
const BRIEFING = 0x1000; // 첫 A. 본문 편집의 고정 필드 ID다.

// 페이지가 바뀌어도 같은 필드 ID가 같은 원문 키를 가리키게 한다.
function key(field) {
    if (!Number.isInteger(field) || field < 0 || field > 0xffffffff) throw new RangeError('시나리오 UI 필드 ID 범위');
    if (field < SCENARIO_ORDINARY_KEYS.length) return SCENARIO_ORDINARY_KEYS[field];
    if (field >= 0x200 && field < 0x200 + AI_FIELDS.length) return 'ai' + AI_FIELDS[field - 0x200];
    const owner = Math.floor(field / 32), index = field % 32;
    if (owner >= 1 && owner <= 8 && index < AI_FIELDS.length) return 'ai' + owner + AI_FIELDS[index];
    if (field === BRIEFING) return '[A.]';
    throw new RangeError('시나리오 UI 필드 ID 범위');
}
// 실제 표시 문자24개에서만 자르며 미지원 BMP/보충 문자가 있어도 패널 전체를 잃지 않는다.
function preview(text) {
    try {
        const bytes = displayTextCodec.encode(text); let end = 0, count = 0;
        while (end < bytes.length && count < 24) { // 유효한 원문 확장4BYTE만 한 문자로 소비한다.
            const extended = bytes[end] === 31 && end + 3 < bytes.length && displayTextCodec.decode(bytes.subarray(end, end + 4)).length === 1;
            end += extended ? 4 : 1; count++;
        }
        return displayTextCodec.decode(bytes.subarray(0, end)) + (end < bytes.length ? '...' : '');
    } catch (error) { if (!(error instanceof RangeError)) throw error; return '(표시 미지원 원문 보존)'; }
}
// 사용자 원문의 서식 제어 문자를 메뉴 마크업으로 재해석하지 않는다.
function safe(value) { return value.replace(/[~\r\n]/gu, ' '); }
// 메뉴 행의 기본 매개변수/활성 상태를 C++ 값 초기화와 같은 형태로 만든다.
function row(label, command, parameter = 0, enabled = true) { return { label, command, parameter, enabled }; }

// 현재 맵의 실제 파일 identity와 보류 모델을 소유한다. 생성/페이지 조회는 저장하지 않는다.
export class EditorScenarioController {
    // 같은 보호 파일 정책, 최초 문서/경로, 현재 Config 문맥과 보류 모델이다.
    #files; #opened; #context; #model;
    // 파일/언어 선택 오류를 숨기지 않고 생성 중 그대로 전달한다.
    constructor(files, map, context = {}) {
        if (!(files instanceof EditorScenarioFiles)) throw new TypeError('시나리오 UI 파일 owner 누락');
        this.#files = files; this.#opened = files.open(map); this.#context = { localOwner: 1, startingSp: 2500, stuffRefreshRate: 3, ...context };
        this.#model = new EditorScenarioModel(this.#opened.document, this.#context);
    }
    // 0전체/1로컬/2일반/3브리핑/10공통/11~18AI 페이지를 원문40행 상한 안에서 만든다.
    page(page, hasPriest = null) {
        const rows = [], commands = EditorScenarioCommand;
        if (page === 0) {
            rows.push(row('Player start / 시작 SP·기술', commands.Page, 1), row('General / 제목·규칙', commands.Page, 2), row('Briefing / 브리핑', commands.Page, 3));
            rows.push(row('File / 저장 대상: ' + safe(preview(this.#opened.path)), 0, 0, false), row('AI common / 공통 상속값', commands.Page, 10));
            for (let owner = 1; owner <= 8; owner++) { // 실제 사제 조회 콜백만 읽고 로컬 owner의 AI 행은 비활성화한다.
                const local = owner === this.#context.localOwner;
                rows.push(row(local ? 'Player ' + owner + ' / 로컬 시작값은 Player에서 편집' : 'AI ' + owner + (hasPriest?.(owner) ? ' / 사제 배치 있음' : ' / 사제 배치 필요'), commands.Page, 10 + owner, !local));
            }
            rows.push(row(this.dirty() ? 'Save changes / 변경 저장' : 'Save / 저장', commands.Save), row('Discard / 취소', commands.Discard)); return rows;
        }
        if (page === 3) rows.push(row('Edit first [A.] briefing / 첫 브리핑 편집', commands.Edit, BRIEFING), row('다른 이벤트/승리 대본은 보존합니다', 0, 0, false));
        else if (page === 1 || page === 2) {
            for (let field = 0; field < SCENARIO_ORDINARY_KEYS.length; field++) { // 로컬 SP/기술3개와 일반9개는 같은 고정 ID를 나눠 보여 준다.
                if ((page === 1) !== [4, 5, 6].includes(field)) continue;
                const view = this.#model.field(SCENARIO_ORDINARY_KEYS[field]); rows.push(row(key(field) + ' = ' + safe(preview(view.effective)) + (view.dynamic ? ' [식]' : ''), commands.Edit, field));
            }
        } else if (page === 10) {
            for (let index = 0; index < AI_FIELDS.length; index++) { // 가산 공통 관계는 공통 페이지에서 명시 편집할 수 있다.
                const id = 0x200 + index, field = this.#model.field(key(id)); rows.push(row(key(id) + ' = ' + safe(preview(field.effective)), commands.Edit, id));
            }
            rows.push(row('공통값은 모든 AI에 먼저 적용됩니다', 0, 0, false));
        } else if (Number.isInteger(page) && page >= 11 && page <= 18) {
            const owner = page - 10, view = this.#model.ai(owner);
            for (let index = 0; index < AI_FIELDS.length; index++) { // 표시값과 raw 상속 표시는 구별하며 관계를 자동 대칭화하지 않는다.
                const field = view.fields.get(AI_FIELDS[index]); rows.push(row(AI_FIELDS[index] + ' = ' + safe(preview(field.effective)) + (!field.raw ? ' [상속]' : ''), commands.Edit, owner * 32 + index));
            }
            rows.push(row('AllyList: AI가 볼 동맹 owner; 1은 로컬', 0, 0, false), row('능력/적/테크는 기존 영문 키 목록입니다', 0, 0, false));
        } else throw new RangeError('시나리오 페이지 범위');
        rows.push(row('Back / 이전', commands.Page)); return rows;
    }
    // 실효값 대신 원시 값을 입력 초기값으로 반환하고 기존 긴 값은 자동 절단하지 않는다.
    edit(field) {
        const name = key(field), result = { key: name, title: name + ' / 빈 AI 값은 상속', initial: '', maximum: 512, multiline: false };
        if (field === BRIEFING) { result.initial = this.#model.document().section('A.') ?? ''; result.multiline = true; result.maximum = 1000; result.title = 'Briefing [A.] / HTML·$Button 대본'; }
        else { result.initial = this.#model.document().raw(name) ?? ''; if (name.endsWith('Name')) result.maximum = 30; else if (name === 'title') result.maximum = 240; }
        if (displayTextCodec.encode(result.initial).length >= result.maximum) throw new RangeError('기존 시나리오 값이 이 입력창의 BYTE 상한을 넘습니다. 원문은 보존됩니다');
        return result;
    }
    // 그대로 OK한 식/escape는 원문을 유지하고 변경한 입력만 표시BYTE/모델 검증을 거친다.
    apply(field, value) {
        const request = this.edit(field); if (value === request.initial) return;
        const bytes = displayTextCodec.encode(value); if (bytes.length >= request.maximum) throw new RangeError('시나리오 입력 BYTE 상한 초과');
        let column = 0;
        for (const byte of bytes) { if (byte === 10) column = 0; else if (++column > 1000) throw new RangeError('브리핑 한 줄은1000BYTE 이하여야 합니다'); } // 실제1024BYTE Draw 한 줄 저장소를 넘기지 않는다.
        if (field === BRIEFING) this.#model.setBriefing(value); else this.#model.set(request.key, value);
    }
    // 공통/owner AI 필드만 빈 값으로 바꾸며 공통의 가산 관계는 제거하지 않는다.
    inherit(field) { const name = key(field); if (!name.startsWith('ai')) throw new TypeError('AI override만 상속할 수 있습니다'); this.#model.set(name, ''); }
    // 같은 파일 owner의 atomic 저장이 정상 반환한 뒤에만 dirty 기준을 다시 잡는다.
    save(explicitSave) { this.#files.save(this.#opened, this.#model.document(), explicitSave); this.#model = new EditorScenarioModel(this.#opened.document, this.#context); }
    // 신규/수정 문서는 저장할 변경이며 열기/페이지 조회만으로 원문을 수정하지 않는다.
    dirty() { return this.#opened.baseline === null || this.#model.document().changed; }
    // 맵 전환 뒤 지연 콜백의 identity 검사에 사용하는 현재 Fort 이름이다.
    map() { return this.#opened.map; }
    // 현재 언어 override 또는 English로 결정한 실제 저장 대상이다.
    path() { return this.#opened.path; }
}
