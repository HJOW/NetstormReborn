// C++ 동일 입력 재생에 Electron의 실제 LAN 장기 전역/Client/옵션 공장을 붙인다. 창/소켓은 이 준비에서 열지 않는다.
import { Netstorm } from '../../webpj/www/netstorm.js';
import { MemoryColorMapFiles } from '../../webpj/www/core/color-map-files.js';
import { createRequire } from 'node:module';
import { createElectronPlatform } from '../src/platform/game-platform.js';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { attachCppRuntimeNativeScene } from './cpp-runtime-native-support.mjs';

// 정식 Editor 제공자도 같은 실제 보호 파일을 읽고 쓰며 별도 임시 saved owner를 만들지 않는다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');

// scope.after는 실제 Client→보호 파일→자산을 생성 역순으로 반납한다. 선택되지 않은 전송 장치는 호출 지점에서 거부한다.
export function cppRuntimeLanScene(scope, client) {
    const io = editorFileIpcScene(scope), saved = new SavedStateFile(io.metadataRoot); scope.after(() => saved.dispose());
    const unused = () => { throw new Error('C++ Fort 재생에서 아직 선택하지 않은 실제 OS 전송 장치'); };
    const host = { ...io.host, screenMode: undefined, savedState: saved,
        editorCatalog: { list: input => io.device.list(input), needsImport: () => io.device.needsImport(), startImport: input => io.device.startImport(input), stepImport: () => io.device.stepImport(), cancelImport: () => io.device.cancelImport() },
        storage: { getItem: unused, setItem: unused, removeItem: unused }, resetAll: unused, quit: unused, display: { read: () => ({ width: 1024, height: 768 }), apply: unused },
        lan: { open: unused }, rootServers: { load: unused, save: unused }, packetRecord: { open: unused, write: unused, close: unused } };
    let state = null, network = null; // 실제 앱별 Native 부모/장기 네트워크 owner이며 준비 전에 조회하면 거부한다.
    return {
        // 실제 LAN 전역 공급자는 Runtime을 만들기 전에 등록한다. OS 전송은 아직 선택하지 않는다.
        createApp: () => new Netstorm({ platform: { ...createElectronPlatform(host), createColorMapFiles: () => new MemoryColorMapFiles() } }),
        // 실제 자산 뒤 네트워크 owner를 만들고 같은 Native 부모를 설치한다.
        prepareAssets(app) {
            state = attachCppRuntimeNativeScene(scope, app, client, { io, saved, prepareClient(current) {
                attachMenuButtonDocument(current);
                network = current.platform.extensions.invoke('client.ready', unused, current);
                current.platform.extensions.invoke('client.prepareNativeState', unused, current);
            }, createState(current) { // 정식 제공자가 소유한 같은 Native 부모만 공개 호출로 진행한다.
                return { poll: () => current.platform.extensions.invoke('state.poll', unused, current),
                    multiplayerFrame: () => current.platform.extensions.invoke('input.frame', unused, current),
                    dispose: () => current.platform.extensions.invoke('client.dispose', unused, current) };
            } });
        },
        // 설치한 같은 Native 상태 분배기를 빌린다.
        state: () => { if (!state) throw new Error('C++ Fort 재생의 Native 부모 준비 전'); return state; },
        // 설치한 같은 장기 LAN Client를 빌린다.
        network: () => { if (!network) throw new Error('C++ Fort 재생의 LAN Client 준비 전'); return network; },
    };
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
