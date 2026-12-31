import { readClientCrtClock } from '../../../webpj/www/core/client-crt-clock.js'; // Subscriber도 게임 밀리초와 독립된 실제 CRT 장치를 사용한다.
// 실제 앱 Client·보호 파일 namespace와 기존 편집 checkpoint를 연결한다. World/State 완료는 기존 부모에 맡긴다.
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { currentAllocationBytes } from '../../../webpj/www/core/current-allocation-bytes.js';
import { FortTypeConversionStorage } from '../../../webpj/www/core/fort-type-conversion-storage.js';
import { RawFileName } from '../../../webpj/www/core/raw-file-name.js';
import { refreshClientChatRankPrefix } from '../../../webpj/www/core/client-chat-runtime.js';
import { makePreparedEditorClientServices } from './prepared-editor-client-services.js';
import { makeSubscriberClientServices } from './fort-subscriber-client.js';
import { makeSessionEditorCheckpoint } from './session-editor-checkpoint.js';
import { SessionEditorFortNames } from './session-editor-fort-names.js';
import { EditorFortFileDevices } from './editor-fort-file-devices.js';
import { SoloMapCatalog, SoloMapFileSpec } from './solo-map-catalog.js';
import { makeClientSavedStateReader } from './client-saved-state-reader.js';
import { makeRecoveryReadSavedState } from './startup-recovery-read.js'; // 시작 질문의 단독 읽기를 복구 reader로 잇는다. (2026-12-09 WB04-E1872)
import { decodeEditorManagerName } from './new-fort-manager-devices.js';
import { prepareSessionFortGameplayPlacement } from './session-fort-gameplay-placement.js'; // 일반 Fort의 초기 MayPlace와 UI가 같은 실제 파이프라인을 사용한다.

const PLAYER_NAME_BYTES = 0x20; // Player 기록의 이름 칸(0x0c~0x2b)이 담는 바이트 수다. NUL까지 센다.
// Native 표시 문자열을 같은 codec/NUL로 작성한다. 파일 경로의 UTF-8과 혼용하지 않는다.
function textBytes(value) { const bytes = displayTextCodec.encode(String(value)), output = new Uint8Array(bytes.length + 1); output.set(bytes); return output; }
// 원문 명시 좁은 문자열의 첫 NUL까지만 표시 부호화로 푼다.
function textValue(bytes) { const end = bytes.indexOf(0); return displayTextCodec.decode(end < 0 ? bytes : bytes.subarray(0, end)); }
// 제품의 기존 진단 출력 경로를 사용한다. 진단 뒤 복귀하는 원문 분기를 임의 예외로 바꾸지 않는다.
function diagnostic(kind, value) { console.info('Netstorm Editor:', kind, value); }

// Native 준비 뒤 실제 앱의 계산/설정/표시 장치를 선택한다. 세 번째 인수가 참이면 State3/일반 복귀가 준비한 비편집 Fort를 빌린다.
export function makeNetstormEditorServices(app, context, adoptMainMenuFort = false) {
    const editor = context.editor;
    editor.fortTypeConversion ??= new FortTypeConversionStorage(); // 같은 앱의 다음 편집 Session도 같은 실제 변환표를 빌린다.
    const subscriber = makeSubscriberClientServices({ configuration: app._gameData, random: app._clientRandom, surface: app._surfaceStorage,
        unixSeconds: () => app._gameClock.unixSeconds(), clock: () => readClientCrtClock(app, () => app._gameClock.milliseconds()), diagnosticLog: (channel, value) => diagnostic(channel, value) });
    return makePreparedEditorClientServices(context, {
        ...app._campaignGameplayServices(), ...app._campaignSharedServices(), install: app._campaignInstallServices(), missionFortRequest: undefined,
        adoptMainMenuFort,
        prepareGameplayPlacement: adoptMainMenuFort ? prepareSessionFortGameplayPlacement : undefined,
        fortTypeConversion: editor.fortTypeConversion, subscriber: { ...subscriber, clock: () => readClientCrtClock(app, () => app._gameClock.milliseconds()) | 0 },
        fortTechnologyUi: () => refreshClientChatRankPrefix(app._campaignChatClient(), app._gameAssets, app._surfaceStorage),
        cameraCommit: (camera) => app._commitCampaignCamera(camera),
        editorIslandGreen: () => app._clientPaletteScreen.colors().basic[2], // 최초 섬 bitmap 분류 때 현재 실제 GREEN 팔레트만 조회한다.
        editorPlayerUi: {
            translate: (value) => textBytes(app._resources.translate(value)),
            format: (reservation, pattern, number) => {
                const output = textBytes(textValue(pattern).replace('%d', String(number | 0)));
                if (output.length > PLAYER_NAME_BYTES) throw new RangeError('편집 Player 이름의 실제 고정 문자열 범위'); // reservation은 임시 버퍼의 예약일 뿐 한도가 아니다. 30으로 막아 일본어에서 맵이 열리지 않던 것을 고쳤다. (2027-01-01 E3086)
                return output;
            },
        },
    });
}

// 현재 Client의 FileSpec·보호 작업본으로 Fort 파일 장치를 만든다. editor가 있으면 같은 FileSpec을 공유하고 editor.paths에 게시한다.
// 사용법: 편집 checkpoint 설치와, checkpoint 없이 시작 복구 질문에서 바로 LAN State7로 가는 냉시작 재접속이 같은 장치를 쓴다.
// 2026-12-23 EL-9-85에서 checkpoint 안의 생성 코드를 분리했다: 재기동한 remote2가 메뉴의 Yes로 State7에 들어가면 장치가 없어 종료했다.
export function makeEditorFortPaths(app, files, editor = null) {
    const data = app._gameData, spec = editor ? (editor.fileSpec ??= new SoloMapFileSpec()) : new SoloMapFileSpec(); // 현재 키는 각 실제 경로 조회 직전에 다시 선택한다.
    const paths = new EditorFortFileDevices(files.work, files.source, data, { currentName: () => app._clientFort.current(), selectFileSpec: () => spec.selectFort(), fileSpecKey: () => spec.current(),
        resolve: (name) => files.resolve(name), prepare: (name) => files.prepare(name), assertion: (line) => diagnostic('file', line) });
    if (editor) editor.paths = paths; // 다음 Test Battle 복귀도 같은 Client FileSpec/보호 작업본 장치를 빌린다.
    return { paths, spec };
}

// 실제 앱에 게시된 같은 World/Client와 보호 workspace만 연결한다. startup 질문/미션 전환 UI는 선택될 때 controls가 제공한다.
export function makeNetstormEditorCheckpoint(app, owner, installState, files, controls = {}) {
    const session = app._campaignWorld?.session();
    if (!session || owner.gameplayGlobals !== app._clientGameplay || owner.templateStorage !== app._clientTemplates || owner.playerRecords !== app._clientPlayers || session.world() !== owner.world) throw new Error('앱 편집 checkpoint의 같은 실제 게시 World/Client 계약');
    const data = app._gameData, checkpoint = makeSessionEditorCheckpoint(owner, installState), editor = controls.editor;
    const { paths, spec } = makeEditorFortPaths(app, files, editor); // 같은 FileSpec/보호 작업본 장치를 만들고 editor에 게시한다.
    const names = new SessionEditorFortNames(owner, app._clientFort, data, checkpoint, files.work, { refreshTitle: () => app._refreshFortWindowTitle(), assertion: (line) => diagnostic('name', line) });
    const catalog = new SoloMapCatalog({ pathSpec: (key, name) => data.pathSpec(key, name), fileSpecKey: () => spec.current(), typeCount: () => owner.core.types.length, allocationBytes: currentAllocationBytes,
        readFile: (name) => { if (files.readMap && app._clientGameplay.world.editor) return files.readMap(name); const bytes = files.work.tryRead(name); return bytes ?? (files.deleted(name) ? null : files.source.tryRead(name)); } });
    const fileNames = editor ? (editor.fileNames ??= new RawFileName()) : new RawFileName(); // 고정 사용자 파일 reader도 같은 Client 고리를 재사용한다.
    const reader = controls.savedState ? makeClientSavedStateReader({ local: app._clientLocal, coreData: app._clientCoreData, players: app._clientPlayers, fort: app._clientFort, gameplay: app._clientGameplay, fileNames, device: controls.savedState }) : null;
    const effects = {
        fort: { ...names.checkpointEffects(catalog, app._clientGuide), requestMission: () => {
            if (typeof controls.requestMission !== 'function') throw new Error('앱 편집 checkpoint의 실제 Guide 미션 요청 미연결');
            controls.requestMission(session);
        }, outside: (branch) => { throw new Error('앱 편집 checkpoint의 파일 외 설치 분기:' + branch); } },
        file: { path: () => { const path = paths.prepareCurrent(); controls.openMap?.(); return path; }, // 실제 파일을 준비한 뒤 편집할 nsmap을 연다. (2026-12-31 EL-NSMAP-2)
             exists: (name) => paths.exists(name), title: () => app._refreshFortWindowTitle(), assertion: (line) => diagnostic('template', line), outside: (branch) => { throw new Error('앱 편집 파일 외 설치 분기:' + branch); } },
        load: paths.bindLoad({ wrongName: () => diagnostic('load', '파일명 불일치'), tooManyTypes: () => diagnostic('load', 'TYPE 개수'), rejectFile: (name) => files.work.remove(decodeEditorManagerName(name)) }),
        invalid: { log: diagnostic, isDefaultName: () => names.isDefaultName(), erase: (name) => files.work.remove(name) },
        startup: { ...controls.startup, configInt: (key) => data.readInt(key, 0).value, wallSeconds: () => app._gameClock.wallSeconds(), readSavedState: makeRecoveryReadSavedState({ app, readLegacy: () => {
            if (!reader) throw new Error('앱 편집 checkpoint의 고정 사용자 저장 reader 미연결');
            return reader.inspect(); // 안내 단계는 현재 Fort/복구 전역을 반영하지 않는다.
        } }) },
    };
    const readOnlyForts = { get value() { return data.readInt('readOnlyForts', 0).value; } }; // 저장 시점의 현재 Config 정책만 빌린다.
    return { checkpoint, effects, names, paths, catalog, reader, readOnlyForts, install: () => checkpoint.install(effects, readOnlyForts, files.work), dispose: () => catalog.dispose() };
}
