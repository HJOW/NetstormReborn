// 실제 Node 소켓/파일·시계/레지스트리/진단을 순수 RootServer에 공급한다. 앱의 renderer/모드에는 공개하지 않는다.
'use strict';
const path=require('node:path'); // 설치/사용자/배포 템플릿 경로 값만 계산한다.
const {RootPlatformDevices}=require('./root-platform-devices.js'); // 현재 OS/동기 장치다.
const {readRootRegistryValue}=require('./root-legacy-registry.js'); // 고정 읽기 전용 Windows 기본값 장치다.
const {RootSocketDevice}=require('./root-socket-device.js'); // 현재 실제 TCP/UDP와 select다.
const {RootSharedGuildStorage}=require('./root-shared-guild-storage.js'); // 같은 사용자 Saves 우선 읽기/모든 자동 쓰기다.
const {RootSharedFileWatch}=require('./root-shared-file-watch.js'); // 실제 mtime/전체 binary 읽기다.
const {RootServerListFiles}=require('./root-server-list-file.js'); // 현재 raw 서버 목록 파일 부모다.
const {RootPacketRecord}=require('./root-packet-record.js'); // 같은 실제 ClockState/사용자 Diagnostics 기록이다.

// 생성은 경로/참조만 보관한다. 실제 파일/소켓/시계는 Core의 원문 선택 위치에서만 호출한다.
function createRootServerDevices(options) { if(options.sharedDatagramPort!==undefined&&typeof options.sharedDatagramPort!=='boolean')throw new TypeError('LAN 서버 UDP 공유 옵션은 논리값이어야 합니다.');const platform=new RootPlatformDevices({...options,registryValue:readRootRegistryValue}),working=platform.filePath('.'),user=path.resolve(options.userRoot),pending=new Set(),wrapped=new WeakSet(),failures=[];
    // 이미 완료한 promise/소켓을 장기 배열에 보관하지 않고 실제 진행 중 OS close만 기다린다.
    const track=(completion)=>{const promise=Promise.resolve(completion);pending.add(promise);promise.then(()=>pending.delete(promise),(error)=>{pending.delete(promise);failures.push(error);});};
    // accept/detach에도 같은 종료 관찰을 붙인다. LAN 호스트는 현대 OS의 후발 Client 공유를 위해 첫 UDP bind부터 reuse를 명시한다.
    const wrap=(socket)=>{if(wrapped.has(socket))return socket;wrapped.add(socket);if(options.sharedDatagramPort){const open=socket.openDatagram.bind(socket);socket.openDatagram=(port)=>open(port,true);}const close=socket.close.bind(socket),accept=socket.accept.bind(socket),detach=socket.detach.bind(socket);socket.close=()=>{const result=close();track(socket.waitClosed());return result;};socket.accept=()=>{const result=accept();if(result.result>0&&result.device)wrap(result.device);return result;};socket.detach=()=>{const result=detach();if(result)wrap(result);return result;};return socket;};
    // 원문 생성은 실제 장치 생성자 한 번이며 socket open은 생성자에서 수행하지 않는다.
    const createSocket=()=>wrap(new RootSocketDevice());
    // 새로 발생한 정리까지 모두 비운 뒤 처음 OS 종료 오류를 전달한다.
    const waitClosed=async()=>{while(pending.size)await Promise.allSettled([...pending]);if(failures.length)throw failures[0];};
    return{configuration:platform.configuration(),trace:platform.trace(),clock:platform.clock(),addresses:platform.addresses(),process:platform.process(),allocate:(length)=>platform.allocate(length),storage:new RootSharedGuildStorage(working,path.join(working,'d'),user,{moduleDirectory:options.serverTemplateDirectory??options.moduleDirectory}),sharedFiles:new RootSharedFileWatch().devices(),serverListFiles:new RootServerListFiles(),createRecord:(clock)=>new RootPacketRecord({clock,root:user}),createSocket,select:RootSocketDevice.select,waitClosed};
}
module.exports={createRootServerDevices}; // main/worker만 이 factory와 순수 RootServer를 함께 사용한다.
