// 웹 판의 커스텀 맵 편집 연결이다. 메인 메뉴의 Edit에서 맵 생성·맵 불러오기·취소를 고르고, 편집 화면은 공유 모듈(www/editor)을 그대로 쓴다.
// 사용: new Netstorm({ platform: createWebEditorPlatform() }). 처음 Edit를 누르기 전에는 편집 상태를 만들지 않고, 다른 화면의 동작도 바꾸지 않는다.
// 맵은 메모리에만 있다. 불러오기는 브라우저의 파일 선택 창으로 nsmap 하나를 읽고, 저장은 nsmap 파일을 내려받는다. 맵 목록과 기존 .fort는 다루지 않는다.
// (2027-01-01 WB04-E3090, WB-CMAP-4: AGENTS.md 23차)
import { ScriptStringRing } from '../ui/script-command.js';
import { NetstormEditorMaps } from '../editor/netstorm-editor-maps.js';
import { NetstormEditorNameUi } from '../editor/netstorm-editor-name-ui.js';
import { makeNetstormStartupUi } from '../editor/netstorm-startup-ui.js';
import { NSMAP_MAXIMUM_BYTES, NsmapError } from '../editor/nsmap-document.js';
import { createSoloEditorRuntime } from '../editor/solo-editor-runtime.js';
import { SoloEditorState } from '../editor/solo-editor-state.js';
import { AppState } from '../netstorm.js';
import { reportGameError } from './error-reporting.js';
import { downloadBytes } from './external-opener.js';
import { ABSENT_SAVED_STATE, MemoryMapFiles } from './memory-map-files.js';

const NAME_LENGTH = 39; // 이름 창이 받는 글자 수다. 불러온 파일의 이름도 같은 길이로 자른다.
const FALLBACK_NAME = 'MyMap'; // 파일 이름에 맵 이름으로 쓸 글자가 하나도 없을 때의 이름이다.
// 세 선택지 창과 안내의 여섯 언어 문구다.
const TEXTS = Object.freeze({
    english: { title: 'Map Editor', text: 'Create a new map, or load an nsmap file from your device. Saving downloads the map as a file.', create: 'Create New Map', load: 'Load Map', cancel: 'Cancel', wrong: '{0} is not an nsmap map file.', unsaved: 'The map {0} has not been saved yet. Saving downloads the map as a file.', save: 'Save', resume: 'Keep Editing', discard: 'Discard' },
    korean: { title: '맵 편집', text: '새 맵을 만들거나 기기에 있는 nsmap 파일을 불러옵니다. 저장하면 맵 파일을 내려받습니다.', create: '맵 생성', load: '맵 불러오기', cancel: '취소', wrong: '{0} 파일은 nsmap 맵 파일이 아닙니다.', unsaved: '{0} 맵을 아직 저장하지 않았습니다. 저장하면 맵 파일을 내려받습니다.', save: '저장', resume: '계속 편집', discard: '저장 안 함' },
    japanese: { title: 'マップ編集', text: '新しいマップを作るか、端末にあるnsmapファイルを読み込みます。保存するとマップファイルをダウンロードします。', create: 'マップを作成', load: 'マップを読み込む', cancel: 'キャンセル', wrong: '{0} はnsmapマップファイルではありません。', unsaved: 'マップ{0}はまだ保存されていません。保存するとマップファイルをダウンロードします。', save: '保存', resume: '編集を続ける', discard: '保存しない' },
    german: { title: 'Karteneditor', text: 'Erstelle eine neue Karte oder lade eine nsmap-Datei von deinem Gerät. Beim Speichern wird die Karte als Datei heruntergeladen.', create: 'Neue Karte erstellen', load: 'Karte laden', cancel: 'Abbrechen', wrong: '{0} ist keine nsmap-Kartendatei.', unsaved: 'Die Karte {0} wurde noch nicht gespeichert. Beim Speichern wird die Karte als Datei heruntergeladen.', save: 'Speichern', resume: 'Weiter bearbeiten', discard: 'Nicht speichern' },
    french: { title: 'Éditeur de cartes', text: 'Créez une carte ou chargez un fichier nsmap depuis votre appareil. Enregistrer télécharge la carte dans un fichier.', create: 'Créer une carte', load: 'Charger une carte', cancel: 'Annuler', wrong: '{0} n\'est pas un fichier de carte nsmap.', unsaved: "La carte {0} n'est pas encore enregistrée. Enregistrer télécharge la carte dans un fichier.", save: 'Enregistrer', resume: 'Continuer', discard: 'Ne pas enregistrer' },
    spanish: { title: 'Editor de mapas', text: 'Crea un mapa nuevo o carga un archivo nsmap de tu dispositivo. Al guardar se descarga el mapa como archivo.', create: 'Crear mapa', load: 'Cargar mapa', cancel: 'Cancelar', wrong: '{0} no es un archivo de mapa nsmap.', unsaved: 'El mapa {0} aún no se ha guardado. Al guardar se descarga el mapa como archivo.', save: 'Guardar', resume: 'Seguir editando', discard: 'No guardar' },
});
// 편집 모드에서 나갈 때 저장할지 묻는 창의 한국어 본문이다. 다른 언어는 게임 자료에 있다. 문장은 assets/lang/korean/d/tell.korean과 같다.
const LEAVE_EDITOR_KOREAN = '<h2>{H2}편집 모드 나가기</h2>\n<p>{Text}\n지금 이 맵을 저장하시겠습니까?\n\n$Button=예,SaveGoMain,1\n$Button=아니오,SaveGoMain,0\n$Button=취소,DoNothing,0\n';
// 이 창들의 단추가 쓰는 명령 이름이다. 원본에 없는 이름이라 게임의 대본 명령과 겹치지 않는다.
const OPEN_CHOICE = 'OpenMapChoice', LOAD_FILE = 'LoadMapFile', SAVE_LEFT = 'SaveLeftMap', RESUME_LEFT = 'ResumeLeftMap', DISCARD_LEFT = 'DiscardLeftMap';
const OWN_COMMANDS = new Set([OPEN_CHOICE, LOAD_FILE, SAVE_LEFT, RESUME_LEFT, DISCARD_LEFT, 'NewFort'].map((name) => name.toLowerCase())); // 편집 상태가 없어도 받는 명령이다.

// 지금 게임 언어의 문구 하나다. 모르는 언어는 영어다.
function phrase(app, name) { return (TEXTS[String(app._gameData?.language ?? '').toLowerCase()] ?? TEXTS.english)[name]; }

// 파일 이름을 맵 이름으로 바꾼다. 같은 파일을 다시 내려받을 때 브라우저가 붙이는 " (1)"을 떼고, 이름 창이 받지 않는 글자는 빈칸으로 바꾼다.
export function mapNameFromFile(fileName) {
    const stem = String(fileName).replace(/^.*[\\/]/u, '').replace(/\.nsmap$/iu, '').replace(/ ?\(\d+\)$/u, '');
    return stem.replace(/[^A-Za-z0-9_ ]/gu, ' ').replace(/ {2,}/gu, ' ').trim().slice(0, NAME_LENGTH).trim() || FALLBACK_NAME;
}

// 저장을 누른 뒤 메모리에 쓴 nsmap을 내려받는 편집 상태다. Test Battle을 시작하며 하는 저장은 내려받지 않는다.
// 내려받지 않은 변경이 있는지도 안다. 맵이 메모리에만 있으므로 탭을 닫거나 전투에서 바로 메인 메뉴로 나가면 사라지기 때문이다. (2027-01-01 WB04-E3091, WB-CMAP-5)
export class WebEditorState extends SoloEditorState {
    // 저장한 맵의 이름을 받는 내려받기 함수와, 지금 Test Battle을 시작하는 중인지다.
    #download; #testing = false;
    // 편집하는 맵의 이름, 마지막으로 내려받았거나 연 때의 내용 표시, 그 표시와 관계없이 내려받지 않은 변경이 있는지다. 전투를 다녀오면 지도의 객체 순서가 바뀌어 표시만으로는 견줄 수 없다.
    #name = ''; #mark = null; #changed = false;
    // download(이름)은 저장이 끝난 뒤에만 부른다.
    constructor(app, files, controls, download) { super(app, files, ABSENT_SAVED_STATE, controls); this.#download = download; }
    // 지금 내용을 내려받은 것으로 적는다.
    #settle() { const { store } = this._maps; this.#name = store.name; this.#mark = store.mark(); this.#changed = false; }
    // 저장이 끝난 맵을 내려받는다.
    #deliver() { this.#download(this._maps.store.name); this.#settle(); }
    // 편집 화면을 여는 중이면, 전투를 마치고 같은 맵으로 돌아온 것인지 보고 그 전의 변경을 이어 간다.
    _installPreparedFort(prefixHud, battleOver = null) {
        const result = super._installPreparedFort(prefixHud, battleOver), { store } = this._maps;
        if (this._app._clientGameplay.world.editor && store.active) { this.#changed &&= this.#name === store.name; this.#name = store.name; this.#mark = null; }
        return result;
    }
    // 편집 화면이 다 열린 프레임의 지도를 기준으로 삼는다. 파일의 지도는 게임이 저장한 지도와 몇 바이트 다를 수 있어 한 번 저장해 본 것을 쓴다.
    poll() {
        const handled = super.poll(), local = this._app._clientLocal.state();
        if (this.#mark === null && this.#name && this.#live() && local.phase[0] === 4 && local.next[0] === 0) { const changed = this.#changed; this._snapshotCurrentMap(); this.#settle(); this.#changed = changed; }
        return handled;
    }
    // 지금 지도를 받아 볼 수 있는 편집 화면인지다.
    #live() { const active = this._active, app = this._app; return Boolean(app._clientGameplay?.world.editor && active && active.world === app._campaignWorld && active.install.checkpoint.state.ready && active.world.session().loaded && this._maps.store.active); }
    // 편집 화면의 저장이 성공한 뒤다. 실패하면 부모가 예외를 던져 내려받지 않는다.
    _saveMap() { super._saveMap(); if (!this.#testing) this.#deliver(); }
    // 다른 이름으로 저장도 새 파일을 내려받는다.
    saveAs(name) { super.saveAs(name); this.#deliver(); }
    // 전투를 시작하는 저장은 메모리에만 남긴다.
    testBattle(event) { this.#testing = true; try { const handled = super.testBattle(event); if (this.#mark) this.#changed ||= this._maps.store.changedSince(this.#mark); return handled; } finally { this.#testing = false; } }
    // 내려받지 않은 변경이 있는지다. 편집 화면이면 지금 지도를 받아 보고, 저장하지 않은 시나리오와 쓰던 글자 창도 변경으로 본다.
    unsaved() {
        const { store } = this._maps, ui = this._active?.scenarioUi; if (!store.active) return false; if (this.#changed) return true; if (this.#mark === null) return false;
        if (this.#live()) { this._snapshotCurrentMap(); if (ui?.map() === store.name && ui.dirty() || this.scenarioDialog() && !this.scenarioView().length) return true; }
        return store.changedSince(this.#mark);
    }
    // 전투에서 편집 화면을 거치지 않고 메인 메뉴로 나왔을 때 남아 있는 맵의 이름이다. 없으면 빈 문자열이다.
    leftMap() { const app = this._app; return this._maps.store.active && !app._campaignWorld && !app._clientGuide?.current() && !app._clientGameplay.world.editor && app._clientLocal.state().next[0] === 0 ? this._maps.store.name : ''; }
}

// 편집을 쓰는 웹 플랫폼 선언이다. Netstorm의 platform 선택값으로 넘긴다.
export function createWebEditorPlatform() {
    const sessions = new WeakMap(), inputs = new WeakMap(); // 앱마다 하나인 맵 파일·저장소와, 지금 열려 있는 파일 선택 요소다.
    // 앱의 맵 파일과 저장소다. 처음 쓸 때 만든다.
    const session = (app) => { let current = sessions.get(app); if (!current) { const files = new MemoryMapFiles(); current = { files, maps: new NetstormEditorMaps(app, files.files()) }; sessions.set(app, current); } return current; };
    // 맵 파일의 저장 경로다. 게임 자료의 경로 규칙과 같다.
    const mapPath = (name) => 'd/' + name + '.nsmap';
    // 메인 메뉴에서 편집을 고를 수 있는 상태인지다. 기다리는 동안 미션이나 다른 화면으로 갔으면 거짓이다.
    const atMenu = (app) => app._state === AppState.MAIN_MENU && !app._campaignWorld && Boolean(app._mainMenu && app._resources && app._gameData);
    const tell = (app, body, width) => { makeNetstormStartupUi(app).tell(body, width, 0); app._displayDirty = true; }; // 메인 메뉴 위에 안내 창을 띄운다.

    // 저장한 맵을 내려받는다. 브라우저가 거부하면 진단에 남긴다.
    const download = (app, name) => { const bytes = session(app).files.read(mapPath(name)); if (!bytes || !downloadBytes(app._root?.ownerDocument, name + '.nsmap', bytes, 'application/json')) reportGameError('map-download', new Error('맵 파일 내려받기를 시작하지 못했습니다.'), { name }); };
    // 내려받지 않은 맵을 두고 전투에서 바로 나왔으면 어떻게 할지 묻는다. 물을 것이 없으면 거짓이다.
    const askLeft = (app) => {
        const state = solo.current(app)?.state, name = state?.leftMap(); if (!name || !atMenu(app)) return false; if (!state.unsaved()) { session(app).maps.store.close(); return false; }
        tell(app, `<h2>{H2}${phrase(app, 'title')}</h2>\n<p>{Text}\n${phrase(app, 'unsaved').replace('{0}', name)}\n\n$Button=${phrase(app, 'save')},${SAVE_LEFT},0\n$Button=${phrase(app, 'resume')},${RESUME_LEFT},0\n$Button=${phrase(app, 'discard')},${DISCARD_LEFT},0\n`, 440); return true;
    };
    // 위 창의 세 단추다. 저장은 전투를 시작할 때 메모리에 쓴 파일을 내려받고, 계속 편집은 그 파일을 다시 연다.
    const settleLeft = (app, command) => {
        const state = solo.current(app)?.state, name = state?.leftMap(); app._mainMenu?.setDialog(null); app._displayDirty = true; if (!name) return;
        if (command === RESUME_LEFT.toLowerCase()) { state.request(name); return; } if (command === SAVE_LEFT.toLowerCase()) download(app, name); session(app).maps.store.close();
    };
    // 탭을 닫거나 새로 고칠 때 내려받지 않은 변경이 있으면 브라우저의 확인 창을 띄운다. 알아보다 실패하면 잃지 않는 쪽으로 묻는다.
    const guard = (app) => {
        const view = app._root?.ownerDocument?.defaultView; if (typeof view?.addEventListener !== 'function') return () => {};
        const ask = (event) => { let unsaved = true; try { unsaved = solo.current(app)?.state.unsaved() ?? false; } catch (error) { reportGameError('map-unsaved', error); } if (unsaved) { event.preventDefault(); event.returnValue = true; } }; // returnValue는 옛 브라우저를 위한 값이다.
        view.addEventListener('beforeunload', ask); return () => { view.removeEventListener('beforeunload', ask); };
    };
    // 세 선택지를 보인다. 앞서 만들거나 불러온 맵은 이때 잊는다. 내려받지 않은 맵이 남아 있으면 그것부터 묻는다.
    const openChoice = (app) => {
        if (!atMenu(app)) return false; if (askLeft(app)) return true; const { files, maps } = session(app); maps.store.close(); files.clear();
        tell(app, `<h2>{H2}${phrase(app, 'title')}</h2>\n<p>{Text}\n${phrase(app, 'text')}\n\n$Button=${phrase(app, 'create')},NewFort,0\n$Button=${phrase(app, 'load')},${LOAD_FILE},0\n$Button=${phrase(app, 'cancel')},Tell,Blank\n`, 440); return true;
    };
    // 불러오지 못한 이유를 보인다. 확인을 누르면 세 선택지로 돌아간다.
    const refuse = (app, text) => tell(app, session(app).maps.noticeBody(text, OPEN_CHOICE + ',0'), 440);
    // 고른 파일을 읽어 편집 화면을 연다. 읽는 동안 다른 화면으로 갔으면 버린다.
    const load = async (app, file) => {
        if (!/\.nsmap$/iu.test(file.name)) { refuse(app, phrase(app, 'wrong').replace('{0}', file.name)); return; }
        const { files, maps } = session(app), name = mapNameFromFile(file.name);
        try {
            if (file.size > NSMAP_MAXIMUM_BYTES) throw new NsmapError('tooLarge', '파일이 4MB를 넘습니다');
            const bytes = new Uint8Array(await file.arrayBuffer()); if (!atMenu(app)) return;
            files.clear(); files.put(mapPath(name), bytes); maps.store.check(name);
        } catch (error) { if (!atMenu(app)) return; files.clear(); if (!(error instanceof NsmapError)) reportGameError('map-load', error, { name }); refuse(app, maps.errorText(name, error)); return; }
        app._mainMenu.setDialog(null); app._displayDirty = true; solo.state(app).state.request(name); // 편집할 수 없는 종류의 지도면 이유를 공유 모듈이 알린다.
    };
    // 브라우저의 파일 선택 창을 연다. 사용자가 단추를 누른 처리 안에서 불려야 한다. 취소하면 뒤에 남은 세 선택지가 그대로 있다.
    const pick = (app) => {
        const document = app._root?.ownerDocument; if (typeof document?.createElement !== 'function') return; inputs.get(app)?.remove?.();
        const input = document.createElement('input'); inputs.set(app, input); Object.assign(input, { type: 'file', accept: '.nsmap', hidden: true }); input.setAttribute('data-netstorm', 'map-file'); app._root.appendChild(input); // Safari는 문서에 붙은 요소만 사건을 보낸다.
        input.addEventListener('change', () => { const file = input.files?.[0]; input.remove(); if (inputs.get(app) === input) inputs.delete(app); if (file && atMenu(app)) void load(app, file); }); input.addEventListener('cancel', () => { input.remove(); });
        input.click();
    };

    const solo = createSoloEditorRuntime({ createState: (app) => {
        const { maps } = session(app), strings = new ScriptStringRing(), state = new WebEditorState(app, maps.files, { maps }, (name) => download(app, name)); session(app).release = guard(app);
        const closed = () => { if (app._clientGameplay?.world.editor) state.flushMapNotice(); else if (sessions.has(app) && !maps.store.active && app._clientLocal.state().next[0] === 0 && !app._mainMenu?.dialog) openChoice(app); }; // 새 맵 이름을 취소했으면 세 선택지로 돌아간다. 앱을 반납하는 중이면 아무 창도 띄우지 않는다.
        return { state, nameUi: new NetstormEditorNameUi(app, maps.files, (name) => state.request(name), { strings, header: () => state.fortNameHeader(), setName: (name) => state.saveAs(name), taken: (path) => maps.store.takenPath(path), closed }) };
    }, host: {
        command: (app, command, name) => {
            if (name === OPEN_CHOICE.toLowerCase()) { openChoice(app); return true; }
            if ([SAVE_LEFT, RESUME_LEFT, DISCARD_LEFT].some((own) => own.toLowerCase() === name)) { settleLeft(app, name); return true; }
            if (name === LOAD_FILE.toLowerCase()) { if (openChoice(app)) pick(app); return true; } // 창을 다시 띄운 뒤 파일을 고르게 한다.
            return false;
        },
        beforeDispose: (app) => { inputs.get(app)?.remove?.(); inputs.delete(app); sessions.get(app)?.release?.(); sessions.delete(app); },
    } });
    // 편집을 시작하기 전에는 웹의 원래 동작이다. 값은 게임이 확장 없이 쓰는 기본값과 같다.
    const idle = { 'client.dispose': () => null, 'client.prepareQuit': () => undefined, 'title.suspendFrame': () => undefined, 'mainMenu.activityNow': (app) => app._frameSeconds, 'input.dialog': () => 0, 'input.command': () => null, 'gameMenu.parents': () => null };
    const extensions = { 'editor.openList': openChoice, 'presentation.editor': (body, target, language) => target.toLowerCase() === 'leaveeditmode' && language === 'korean' ? LEAVE_EDITOR_KOREAN : body };
    for (const [name, run] of Object.entries(solo.entries)) { // 세 선택지의 단추만 편집 상태가 없어도 받는다. 나머지는 편집을 시작한 뒤에만 공유 모듈에 넘긴다.
        const before = idle[name] ?? (() => false);
        extensions[name] = name === 'editor.command' ? (app, command) => (solo.current(app) || OWN_COMMANDS.has(String(command.name).toLowerCase())) ? run(app, command) : false
            : name === 'client.dispose' || name === 'client.prepareQuit' ? (app) => { run(app); return before(app); }
            : name === 'state.poll' ? (app) => { if (!solo.current(app)) return before(app); const handled = run(app); if (!app._mainMenu?.dialog) askLeft(app); return handled; } // 전투에서 메인 메뉴로 막 나온 프레임에 묻는다.
            : (app, ...args) => solo.current(app) ? run(app, ...args) : before(app, ...args);
    }
    return { capabilities: { hasEditor: true }, extensions };
}
