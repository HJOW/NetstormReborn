// 독립된 실제 Client 두 개의 GeneralBattle Session을 구성한다. 게임 계산은 원래 공장/수명/패킷 본체가 맡는다.
import {CampaignGameWorld} from '../../webpj/www/core/campaign-game-world.js';
import {multiplayerFortScene} from './netstorm-multiplayer-connect-support.mjs';
import {makeGeneralBattleWorldInstall} from '../src/network/general-battle-world-install.js';
import {prepareGeneralBattleSession} from '../src/network/general-battle-session-prepare.js';

// State7의 실제 준비된 물리를 입력으로 공급하고 같은 장기 장치와 전체 World 수명을 연결한다.
// options.prepare=false는 공개 Login 준비 API가 모듈을 설치하게 하며 localLogin에는 실제 전송/화면 장치를 전달한다.
export function contentReplicationScene(t, server, options = {}) {
    const native=multiplayerFortScene(t,{nativeClientDevices:true}),app=native.app,gameplay=app._clientGameplay,storage=app._surfaceStorage,sounds=[];
    // 같은 SoundPlayer의 실제 호출을 관측한 뒤 원문으로 전달한다. 시험의 기본 음향 장치는 비활성 입력이다.
    const play=app._clientSoundPlayer.playNameAt.bind(app._clientSoundPlayer);
    app._clientSoundPlayer.playNameAt=(x,y,name,loop)=>{sounds.push(name);return play(x,y,name,loop);};
    app._clientLocal.state().current[0]=7;gameplay.world.missionPost=false;storage.ownerMode.battle=true;storage.links.battle=true;app._clientCoreData.select(gameplay.player,0,1,1);
    const request={handle:'ContentReplication',reconnect:false,zone:new Uint8Array(0),storedZone:false,zoneToken:0,consumed:false,starting:{zonePending:0,gameTicks:0,sourceType:0}},install=makeGeneralBattleWorldInstall(request),configure=install.configureOwner;
    let owner; // 실제 생성자가 만든 같은 owner만 준비 함수에 전달한다.
    install.configureOwner=(current)=>{configure(current);owner=current;};
    const world=new CampaignGameWorld(app._gameAssets,app._gameData.files,{},'ContentReplication',{
        ...app._campaignGameplayServices(),...app._campaignSharedServices(),worldInstall:install,adoptPreparedWorld:true,adoptInitializedPlayers:true,localLogin:options.localLogin??{},missionFortImage:undefined,missionFortRequest:undefined,
        missionFortFileSelect:()=>{throw new Error('내용물 경계 검사에서 Fort 파일 선택은 미사용');},
    },{x:1280,y:720});
    t.after(async()=>{world.dispose();await native.finish();});
    const session=world.session();if(options.prepare!==false)prepareGeneralBattleSession(owner);gameplay.boss().value=server;gameplay.server().value=server;
    const packets=[]; // 전송 장치 경계에서 실제 원본 writer가 작성한 선언 길이만 복사한다. 패킷 내용/승인 값은 만들지 않는다.
    storage.transmission.hooks.broadcastMutable=(bytes)=>{const length=bytes[2]|bytes[3]<<8;packets.push(bytes.slice(0,length));};
    app._clientSp.store().set(1,0x44c80000);app._clientSp.store().set(2,0x44c80000); // 각 독립 실제 SP 저장소의 시작 입력1600이다.
    return{app,world,session,owner,core:session.core(),storage,packets,sounds};
}
