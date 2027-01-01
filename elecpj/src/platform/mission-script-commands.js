// 사용자 제작 미션(assets/game-data/d/*.english, 사용자 폴더의 대본)의 본문·단추 명령 `<$이름,인자>`를 현재 미션 World에 실행하는 모듈이다.
// 웹 판본의 캠페인 대본에는 없는 명령(AddRandom·DestroyAt·StartSmoke·GetTechnology 등)이라 elecpj에만 둔다. 근거: cpppj client/UberGump.cpp 일반 입력 분배, client/GameMenuActions.cpp.
// 사용: const missionCommands = createMissionScriptCommands(); 'editor.command'에서 missionCommands.queue(app, command)가 true면 끝내고, 'input.frame'에서 매 프레임 missionCommands.run(app)을 부른다.
// 원본은 40칸 입력 큐로 보내지만 한 섹션이 명령을 70개까지 내므로(sw_m25a), 순서를 지키는 별도 목록에 모아 World가 설치된 첫 입력 프레임부터 모두 실행한다.
// (2026-12-25 E3020: 이 명령들이 "아직 구현되지 않았습니다"로 버려져 사용자 제작 미션이 진행되지 않던 결함 수정)
import { NsmapError } from '../../../webpj/www/editor/nsmap-document.js';
import { dispatchAddRandomInput, dispatchDestroyAtInput, ADD_RANDOM_COMMAND, DESTROY_AT_COMMAND } from '../../../webpj/www/core/script-command-inputs.js';
import { dispatchCreateAtInput, CREATE_AT_COMMAND } from '../../../webpj/www/core/create-at-input.js';
import { dispatchScenarioEffectInput, scenarioEffectScriptCode } from '../../../webpj/www/core/scenario-effect-input.js';
import { dispatchScenarioObjectInput, scenarioObjectScriptCode } from '../../../webpj/www/core/scenario-object-input.js';
import { dispatchGetTechnologyInput, GET_TECHNOLOGY_COMMAND } from '../../../webpj/www/core/get-technology-input.js';
import { SEND_1000_COMMAND } from '../../../webpj/www/core/send-money-input.js';
import { parseDestroyAtLocation, destroyObjectsAt } from '../../../webpj/www/core/raw-destroy-at.js';
import { createObjectAt, createAtFrameField } from '../../../webpj/www/core/raw-create-at.js';
import { RawSquidFinder } from '../../../webpj/www/core/raw-squid-finder.js';
import { setRawSquidHitPoints } from '../../../webpj/www/core/raw-squid-word.js';
import { createSmokeRequest } from '../../../webpj/www/core/raw-smoke-effect.js';
import { Config, configParseLong } from '../../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../../webpj/www/assets/text-encoding.js';
import { makeSessionBridgeEditor } from '../../../webpj/www/editor/session-bridge-editor.js';

// 원본 이름표의 나머지 일반 명령 번호이다(소리·돈·회수·파내기·사제 보기·전체 다리 품질).
const PLAY_SOUND = 0x0200009a, CHANGE_MONEY = 0x02000061, SALVAGE = 0x0200005d, DIG_UP = 0x0200002d, VIEW_PRIEST = 0x020000b8, SET_ALL_BRIDGE = 0x020000d6;
// 이름(소문자) → 명령 번호이다. 연기·번개·객체 명령은 각 분배기의 이름표를 먼저 쓴다.
const NAMES = new Map([['addrandom', ADD_RANDOM_COMMAND], ['destroyat', DESTROY_AT_COMMAND], ['createat', CREATE_AT_COMMAND], ['gettechnology', GET_TECHNOLOGY_COMMAND], ['playsound', PLAY_SOUND],
    ['changemoney', CHANGE_MONEY], ['sendbucks', SEND_1000_COMMAND], ['salvage', SALVAGE], ['digup', DIG_UP], ['viewpriest', VIEW_PRIEST], ['setallbridge', SET_ALL_BRIDGE]]);

// 명령 이름의 번호를 구한다. 이 모듈이 맡지 않으면 0이다. 사용: missionScriptCode('AddRandom').
export function missionScriptCode(name) {
    const effect = scenarioEffectScriptCode(name); if (effect !== 0xffffffff) return effect;
    const object = scenarioObjectScriptCode(name); if (object !== 0xffffffff) return object;
    return NAMES.get(String(name).toLowerCase()) ?? 0;
}

// 현재 타입 표에서 이름(대소문자 무시)이 같은 첫 번호를 찾는다. 없으면 -1이다. 빈 이름은 이름 없는 내장 타입 0에 맞으며 DestroyAt에서 "모든 타입"이 된다(cpppj RiftTypeTable::Find).
export function findType(types, name) {
    const key = String(name).toLowerCase();
    // 표 순서대로 비교해 첫 일치를 고른다.
    return types.findIndex((type) => String(type?.name ?? '').split('\0', 1)[0].toLowerCase() === key);
}

// 문자열 위치의 객체를 찾아 지운다(cpppj RawCampaignSession::DestroyAt). owner는 설치된 Session의 실제 owner다.
export function destroyAt(owner, location) {
    const core = owner.core, finder = new RawSquidFinder(core.pool, core.hash, core.types);
    destroyObjectsAt(location, {
        boss: () => owner.gameplayGlobals.authority().boss, assertion: (line) => console.warn(`Netstorm: DestroyAt 권한 진단 ${line}`),
        parse: (text) => parseDestroyAtLocation(text, (name) => findType(core.types, name)),
        begin: (area) => finder.begin(area), next: () => finder.next(), capacity: () => core.pool.capacity, slot: (sid) => core.pool.slot(sid),
        genus: (sid) => core.types[core.pool.slot(sid)[10]].flags2, destroy: (sid, flags) => owner.world.destroy(sid, flags),
    });
}

// 문자열 위치에 객체를 만든다(cpppj RawCampaignSession::CreateAt). 지면이 없으면 소유자 0으로 둔다.
export function createAt(owner, location) {
    const core = owner.core;
    createObjectAt(location, {
        boss: () => owner.gameplayGlobals.authority().boss, assertion: (line) => console.warn(`Netstorm: CreateAt 권한 진단 ${line}`),
        parse: (text) => parseDestroyAtLocation(text, (name) => findType(core.types, name)),
        create: (type, flags) => owner.world.create(type, flags), surface: (x, y) => core.building.surface(x, y), slot: (sid) => core.pool.slot(sid), owner: (sid, value) => owner.ownership.setOwner(sid, value),
        hasHitPoints: (sid) => owner.hp.hasHitPoints(sid), maximumHitPoints: (sid) => owner.hp.maxHitPoints(sid), hitPoints: (sid, value) => setRawSquidHitPoints(core.pool, sid, value),
        directional: (type) => owner.state.constructionState.confirm.patternTypes.slice(4).includes(type), frameField: (sid, offset) => { const frames = core.frames[core.pool.slot(sid)[10]]; return createAtFrameField({ letterKinds: frames.letterKinds(), run: (letter) => frames.run(letter) }, offset); },
        // 원문의 raw+24 직접 쓰기다. 표시 갱신은 이어지는 Pop이 한다.
        frame: (sid, value) => { const raw = core.pool.allocated(sid); new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint32(36, value >>> 0, true); },
        pop: (sid, x, y, flags) => owner.world.pop(sid, x, y, flags),
    });
}

// 명령 사건 하나를 현재 App·Session에 실행한다. event = { code, x, y, text }이며 text는 숫자가 아닌 인자 원문이다.
function execute(app, event) {
    const session = app._campaignWorld.session(), text = () => event.text ?? String(event.y), sid = event.y & 0xffff;
    // 대본이 가리킨 객체가 지금 있는지다. sw_m10·sw_m22·sw_m30 대본의 번호(6005 등)는 옛 배치 번호라 10.78 맵(15000번대)에 없으므로, 그런 객체 명령은 건너뛴다.
    const alive = (target) => (target & 0xffff) < session.core().pool.capacity && !(session.core().pool.slot(target & 0xffff)[11] & 7);
    if (dispatchAddRandomInput(event.text === undefined ? event : { ...event, y: 256 }, 0, 1, () => findType(session.core().types, text()), (type, count) => session.runScriptBody((owner) => owner.installModules.addRandomObjects(type, count)))) return;
    if (dispatchDestroyAtInput(event, 0, 1, () => session.runScriptBody((owner) => destroyAt(owner, text())))) return;
    if (dispatchCreateAtInput(event, 0, 1, () => session.runScriptBody((owner) => createAt(owner, text())))) return;
    if (dispatchScenarioEffectInput(event, {
        smoke: (parent) => { if (!alive(parent)) return; const request = createSmokeRequest(); request.parent = parent & 0xffff; session.particles().addSmoke(request); },
        width: () => app._mainMenu?.width ?? app._canvas.width, technology: () => session.currentTechnologyParent(),
        lightning: (parent, from, to, life) => session.particles().addScreenBolt(parent, from, to, life),
    })) return;
    if (dispatchScenarioObjectInput(event, (target, code) => { if (alive(target)) session.commandObject(target, code); })) return;
    if (dispatchGetTechnologyInput(event, (type) => session.learnNewTechnology(type))) return;
    switch (event.code) {
        case PLAY_SOUND: app._clientSoundPlayer.playByName(text(), 0, 0, 0, 0, 0); break;
        case CHANGE_MONEY: session.moneyInputHooks().addLocal(Math.fround(event.y | 0)); break;
        case SEND_1000_COMMAND: app._dispatchCampaignSendMoney(event); break;
        case SALVAGE: if (alive(sid)) session.requestSalvage(event.y >>> 0); break;
        case DIG_UP: if (alive(sid)) session.runScriptBody((owner) => owner.gemReward.reveal(sid)); break;
        case VIEW_PRIEST: app._campaignWorld.viewYourPriest(event.y >>> 0); break;
        case SET_ALL_BRIDGE: session.runScriptBody((owner) => makeSessionBridgeEditor(owner).setAll(event.y >>> 0)); break;
        default: break;
    }
}

// 사용자 제작 미션의 파일 읽기 함수를 만든다. 대본이 없으면 null이다. 원본의 "느슨한 파일 → 아카이브" 순서로 설치·사용자 폴더를 먼저 보고 게임 자료를 뒤에 본다.
// 선택한 언어의 대본이 없으면 영어 대본을 쓴다. tryRead(경로)는 바이트 또는 null을 주는 호스트 읽기 장치다. 사용: userMissionSource(app, files.catalogRead, 'sw_m17').
// (2026-12-25 E3020: 사용자 캠페인 목록의 미션 단추가 "아직 연결되지 않았습니다"로 끝나던 결함 수정)
export function userMissionSource(app, tryRead, name) {
    if (!name || typeof tryRead !== 'function') return null;
    const loose = (path) => { try { return tryRead(path) ?? null; } catch (error) { if (error instanceof NsmapError) throw error; // 손상된 nsmap 대신 같은 이름의 기존 맵을 쓰지 않는다. (2026-12-31 EL-NSMAP-2)
        console.warn(`Netstorm: 미션 파일 '${path}'을 읽지 못했습니다: ${error.message}`); return null; } };
    const read = (path) => loose(String(path).replace(/^[\\/]+/u, '')) ?? app._gameData.files.read(path) ?? null;
    const source = (path) => read(path) ?? (/\.fort$/iu.test(path) ? null : read(String(path).replace(/\.[a-z]+$/iu, '.english')));
    const script = source(app._gameData.pathSpec('missionSpec', name)); if (!script) return null;
    // 대본만 있고 섬 파일이 없는 미션(원본 자료의 Temple·Strike·Sun·george1)은 시작하지 않고 안내한다. 진행 중인 미션의 등록 이름을 바꾸지 않게 익명 객체로 읽는다. (dotnetpj 2.451 R7-03과 같은 결정)
    const config = new Config(app._gameData.registry); let fort;
    try { config.loadBytes(script, decodeOriginalText); fort = config.get('loadFort') || name; } finally { config.dispose(); }
    if (source(app._gameData.pathSpec('fortSpec', fort))) return source;
    console.warn(`Netstorm: 맵 파일이 없어 미션을 시작하지 않습니다: ${name} (${fort}.fort)`);
    app._openTell('missingFort', { serverBody: missingFortBody(app._gameData.language, fort) });
    return null;
}

// 맵 파일이 없을 때의 안내 문구다: 언어 → [제목, 파일 이름을 넣는 본문, 단추].
const MISSING_FORT = {
    french: ['Carte introuvable', 'Le fichier de carte %1 est introuvable.<br>Cette mission ne peut pas commencer.', 'OK'],
    german: ['Karte nicht gefunden', 'Die Kartendatei %1 fehlt.<br>Diese Mission kann nicht gestartet werden.', 'OK'],
    spanish: ['Mapa no encontrado', 'Falta el archivo de mapa %1.<br>No se puede iniciar esta misión.', 'OK'],
    japanese: ['マップがありません', 'マップファイル %1 がありません。<br>このミッションは開始できません。', 'OK'],
    korean: ['맵 파일 없음', '맵 파일 %1이 없습니다.<br>이 미션은 시작할 수 없습니다.', '확인'],
    english: ['Map not found', 'The map file %1 is missing.<br>This mission cannot be started.', 'OK'],
};

// 현재 언어의 안내 창 본문을 만든다. 모르는 언어는 영어다. 사용: missingFortBody('korean', 'Temple').
export function missingFortBody(language, fort) {
    const [title, message, ok] = MISSING_FORT[language] ?? MISSING_FORT.english;
    const file = `${String(fort).replace(/&/gu, '&amp;').replace(/</gu, '&lt;').replace(/>/gu, '&gt;')}.fort`;
    return `<h2>${title}</h2>\n<p>${message.replace('%1', () => file)}\n$Button=${ok},Tell,Blank\n`;
}

// 앱별 예약 목록을 가진 처리기를 만든다. 다른 미션으로 바뀐 뒤의 옛 예약은 버린다.
export function createMissionScriptCommands(run = execute) {
    // app → [{ guide, event }] 예약 목록이다. guide는 그 미션의 Runtime이다(Guide.current()는 부를 때마다 새 객체라 비교에 쓸 수 없다).
    const pending = new WeakMap();
    // 단독 미션(시험 전투 포함)의 현재 대본이다. 메타와, 실행 중인 비미션 월드(LAN 전투)는 null이다. 멀티플레이 서버 본문이 이 명령을 쓰지 못하게 하는 관문이기도 하다.
    // Init 섹션은 World보다 먼저 열리므로 그때는 missionPost를 보지 않고 실행할 때 다시 본다. 미션의 소유 모드는 battle이 참이라 그 값으로 나누지 않는다.
    const mission = (app) => { const guide = app._clientGuide?.current()?.runtime, world = app._clientGameplay?.world; return guide && !app._surfaceStorage?.ownerMode.challenge && (!app._campaignWorld || world?.missionPost || world?.editor) ? guide : null; };
    return {
        // 대본 명령을 예약한다. 맡으면 true, 아니면 false이다. command = { name, argument }이다.
        queue(app, command) {
            // 본문의 `<$MissionBegin,이름>`은 단추와 같은 시작 경로로 보낸다. 대본이 없으면 안내만 남는다.
            if (String(command.name).toLowerCase() === 'missionbegin') { app._queueMissionStart(() => app._beginCampaignFromDialog(command.argument)); return true; }
            const code = missionScriptCode(command.name), guide = code ? mission(app) : null; if (!guide) return false;
            const argument = String(command.argument ?? '').trim(), numeric = /^[0-9]/.test(argument), y = numeric ? configParseLong(argument) : 0;
            const list = pending.get(app) ?? []; list.push({ guide, event: numeric || !argument ? { code, x: y, y } : { code, x: 0, y: 0, text: argument } }); pending.set(app, list);
            return true;
        },
        // 미션 World가 설치되고 시작(Start)한 뒤 예약한 순서대로 모두 실행한다. 한 명령의 실패는 기록만 하고 다음으로 넘어간다.
        run(app) {
            const list = pending.get(app); if (!list?.length) return;
            const guide = app._clientGuide?.current()?.runtime ?? null, session = app._campaignWorld && !app._campaignWorld.connecting ? app._campaignWorld.session() : null;
            if (guide === list[0].guide && (!session?.loaded || !app._campaignDisplayActive?.())) return;
            pending.delete(app);
            for (const { guide: source, event } of list) {
                if (source !== guide || !mission(app)) continue; // 이미 끝난 미션의 예약이다.
                try { run(app, event); } catch (error) { console.warn(`Netstorm: 대본 명령 0x${event.code.toString(16)}(${event.text ?? event.y})을 실행하지 못했습니다: ${error.message}`); }
            }
            app._clientRenderer?.invalidateAll?.(); app._displayDirty = true;
        },
    };
}
