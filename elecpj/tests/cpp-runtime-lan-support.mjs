// C++ 동일 입력 재생에 Electron의 실제 LAN 장기 전역/Client/옵션 공장을 붙인다. 창/소켓은 이 준비에서 열지 않는다.
import { Netstorm } from '../../webpj/www/netstorm.js';
import { MemoryColorMapFiles } from '../../webpj/www/core/color-map-files.js';
import { createRequire } from 'node:module';
import fs from 'node:fs'; // 두 번째 실행의 시작 Fort를 임시 작업 폴더에 둔다.
import path from 'node:path';
import { MessageChannel } from 'node:worker_threads';
import { createElectronPlatform } from '../src/platform/game-platform.js';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { attachCppRuntimeNativeScene } from './cpp-runtime-native-support.mjs';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { ModGameHost } from '../../webpj/www/modding/mod-game-host.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
import { Config, ConfigRegistry, configParseLong } from '../../webpj/www/assets/config.js'; // 저장 옵션의 intro만 읽는다.
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';
import { installCppIncomeReplay } from '../tools/cpp-income-device-replay.mjs'; // 제품 Content 설치에서 실제 수입 할당 입력만 대여한다.
import { LanRecoveryHostService, makeLanRecoveryHandler } from '../src/host/lan-recovery-service.js'; // 제품 main의 같은 복구 거래·IPC 처리기다(EL-9-85).

// 정식 Editor 제공자도 같은 실제 보호 파일을 읽고 쓰며 별도 임시 saved owner를 만들지 않는다.
const require = createRequire(import.meta.url), { SavedStateFile } = require('../main/saved-state-file.js'), { OptionsFileStore } = require('../main/options-file-store.js'),
    { LanSocketSession } = require('../main/lan-socket-session.js'), { parse } = require('../../webpj/node_modules/acorn');

// scope.after는 실제 Client→보호 파일→자산을 생성 역순으로 반납한다. 선택되지 않은 전송 장치는 호출 지점에서 거부한다.
export function cppRuntimeLanScene(scope, client, { ports = null, socketReplay = null, crtReplay = null, stateAllocationReplay = null, incomeAllocationReplay = null, startupStateCheck = 0, recovery = false } = {}) {
    if (ports && (ports.length !== 4 || new Set(ports).size !== 4 || ports.some(port => !Number.isInteger(port) || port < 1 || port > 65535))) throw new TypeError('C++ 재생의 실제 대기실/세 게임 포트 필요');
    if (socketReplay !== null && typeof socketReplay !== 'function') throw new TypeError('C++ 실제 소켓 재생 결속 함수 필요');
    if (crtReplay !== null && typeof crtReplay !== 'function') throw new TypeError('C++ 실제 CRT 재생 결속 함수 필요');
    if (stateAllocationReplay !== null && typeof stateAllocationReplay !== 'function') throw new TypeError('C++ 실제 State 할당 입력 결속 함수 필요');
    if (incomeAllocationReplay !== null && typeof incomeAllocationReplay !== 'function') throw new TypeError('C++ 실제 수입 할당 입력 결속 함수 필요');
    const io = editorFileIpcScene(scope), saved = new SavedStateFile(io.metadataRoot);
    if (client.startupOptions) { const folder = path.join(io.metadataRoot, 'Saves'); fs.mkdirSync(folder, { recursive: true }); fs.writeFileSync(path.join(folder, 'options.cfg'), client.startupOptions); } // 두 번째 실행의 시작 옵션을 CPP가 읽은 것과 같은 바이트로 미리 둔다.
    if (client.startupState?.[0]) { const folder = path.join(io.metadataRoot, 'Saves'); fs.mkdirSync(folder, { recursive: true }); for (const [index, name] of ['!state.dat', '!state.dat.lan'].entries()) fs.writeFileSync(path.join(folder, name), client.startupState[index]); } // 재접속 프로세스가 CPP에서 읽은 것과 같은 복구 저장을 미리 둔다(EL-9-85).
    if (client.startupFort) { const folder = path.join(io.workRoot, 'D'); fs.mkdirSync(folder, { recursive: true }); fs.writeFileSync(path.join(folder, ['SceneHost', 'ScenePeer', 'SceneRemote'][client.owner - 1] + '.fort'), client.startupFort); } // 두 번째 실행의 시작 Fort를 CPP가 읽은 것과 같은 바이트로 미리 둔다(EL-9-08). scope.after(() => saved.dispose());
    // 제품 main.js처럼 같은 사용자 !state.dat 위의 복구 서비스와 신뢰 출처 처리기를 만든다. recovery=false면 기존 Legacy 단독 reader 경로다. (2026-12-23 EL-9-85)
    const recoveryService = recovery ? new LanRecoveryHostService(saved) : null, recoveryHandler = recovery ? makeLanRecoveryHandler({ service: recoveryService, isTrustedSender: event => event.trusted === true }) : null;
    if (recoveryService) scope.after(() => recoveryService.dispose());
    const sessions = []; let application = null; // 각 보호 포트와 실제 OS 세션은 현재 앱만 소유하고 Client 뒤에 반납한다.
    scope.after(() => Promise.all(sessions.map(session => session.dispose())));
    const unused = () => { throw new Error('C++ Fort 재생에서 아직 선택하지 않은 실제 OS 전송 장치'); };
    const host = { ...io.host, screenMode: undefined, savedState: saved,
        editorCatalog: { list: input => io.device.list(input), needsImport: () => io.device.needsImport(), startImport: input => io.device.startImport(input), stepImport: () => io.device.stepImport(), cancelImport: () => io.device.cancelImport() },
        storage: new OptionsFileStore(io.metadataRoot), resetAll: unused, quit: unused, display: { read: () => ({ width: 1024, height: 768 }), apply: unused },
        // 제품 preload의 netstormHost.lanRecovery와 같은 동기 IPC 응답 형식으로 main의 실제 복구 서비스를 빌린다. (2026-12-23 EL-9-85)
        lanRecovery: recovery ? Object.freeze({ request: request => { const event = { trusted: true }; recoveryHandler(event, structuredClone(request)); const result = structuredClone(event.returnValue); if (!result?.ok) throw new Error(result?.error || '복구 파일 응답 실패'); return result.value; } }) : undefined,
        lan: { open: async token => {
            const { port1, port2 } = new MessageChannel(), view = application._view(), event = new Event('message');
            sessions.push(new LanSocketSession(mainPort(port1))); // 실제 전송/실패/완료는 제품 main 장치가 결정한다.
            Object.defineProperties(event, { source: { value: view }, origin: { value: view.location.origin }, data: { value: { type: 'netstorm:lan-port', token } }, ports: { value: [port2] } }); view.dispatchEvent(event);
        } }, rootServers: { load: unused, save: unused }, packetRecord: { open: unused, write: unused, close: unused } };
    let readCrt = unused; // 실제 CRT 재생 결속 전의 조회를 거부하며 접두 반납 뒤 원래 Renderer 장치로 돌린다.
    let state = null, network = null, replayOwner = null; // 실제 앱별 Native 부모/장기 네트워크 owner이며 준비 전에 조회하면 거부한다.
    return {
        // 실제 LAN 전역 공급자는 Runtime을 만들기 전에 등록한다. OS 전송은 아직 선택하지 않는다.
        createApp: () => application = new Netstorm({ platform: { ...createElectronPlatform(host, crtReplay ? { readCrtClock: () => readCrt() } : {}), createColorMapFiles: () => new MemoryColorMapFiles() } }),
        // 실제 자산 뒤 네트워크 owner를 만들고 같은 Native 부모를 설치한다.
        prepareAssets(app, tape) {
            if (crtReplay) { const device = crtReplay({ app, tape, client }); if (!device || device.then || typeof device.clock !== 'function') throw new TypeError('C++ CRT 장치의 실제 동기 반환 필요'); readCrt = () => device.clock(); }
            let restoreStateAllocation = null; // 접두 뒤 정리는 원래 제품의 입력 장치로 돌린다.
            if (stateAllocationReplay) {
                const device = stateAllocationReplay({ app, tape, client }), original = app._campaignGameplayServices; // 결과 State가 아닌 기존 할당 입력 장치만 빌린다.
                if (!device || device.then || typeof device.fill !== 'function') throw new TypeError('C++ State 할당의 실제 동기 장치 필요');
                let active = true; // 이미 생성된 Session의 입력 closure도 접두 반납 뒤 원래 장치를 사용한다.
                app._campaignGameplayServices = (...args) => {
                    const services = original.apply(app, args); // 나머지 파일/월드/게임 장치는 원래 제품 부모가 구성한다.
                    if (typeof services.templateStateBytes !== 'function') throw new Error('C++ State 할당의 기존 제품 입력 장치 누락');
                    const fallback = services.templateStateBytes; // 같은 제품 입력 장치를 Session 수명 동안 보관한다.
                    services.templateStateBytes = bytes => active ? device.fill(bytes, 1, 0xffffffff) : fallback(bytes); // 관측한 Session site1의 실제 입력만 초기화 전에 공급한다.
                    return services;
                };
                restoreStateAllocation = () => { active = false; app._campaignGameplayServices = original; }; // 같은 함수 정체성과 기존 Session의 입력까지 복구한다.
            }
            const incomeSource = incomeAllocationReplay?.({ app, tape, client }); // 해당 Client의 실제 기록만 같은 설치에 연결한다.
            const attach = () => attachCppRuntimeNativeScene(scope, app, client, { io, saved, startupStateCheck, prepareClient(current) {
                attachMenuButtonDocument(current);
                if (ports) { current._gameData.setInt('lanLobbyPort', ports[0]); current._gameData.setInt('gameServerPort', ports[client.owner]); current._gameData.set('lanServerAddress', '127.0.0.1'); } // 수집 CLI의 같은 초기 설정이며 최종 cfg/장기 전역을 대입하지 않는다.
                const startupIntro = client.startup?.values?.intro; if (typeof startupIntro === 'string' && startupIntro !== '') current._gameData.setInt('intro', Number.parseInt(startupIntro, 10)); // 부팅 설정의 intro 인자(두 번째 실행은 저장된 옵션의 영상 재생을 끈다).
                else if (client.startupOptions) { const options = new Config(new ConfigRegistry()); options.loadBytes(client.startupOptions, decodeOriginalText); const saved = options.getRaw('intro'); if (saved !== null) current._gameData.setInt('intro', configParseLong(saved)); options.dispose(); } // 부팅 인자가 없으면 CPP처럼 저장 옵션의 intro를 쓴다(복구 실행은 인트로 상태를 건너뛴다, EL-9-85).
                const teleportFree = client.startup?.values?.getTeleportTechFree; if (typeof teleportFree === 'string' && teleportFree !== '') current._gameData.setInt('getTeleportTechFree', Number.parseInt(teleportFree, 10)); // 수집 CLI의 --extra-setting과 같은 Deck 분기 설정이다(EL-9-76).
                const store = new ModStore({ storage: host.storage, validatePackage: text => readModPackage(text, { parse }) }), mods = new ModManager({ host: new ModGameHost(current), source: current._modTimeSource, store, createWorker: unused });
                current._mods = mods; scope.after(() => mods.dispose()); // 실제 보호 저장소의 부재를 읽으며 미선택 guest 실행은 거부한다.
                network = current.platform.extensions.invoke('client.ready', unused, current);
                if (socketReplay) {
                    const ensure = network.ensureChannel.bind(network); let selected = null; // 실제 생성된 한 보호 채널에만 기록 장치를 결속한다.
                    network.ensureChannel = async () => { const channel = await ensure(); if (!selected) { replayOwner = socketReplay(channel, { app: current, tape, client }); if (replayOwner?.then) throw new TypeError('C++ 소켓 재생 결속은 동기여야 합니다.'); selected = channel; } else if (selected !== channel) throw new Error('C++ 기록의 다른 소켓 채널'); return channel; };
                }
                current.platform.extensions.invoke('client.prepareNativeState', unused, current);
            }, createState(current) { // 정식 제공자가 소유한 같은 Native 부모만 공개 호출로 진행한다.
                return { poll: () => current.platform.extensions.invoke('state.poll', unused, current),
                    multiplayerFrame: () => current.platform.extensions.invoke('input.frame', unused, current),
                    dispose: () => current.platform.extensions.invoke('client.dispose', unused, current) };
            } });
            if (incomeAllocationReplay) { const lease = installCppIncomeReplay(app, incomeSource, attach); state = lease.result; scope.after(lease.release); }
            else state = attach();
            if (crtReplay) scope.after(() => { readCrt = () => Math.trunc(performance.now()); }); // prefix 밖 정리는 CRT 기록을 소비하지 않고 원래 장치를 사용한다.
            if (restoreStateAllocation) scope.after(restoreStateAllocation); // Native 반납 전에 실제 기록 장치 대여를 끝낸다.
            if (socketReplay) scope.after(() => replayOwner?.abort()); // 접두 정리에서는 Client보다 먼저 기록 장치를 중단하며 후반 IO 완료로 세지 않는다.
        },
        // 설치한 같은 Native 상태 분배기를 빌린다.
        state: () => { if (!state) throw new Error('C++ Fort 재생의 Native 부모 준비 전'); return state; },
        // 설치한 같은 장기 LAN Client를 빌린다.
        network: () => { if (!network) throw new Error('C++ Fort 재생의 LAN Client 준비 전'); return network; },
        // 실제 Host/Join 입력 전에는 보호 전송도 열리지 않았는지 관측한다.
        openedSessions: () => sessions.length,
    };
}

// Electron의 event.data 외형만 어댑트하고 실제 Node MessagePort/소켓 완료는 원문 장치에 위임한다.
function mainPort(port) {
    const listeners = new Map(); // 실제 listener 정체성을 반납 때까지 보관한다.
    return { on: (name, listener) => { const wrapped = name === 'message' ? data => listener({ data }) : listener; listeners.set(listener, wrapped); port.on(name, wrapped); },
        off: (name, listener) => { port.off(name, listeners.get(listener)); listeners.delete(listener); }, start: () => port.start(), postMessage: value => port.postMessage(value), close: () => port.close() };
}

// 제품의 웹 Menu DOM 단추만 담는 표시 장치다. 게임 입력/성공 상태/시각은 구현하거나 대신 진행하지 않는다.
function attachMenuButtonDocument(app) {
    const root = app._root, buttons = []; // 붙임/제거와 실제 EventTarget 리스너 수명을 보관한다.
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1024, cssHeight: 768 }); root.clientWidth = 1024;
    root.appendChild = button => { buttons.push(button); return button; };
    root.ownerDocument.createElement = tag => {
        if (tag !== 'button') throw new Error('C++ Fort 재생의 미연결 DOM 표시 종류:' + tag);
        const button = new EventTarget(), attributes = new Map(); // DOM 표시 속성과 리스너만 소유한다.
        return Object.assign(button, { style: {}, setAttribute: (name, value) => attributes.set(name, String(value)), getBoundingClientRect: () => ({ width: 70 }),
            remove: () => { const index = buttons.indexOf(button); if (index >= 0) buttons.splice(index, 1); } });
    };
    const view = new EventTarget(), frames = new Map(); let serial = 0; // 표시 예약은 보관하고 명시 C++ 재생 드라이버만 실제 프레임을 전진한다.
    Object.assign(view, { crypto: globalThis.crypto, location: { origin: 'netstorm-app://game' }, requestAnimationFrame: callback => { frames.set(++serial, callback); return serial; }, cancelAnimationFrame: id => frames.delete(id) });
    root.ownerDocument.defaultView = view;
}
