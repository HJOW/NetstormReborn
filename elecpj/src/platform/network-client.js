// Electron에서만 자연 앱의 Client 생성/설정 해석/최종 OS 반납을 연결한다.
import {ClientLanConnectionGlobals} from '../network/client-lan-connection-globals.js';
import {ClientLanNsInfoGlobals} from '../network/client-lan-ns-info-globals.js';
import {NetstormNetworkClient} from '../network/netstorm-network-client.js';
import {createClientNsHud} from '../editor/create-client-ns-hud.js';
import {metaWarningParticipantName} from '../network/meta-warning-participant-name.js'; // 현재 앱의 CS 이름을 경고에 대여한다.
import {ClientChallengeGlobals} from '../network/client-challenge-globals.js'; // CS와 공통 좌표는 같은 자연 Client가 장기 소유한다.
import {CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS} from '../network/raw-challenge-state.js'; // Chat의 메타 식별이 읽는 참가자 표 범위다.
import {createRemoteLanRecovery} from '../network/remote-lan-recovery.js'; // 출하 renderer는 Node 대신 메인 복구 IPC를 대여한다.
import {retireGeneralBattleRecoveryContext} from '../network/general-battle-recovery-context.js'; // 실제 State Runtime 반납에서 이전 전투 정책/오류 수명도 닫는다.
// 필요한 보호 장치가 없는 host는 LAN을 광고하거나 Client 전역을 바꾸지 않는다.
// cpppj처럼 options.cfg의 게임·대기실 포트와 서버 주소를 새 LAN Client보다 먼저 현재 설정에 반영한다.
// 사용: 앱의 첫 Client 준비 때 한 번 호출한다. 저장 장치나 값이 없으면 기본값을 그대로 둔다. (2026-12-22 EL-9-40)
function applySavedLanOptions(app,host) {
    let values;
    // 저장 파일을 못 읽어도 LAN은 기본 포트로 계속 쓸 수 있어야 하므로 경고만 남긴다. (2026-12-22 EL-9-40)
    try{const text=host.storage?.getItem?.('netstorm.lan');if(!text)return;values=JSON.parse(text).values;}catch(error){console.warn('저장한 LAN 설정을 읽지 못해 기본값을 씁니다.',error.message);return;}
    // 정수 포트 두 개를 게임 설정에 넣고 게임 포트는 장기 전역에도 반영한다.
    for(const name of ['gameServerPort','lanLobbyPort'])if(values[name]!==undefined)app._gameData.setInt(name,values[name]);
    if(values.gameServerPort!==undefined)app._clientGameplay.gameServerPort().value=values.gameServerPort>>>0;
    if(values.lanServerAddress!==undefined)app._gameData.set('lanServerAddress',values.lanServerAddress);
    if(values.multiplayerServerAddress!==undefined)app._gameData.set('multiplayerServerAddress',values.multiplayerServerAddress); // 직접 서버 접속 주소(2026-12-24 EL-MPIP-1)
}

// LAN·서버 설정·패킷 기록 장치가 있으면 네트워크 확장 기능을 만든다.
export function createNetworkClientExtensions(host) {
    if([host?.lan?.open,host?.rootServers?.load,host?.rootServers?.save,host?.packetRecord?.open,host?.packetRecord?.write,host?.packetRecord?.close].some((method)=>typeof method!=='function'))return{};const owners=new WeakMap(); // 실제 앱마다 현재 Client 한 세대만 보관한다.
    // 같은 물리면 재사용하며 이전 owner를 새 세대로 위장하지 않는다. host.createLanRecovery가 있으면 실제 복구 Client 공장으로 주입하고 없으면 Legacy 경로(원래 파일 factory)로 둔다. (2026-12-09 WB04-E1869)
    // host.deleteLanRecoveryCheckpoint이 있으면 Native/기록 삭제 거래로 주입하고 없으면 원래 직접 삭제를 유지한다. (2026-12-09 WB04-E1870)
    const ready=(app)=>{let owner=owners.get(app);if(!owner){applySavedLanOptions(app,host);const remote=typeof host.lanRecovery?.request==='function'&&typeof host.createLanRecovery!=='function';owner=new NetstormNetworkClient(app,host,{createLanRecovery:typeof host?.createLanRecovery==='function'?host.createLanRecovery:remote?()=>createRemoteLanRecovery(app,host):null,deleteLanRecoveryCheckpoint:typeof host?.deleteLanRecoveryCheckpoint==='function'?host.deleteLanRecoveryCheckpoint:remote?()=>owner.lanRecovery().deleteCheckpoint():null});owners.set(app,owner);}return owner;};
    // 동기 Native 정리 거부 시 장부를 유지하고, 시작한 실제 종료는 그 세대의 Promise로 기다린다.
    const dispose=(app)=>{const owner=owners.get(app);if(!owner){app._clientChallenge?.dispose();return;}const pending=owner.dispose();owners.delete(app);return pending;}; // ready 전 실패한 Client의 BSS owner도 최종 반납한다.
    // 자기 LAN 게시가 없을 때도 원래 Poll을 정확히 한 번 호출한다. 새 owner/요청은 조회 때문에 만들지 않는다.
    const pollReconnect=(app,poll,load,reject)=>{const owner=owners.get(app);return owner?owner.pollReconnectBattleWorld(poll,load,reject):poll();};
    // 실제 네트워크 Client를 제공하는 호스트에서 같은 HUD·메뉴 수명을 NSInfo 공장에 연결한다.
    // 입력 창에서 확정한 서버 주소를 cpppj와 같은 lanServerAddress 키에 남긴다. (2026-12-22 EL-9-40)
    const saveServerAddress=(app,address)=>{try{host.storage?.setItem?.('netstorm.lan',JSON.stringify({version:1,values:{lanServerAddress:address}}));}catch(error){console.warn('LAN 서버 주소를 저장하지 못했습니다.',error.message);}};
    // 직접 서버 접속의 마지막 유효 주소만 같은 LAN 묶음(options.cfg multiplayerServerAddress)에 쓴다. 다른 키는 그대로 둔다(2026-12-24 EL-MPIP-1).
    const saveMetaServerAddress=(app,address)=>{try{host.storage?.setItem?.('netstorm.lan',JSON.stringify({version:1,values:{multiplayerServerAddress:address}}));}catch(error){console.warn('멀티플레이어 서버 주소를 저장하지 못했습니다.',error.message);}};
    return{'lan.saveServerAddress':saveServerAddress,'lan.saveMetaServerAddress':saveMetaServerAddress,'campaign.warning.challengePlayerText':metaWarningParticipantName,'campaign.warning.challengePlayerName':metaWarningParticipantName,'state.leaveMetamap':app=>{const owner=owners.get(app);if(!owner)throw new Error('현재 자연 Client 네트워크 준비 전');return owner.leaveMetaDisplay();},'hud.createNsInfo':(app,root,ui,devices)=>createClientNsHud(app,root,ui,devices),'campaign.warning.battleCompletion':()=>true,'battle.retireContext':(app,world)=>retireGeneralBattleRecoveryContext(world),'mods.lanBattle':app=>owners.get(app)?.lanBattleContext()?.modBattle??null,'client.connectionGlobals':(local)=>new ClientLanConnectionGlobals(local),'client.nsInfoGlobals':()=>new ClientLanNsInfoGlobals(),'client.challengeGlobals':()=>new ClientChallengeGlobals(),'client.ready':ready,'client.optionsInterpreted':(app)=>owners.get(app)?.interpretOptions(),'network.client':(app)=>{const owner=owners.get(app);if(!owner)throw new Error('현재 자연 Client 네트워크 준비 전');return owner;},'multiplayer.startLobby':(app,host,startOnly)=>ready(app).lanLobby().start(host,startOnly),'multiplayer.closeLobby':(app,retire=false)=>owners.get(app)?.closeLobby(retire),'battle.pollReconnectRequest':pollReconnect,'state.poll':(app)=>owners.get(app)?.pollState()??false,'network.pump':(app)=>owners.get(app)?.pumpState()??false,'client.metaParticipantRecords':app=>app._clientChallenge?.current?app._clientChallenge.bytes().subarray(CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_OFFSET+CHALLENGE_PARTICIPANT_BYTES*CHALLENGE_PARTICIPANTS):new Uint8Array(0),'input.pending':app=>owners.get(app)?.pendingInput()??null,'network.stateDestination':(app)=>owners.get(app)?.stateDestination()??0,'client.awaitCallbacks':(app)=>owners.get(app)?.waitForCallbacks(),'client.shutdownDevices':app=>owners.get(app)?.shutdownForWorldRetirement(),'client.retireRecovery':app=>owners.get(app)?.disposeLanRecovery(),'client.assertCanDispose':(app)=>owners.get(app)?.assertCanDispose(),'client.dispose':dispose,'client.prepareQuit':dispose};
}
