// 25h 항해 실패를 현재 Client의 객체 안내·Tell·참가자 표시에 연결한다.
import {receiveNativeMetaSailError} from './native-meta-sail-error.js';
import {projectCameraCoordinates} from '../../../webpj/www/render/camera-view.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
// 원문 모드·CS 진단 뒤 같은 참가자와 현재 객체·UI만 선택한다.
export function receiveClientMetaSailError(app,client,packet){
 const storage=client.surfaceStorage(),held=app._surfaceStorage;if(!storage.ownerMode.challenge)return;const challenge=client.challengeGlobals();if(!challenge.current)storage.assertDisplay('CS','.\\State.cpp',0xd33);const game=client.gameplayGlobals();
 const h={translate:text=>Array.from(displayTextCodec.encode(client.translate(text)),byte=>String.fromCharCode(byte)).join(''),note:(id,text)=>{client.surfaceStorage();const current=app._surfaceStorage;if(!current||current!==held)throw new Error('항해 오류의 현재 Pool 교체');id>>>=0;if(id>65535||id>=current.pool.capacity)throw new RangeError('객체 안내의 실제 DWORD SID 물리 범위');const raw=current.pool.physical(id),data=new DataView(raw.buffer,raw.byteOffset,raw.byteLength),snapshot=game.camera().snapshot(),pixels=snapshot.pixels,[x,y]=projectCameraCoordinates(pixels.x,pixels.y,data.getFloat32(0xe,true),data.getFloat32(0x12,true)),ui=app._campaignProduction?.ui;if(!ui||typeof ui.showObjectHint!=='function')throw new Error('항해 오류의 실제 객체 안내 UI 미연결');const decoded=displayTextCodec.decode(Uint8Array.from(text,char=>char.charCodeAt(0)));return ui.showObjectHint(id,x,y,decoded);},tell:section=>client.menu().showNativePacketTell(section),update:(id,mask)=>client.updateMetaParticipant(id,mask)};
 receiveNativeMetaSailError(challenge,packet,{get subscriber(){return game.subscribers().mySubscriber().value;}},h);
}
// 원문의 고정 길이와 진입점으로 두 실제 수신표에 등록한다.
export function installClientMetaSailErrorReceiver(client,dispatch){dispatch.observe(0x25,()=>{});dispatch.version(0x25,1,0);dispatch.requireLength(0x25,8);dispatch.registerCanonicalDirect(0x25,0x004b47e0,(_sender,_connection,packet)=>{if(!client.surfaceStorage().ownerMode.challenge)return;if(typeof client.receiveMetaSailError!=='function')throw new Error('메타 항해 오류의 현재 Client 수신 장치 미연결');return client.receiveMetaSailError(packet);});}
