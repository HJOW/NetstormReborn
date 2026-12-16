// 실제 Client의 장기 카메라·시각·프로세스와 현재 부모를 메타 Rig에 연결한다.
import {retargetNativeCameraRig} from './native-camera-rig.js';

// 현재 모드에 따라 같은 참가자 섬 또는 Player 기술 부모의 DWORD를 읽는다.
function currentParent(app,game,challenge,storage){
 if(!game.player.playerKnown)return 0;
 if(storage.ownerMode.challenge){if(!game.player.playerKnown)return 0;const bytes=challenge.participant(game.player.battleOwner);return new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(0xb8,true);}
 const records=app._clientCoreData.players,at=(game.player.battleOwner>>>0)*180+0x9c;
 if(at>records.length||records.length-at<4)throw new RangeError('CameraRig 현재 Player 기술 DWORD 범위');
 return new DataView(records.buffer,records.byteOffset+at,4).getUint32(0,true);
}

// 선택한 Rig만 현재 장기 전역을 빌리며 owner가 없으면 프로세스를 만들지 않는다.
export function animateClientMetaCamera(app,initial,target){
 const game=app?._clientGameplay,challenge=app?._clientChallenge,local=app?._clientLocal,clock=app?._gameClock,storage=app?._surfaceStorage,kernel=app?._clientKernel,cloud=app?._clientKencloud;
 if(!game||!challenge||!local||!clock||!storage||!kernel||!cloud)throw new Error('CameraRig 실제 Client 장치 없음');
 const camera=challenge.projection().camera;
 const globals={camera,refresh:local.metaRefresh(),rebuild:local.metaRebuild(),type:()=>challenge.cameraAnimatorType,spring:{now:()=>clock.time().game,fast:()=>game.player.special,cameraHeight:()=>camera.height}};
 const hooks={currentObject:()=>currentParent(app,game,challenge,storage),kernel:()=>kernel,host:()=>storage.processes.host,raw:sid=>{if(sid>65535||sid>=storage.pool.capacity)throw new RangeError('CameraRig 현재 SID 물리 범위');return storage.pool.slot(sid);},denominator:value=>game.camera().selectDenominator(value,cloud.worldRedraw()),assertion:(...args)=>storage.assertDisplay(...args)};
 retargetNativeCameraRig(initial,target,globals,hooks);
}

// 자기 참가자 생성의 원문 초기 높이와 목표를 사용한다.
export function startClientMetaIntroCamera(app){animateClientMetaCamera(app,-12,0);}
