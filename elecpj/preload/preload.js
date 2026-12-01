// elecpj 렌더러에 호스트 기능을 공개하는 preload 스크립트다. sandbox 안에서 실행되므로 electron 의 contextBridge·ipcRenderer 만 쓴다.
// 사용: 렌더러 코드는 이 파일을 직접 부르지 않고 src/platform/host-bridge.js 의 electronHost() 로 window.netstormHost 를 얻는다.
// 공개 범위는 아래 객체의 함수뿐이며 Node.js API·ipcRenderer 자체는 렌더러에 넘기지 않는다. 모드 iframe 에는 preload 가 실행되지 않는다.
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
'use strict';

const { contextBridge, ipcRenderer } = require('electron');

// main/main.js 의 같은 이름 상수와 짝을 이루는 IPC 통로 이름이다. sandbox preload 는 다른 로컬 파일을 require 할 수 없어 값을 따로 적고 검사로 대조한다. (2026-12-01 WB04-E1506)
const IPC_HOST_INFO = 'netstorm:host-info';
const IPC_QUIT = 'netstorm:quit';

// 렌더러에 공개하는 호스트 API 다. kind 로 Electron 판임을 알리고, info() 는 실행 환경, quit() 는 게임 종료를 요청한다. (2026-12-01 WB04-E1506)
const netstormHost = Object.freeze({
    kind: 'electron',
    info: () => ipcRenderer.invoke(IPC_HOST_INFO),
    quit: () => ipcRenderer.invoke(IPC_QUIT),
});

contextBridge.exposeInMainWorld('netstormHost', netstormHost);
