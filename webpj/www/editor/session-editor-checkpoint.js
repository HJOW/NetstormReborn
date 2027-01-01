// 기존/신규 편집 checkpoint의 파일·World·Deck·snapshot·State·Player를 같은 실제 Session에 묶는다.
import { installEditorFortFile, installExistingEditorFort } from './existing-editor-install-outer.js';
import { existingEditorTemplateValid } from './editor-fort-file-devices.js';
import { createNewEditorFortManager } from './new-fort-manager-devices.js';
import { bindSessionFortFileSave } from './session-fort-file-save.js';
import { createSessionNewFortData } from './session-new-fort-data.js';
import { loadSessionFortSubscriber } from './session-fort-subscriber.js';
import { makeExistingEditorWorldLoad } from './existing-editor-world-load.js';
import { snapshotSessionInstallingFort } from './session-installation-snapshot.js';
import { installSessionEditorPlayers } from './session-editor-players.js';
import { checkStartupState } from './startup-state-check.js';

// 원문이 선택한 실제 외부 장치만 해당 위치에서 요구한다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('편집 checkpoint 실제 장치 미연결:' + name); return hooks[name](...args); }
// 실제 고정9슬롯의 manager/header만 빌리며 다른 현재 owner로 치환하지 않는다.
function header(owner, slot) { if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('편집 checkpoint의 실제9슬롯 범위'); return owner.templateStorage.headers().subarray(slot * 20, (slot + 1) * 20); }
// UI의 Unicode 경로를 원문 C++ UTF-8 BYTE 문자열로만 바꾼다.
function rawPath(text) { return String.fromCharCode(...new TextEncoder().encode(text)); }

// 외곽 장치는 이름/파일/번역/Config·시작 상태 reader를 제공하며 게임 계산 훅은 이 같은 owner로 고정한다.
export function makeSessionEditorCheckpoint(owner, installState) {
    const state = { started: false, running: false, ready: false, alternate: 0 }; // checkpoint 완료와 전체 Session loaded/UI 완료는 별도다.
    const world = makeExistingEditorWorldLoad(owner, installState, () => state.alternate); // 신규 자료 정상 복귀 뒤에만 바뀐 alternate를 읽는다.
    return {
        state, world,
        // 후속 UI가 다른 Session의 완료 표식을 잘못 빌리지 않게 실제 수명 소유자를 확인한다.
        owns: (current) => current === owner,
        install: (effects, readOnlyForts, files) => {
            if (!installState.configured || !installState.bound || owner.loaded || state.started || world.state.started) throw new Error('편집 checkpoint의 실제 지연 조립/한 번 설치 계약');
            state.started = true; state.running = true;
            try {
                bindSessionFortFileSave(owner, readOnlyForts, files.writer());
                const fort = { ...effects.fort }, file = { ...effects.file }; // 외부 callable은 값형으로 복사하고 현재 getter와 장기 파일 owner를 유지한다.
                const currentOwner = () => owner.playerState.templateOwner, currentState = (slot) => owner.templateState.get(slot), notify = (slot) => owner.templateState.changed(slot);
                Object.assign(file, {
                    owner: currentOwner,
                    load: (slot, path) => {
                        const projection = installState.deferredFort ?? {}, load = { ...effects.load, typeCount: () => owner.core.types.length | 0, currentSlot: currentOwner, refreshTitle: file.title };
                        owner.templateStorage.loadFile(slot, projection, rawPath(path), load); installState.deferredFort = null; owner.services.missionFortImage = null;
                    },
                    valid: (slot) => existingEditorTemplateValid(owner.templateStorage, slot), manager: (slot) => { const bytes = header(owner, slot); return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(0, true); },
                    state: currentState, notify, subscriber: (slot) => loadSessionFortSubscriber(owner, slot), handle: () => owner.handle, setConfig: fort.setConfig,
                });
                Object.assign(fort, {
                    owner: currentOwner, inMission: () => owner.core.bridgeState.mission ? 1 : 0, editor: () => owner.globals.editor,
                    file: () => {
                        const missing = {
                            path: file.path, exists: file.exists, owner: currentOwner, state: currentState, notify,
                            manager: (slot, path, argument) => createNewEditorFortManager(owner.templateStorage, files, slot, path, argument, { templateAssertion: file.assertion }), data: () => createSessionNewFortData(owner),
                            subscriber: file.subscriber, handle: file.handle, configure: file.setConfig, title: file.title,
                        };
                        const invalid = { ...effects.invalid, defaultName: fort.defaultName, header: (slot) => header(owner, slot), clear: (slot) => owner.templateStorage.clear(slot) }; // clear 고정 owner와 뒤의 현재 header를 원문 부모가 구별한다.
                        const alternate = { get value() { return state.alternate; }, set value(value) { state.alternate = value; } };
                        installEditorFortFile(alternate, missing, file, invalid); installState.deferredFort = null; owner.services.missionFortImage = null;
                    },
                    world: () => world.load(), deck: (slot) => world.deck(slot), priests: () => owner.runtime.finishMissionPriests(), camera: () => need(owner.services.install, 'resetCamera'), production: () => need(owner.services.ownership, 'refreshProduction'),
                    coreWrite: (slot) => { header(owner, slot); owner.writeFortCoreDataBody(slot); }, snapshot: (slot) => snapshotSessionInstallingFort(owner, world.state, slot), state: currentState, notify,
                    startupStateCheck: () => checkStartupState(effects.startup), editorPlayers: () => installSessionEditorPlayers(owner, world.state, effects.players),
                });
                if (!installExistingEditorFort(fort)) return false;
                state.ready = true; return true;
            } finally { state.running = false; } // 현재 manager/State/Config/객체/난수 효과는 남기고 동기 guard만 반납한다.
        },
    };
}
