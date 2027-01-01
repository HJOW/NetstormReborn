// 한 앱의 편집 맵 저장소와 그 안내 창이다. 편집 화면, 이름 창, 사용자 제작 캠페인이 같은 저장소를 쓴다.
// 사용: const maps = new NetstormEditorMaps(app, createEditorFiles(host)); maps.files를 편집 코드에 넘기고, 미션을 시작할 때 maps.missionSource를 쓴다. 생성만으로 파일을 읽지 않는다. (2026-12-31 EL-NSMAP-2)
import { ClientPhase } from '../core/client-state.js';
import { EditorMapStore } from './editor-map-store.js';
import { scenarioLanguageName, scenarioPhrase } from './editor-scenario-text.js';
import { asciiLower, NSMAP_LANGUAGES, NsmapError } from './nsmap-document.js';
import { makeNetstormStartupUi } from './netstorm-startup-ui.js';

const DAMAGED = new Set(['tooLarge', 'badJson', 'badFormat', 'badField', 'badMap', 'badId', 'badScript']); // 파일이 손상되었다고 알릴 오류 코드다.
// 맵 이름처럼 밖에서 온 글자를 창의 태그·색 표시·치환식으로 읽지 않게 바꾼다.
function noticeHtml(text) { return text.replace(/[~$`{}]/gu, '').replace(/[&<>]/gu, (letter) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;' })[letter]); }

// 이름의 `.fort` 설정 경로다. 게임 자료의 경로 조회는 소문자로 바꾸므로 새 파일 이름에 사용자가 쓴 대소문자가 남게 되돌린다. cpppj가 만드는 파일 이름과 같다.
function fortPath(app, name) { const found = app._gameData.pathSpec('fortSpec', name), at = asciiLower(found).lastIndexOf(asciiLower(name) + '.'); return at < 0 ? found : found.slice(0, at) + name + found.slice(at + name.length); }

// 저장소와 미뤄 둔 알림을 한 앱의 수명 동안 소유한다.
export class NetstormEditorMaps {
    // 현재 앱, 안내 창 함수(본문을 받는다), 다음 화면에서 보일 알림이다.
    #app; #tell; #notice = '';
    // tell을 주지 않으면 시작 안내와 같은 창을 쓴다.
    constructor(app, files, { tell = null } = {}) {
        this.#app = app; this.#tell = tell ?? ((body) => makeNetstormStartupUi(app).tell(body, 440, 0));
        this.store = new EditorMapStore(files, { fortPath: (name) => fortPath(app, name), editing: () => Boolean(app._clientGameplay?.world.editor), language: () => this.language(), log: (text) => console.warn('nsmap: ' + text),
            merged: (issues) => { // 옮기지 못한 언어를 한 번 알리고 구역은 진단 기록에 남긴다.
                for (const issue of issues) console.warn('nsmap merge: ' + issue.language + ' ' + issue.section + ' #' + issue.occurrence + ' ' + issue.reason); // 제작자가 어느 구역인지 찾을 수 있게 모두 적는다.
                this.#notice = scenarioPhrase('Merged', this.language(), [...new Set(issues.map((issue) => scenarioLanguageName(issue.language)))].join(', '));
            } });
    }
    // 편집 코드에 넘길 파일 장치다. 열어 둔 맵의 지도만 nsmap에서 읽고 쓴다.
    get files() { return this.store.files; }
    // 시나리오 경로 설정에서 읽은 지금 게임 언어의 확장자다. 여섯 언어가 아니면 english다.
    language() { const name = asciiLower(/\.([^.\\/]*)$/u.exec(this.#app._gameData.pathSpec('missionSpec', 'x'))?.[1] ?? ''); return NSMAP_LANGUAGES.includes(name) ? name : 'english'; }
    // 저장·열기 실패를 사용자가 할 일을 알 수 있는 화면 언어의 문장으로 바꾼다.
    errorText(name, error) {
        const language = this.language(), code = error instanceof NsmapError ? error.code : '', file = name + '.nsmap'; if (code === 'newerVersion') return scenarioPhrase('Newer', language, file);
        if (code === 'changedOutside') return scenarioPhrase('Changed', language); if (code === 'nameTaken') return scenarioPhrase('NameTaken', language);
        return DAMAGED.has(code) ? scenarioPhrase('Damaged', language, file) + ' (' + code + ')' : scenarioPhrase('SaveFailed', language, error.message); // 제작자가 원인을 찾을 수 있게 코드를 함께 보인다.
    }
    // 맵 파일에 대한 설명을 확인 버튼이 있는 창의 본문으로 만든다. 맵 목록처럼 자기 창 위에 보일 때 쓴다. (2027-01-01 EL-MAPLIST-1)
    // command는 확인 버튼의 명령이다. 웹 판은 확인 뒤 자기 선택 창으로 돌아간다. (2027-01-01 WB04-E3090)
    noticeBody(text, command = 'Tell,Blank') { console.info('nsmap notice: ' + text); return '<p>' + noticeHtml(text) + '\n$Button=' + this.#app._resources.translate('OK') + ',' + command + '\n'; }
    // 맵 파일에 대한 설명을 확인 버튼이 있는 창으로 보인다. 메인 메뉴와 편집 화면에서 같은 창을 쓴다.
    show(text) {
        const app = this.#app; this.#tell(this.noticeBody(text)); if (!app._campaignWorld && app._clientGuide) app._clientGuide.pending().phase = ClientPhase.Dialog; app._displayDirty = true;
    }
    // 저장하면서 미뤄 둔 알림이 있으면 창으로 보인다. 화면을 바꾸는 저장에서는 바뀐 화면에서 부른다.
    flush() { const text = this.#notice; this.#notice = ''; if (text) this.show(text); }
    // 이름의 nsmap을 열 수 있는지 본다. 열 수 없으면 이유를 창으로 알리고 거짓을 준다. nsmap이 없는 이름은 참이다.
    check(name) { try { this.store.check(name); return true; } catch (error) { this.show(this.errorText(name, error)); return false; } }
    // 사용자 제작 미션의 읽기 함수를 build(지도와 대본을 nsmap에서 먼저 찾는 함수)로 만든다. 손상된 파일이면 이유를 알리고 null을 주어 지금 화면을 그대로 둔다.
    missionSource(name, fallback, build) { if (!this.check(name)) return null; try { return build(this.store.missionReader(fallback)); } catch (error) { if (!(error instanceof NsmapError)) throw error; this.show(this.errorText(name, error)); return null; } }
}
