// C++ 동일 입력 재생에 Electron의 실제 LAN 장기 전역/Client/옵션 공장을 붙인다. 창/소켓은 이 준비에서 열지 않는다.
import { Netstorm } from '../../webpj/www/netstorm.js';
import { MemoryColorMapFiles } from '../../webpj/www/core/color-map-files.js';
import { createNetworkClientExtensions } from '../src/platform/network-client.js';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { attachCppRuntimeNativeScene } from './cpp-runtime-native-support.mjs';

// scope.after는 실제 Client→보호 파일→자산을 생성 역순으로 반납한다. 선택되지 않은 전송 장치는 호출 지점에서 거부한다.
export function cppRuntimeLanScene(scope, client) {
    const io = editorFileIpcScene(scope);
    const unused = () => { throw new Error('C++ Fort 재생에서 아직 선택하지 않은 실제 OS 전송 장치'); };
    const host = { ...io.host, lan: { open: unused }, rootServers: { load: unused, save: unused }, packetRecord: { open: unused, write: unused, close: unused } };
    let state = null, network = null; // 실제 앱별 Native 부모/장기 네트워크 owner이며 준비 전에 조회하면 거부한다.
    return {
        // 실제 LAN 전역 공급자는 Runtime을 만들기 전에 등록한다. OS 전송은 아직 선택하지 않는다.
        createApp: () => new Netstorm({ platform: { extensions: createNetworkClientExtensions(host), createColorMapFiles: () => new MemoryColorMapFiles() } }),
        // 실제 자산 뒤 네트워크 owner를 만들고 같은 Native 부모를 설치한다.
        prepareAssets(app) {
            state = attachCppRuntimeNativeScene(scope, app, client, { io, prepareClient(current) {
                attachMenuButtonDocument(current);
                network = current.platform.extensions.invoke('client.ready', unused, current);
                scope.after(() => current.platform.extensions.invoke('client.dispose', unused, current));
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
}
