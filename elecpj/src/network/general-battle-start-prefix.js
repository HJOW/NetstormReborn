// UberLan.inc의 일반 State7 캡처→정리→복원→이전 내부 전송 반납 경계를 옮긴다.
import {captureLocalMissionStarting,restoreLocalMissionStarting} from '../../../webpj/www/core/raw-local-mission-state.js';
// 선택한 실제 하위만 요구하며 실패 전 캡처/정리/쓰기를 되돌리지 않는다.
function need(device){if(typeof device!=='function')throw new Error('일반 전투 State7 앞단의 실제 장치 미연결');return device;}
// 같은 현재 State/Client·editor를 빌리며 새 World/연결/성공 상태는 만들지 않는다. source.network.editor는 실제 인계할 내부 장치다.
export function prepareGeneralBattleStartPrefix(context,request,source,devices){
    const {local,gameplay,storage,html,kencloud,subscribers,editor}=context,state=local.state(),network={...source.network},meta=source.meta??null; // CPP의 지역 network 값 사본으로 외부 그릇의 후속 교체와 구별한다.
    if(state.current[0]!==7||request.starting||(!request.nativeState&&!meta&&need(devices.hasMission)()))throw new Error('일반 State7 앞단의 실제 현재 요청/비미션 계약');
    need(devices.loading)();gameplay.camera().selectDenominator(0,kencloud.worldRedraw());
    const values={get zonePending(){return local.zonePending().value;},get gameTicks(){return local.gameTicks().value;},set gameTicks(value){local.gameTicks().value=value;},get sourceType(){return local.sourceType().value;},set sourceType(value){local.sourceType().value=value;},set titleInitial(value){html.text.background[0]=value;}}; // 같은 장기 DWORD/첫BYTE를 각 원문 읽기 위치에서 조회한다.
    request.starting=captureLocalMissionStarting(state.current,values);
    if(request.nativeState){request.storedZone=request.starting.zonePending!==0;request.zoneToken=request.storedZone?state.current[32]:0;}
    need(devices.cleanupWorld)(1,meta);local.cdPresent().value=need(devices.cdPresent)();
    const command=need(devices.commandGump)();if(command)need(devices.bubbleGump)(command,0x02000088,0,0);
    restoreLocalMissionStarting(state.current,request.starting,values);storage.ownerMode.battle=true;storage.links.battle=true;need(devices.startScene)(true);
    if(need(devices.currentWorld)())throw new Error('일반 State7 정리 뒤 이전 World 대여 잔류');
    if(editor.transport){if(editor.transport!==network.editor)editor.transport.closeOwnedConnections();editor.transport=null;}
    need(devices.ensureFortFiles)();
    if(request.nativeState){const handle=subscribers.handle(),end=handle.indexOf(0);if(end<0)throw new RangeError('일반 State7 현재 이름의 NUL 누락');request.handle=String.fromCharCode(...handle.subarray(0,end));}
    return request.starting;
}
