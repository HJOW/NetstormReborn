// 원문 State37의 동기 몸체와 Electron 내부 서버 시작의 비동기 OS 경계를 구별한다.
import {LocalMissionParentResult} from '../../../webpj/www/core/raw-local-mission-state.js';
// 선택한 시점의 실제 callback만 요구한다. 앞선 상태 쓰기나 장치 효과를 되돌리지 않는다.
function need(hooks,name) { if(typeof hooks?.[name]!=='function')throw new Error('로컬 서버 시작의 실제 장치 미연결:'+name);return hooks[name]; }
// 원문 실제 현재/다음144BYTE를 선택한다.
function block(state,name) { const value=state?.[name];if(!(value instanceof Uint32Array)||value.length!==36)throw new RangeError('로컬 서버 시작의 실제144BYTE 부족:'+name);return value; }
// 원문00542624의 여섯 후보 순서다. Electron은 이 목록으로 외부 실행 파일을 탐색하지 않는다.
const PREFIXES=Object.freeze(['.\\debug\\','..\\r\\debug\\','..\\..\\r\\debug\\','.\\r\\debug\\','.\\','..\\']);
// 사용: installNativeLocalServerLaunch(같은State,실제장치). 원문 대조/다른 동기 소비자용이며 공통 phase 확정은 caller다.
export function installNativeLocalServerLaunch(state,hooks) {
    if(block(state,'current')[0]!==37)throw new Error('로컬 서버 시작의 현재37 계약');need(hooks,'progress')();need(hooks,'closeDiscovery')();const executable=need(hooks,'executable')();
    for(const prefix of PREFIXES){const candidate=need(hooks,'format')(prefix,executable);if(!need(hooks,'exists')(candidate)){block(state,'next')[0]=34;continue;}need(hooks,'launch')(candidate,'lan',0);block(state,'next')[0]=38;return LocalMissionParentResult.Commit;} // 첫 비영 출처에서만 실행하며 각 이전 실패 뒤 다음34를 남긴다.
    return LocalMissionParentResult.Commit;
}
// 보호 preload만 사용한다. 경로/실행 파일/Node API는 renderer에 주지 않으며 실제 준비를 기다린다.
export async function startElectronLocalRoot(host,basePort,broadcastPort) {
    if(typeof host?.localRoot?.start!=='function')throw new Error('내장 로컬 서버의 보호 시작 장치 미연결');const result=await host.localRoot.start(basePort,broadcastPort);if(result?.phase!=='running')throw new Error('내장 로컬 서버가 실제 준비되지 않았습니다:'+String(result?.error??result?.phase));return result;
}
