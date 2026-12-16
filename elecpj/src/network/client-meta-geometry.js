// 같은 장기 Client의 현재 카메라와 CS 배치 전역에 26h를 연결한다.
import {observeNativeMetaGeometry,receiveNativeMetaGeometry} from './native-meta-geometry.js';

// 수신 시점의 화면 크기·카메라·실제 배치 상태를 사용하며 World를 요구하지 않는다.
export function receiveClientMetaGeometry(client,packet){
 const challenge=client.challengeGlobals(),mode={get value(){return challenge.geometryMode;},set value(value){challenge.geometryMode=value;}};
 receiveNativeMetaGeometry(packet,challenge.geometry(),mode,(width,height)=>client.gameplayGlobals().camera().updateTargetLimits(client.screenWidth(),client.screenHeight(),width,height));
}

// 원본 송신 관측·버전·길이·고정 수신 주소를 같은 등록표에 설치한다.
export function installClientMetaGeometryReceiver(client,dispatch){
 const storage=client.surfaceStorage();dispatch.observePacket(0x26,(packet,sending)=>observeNativeMetaGeometry(packet,sending,(expression,line)=>storage.assertDisplay(expression,'\\Ns\\O\\_p_packets.cpp',line)));
 dispatch.version(0x26,1,0);dispatch.requireLength(0x26,0xffff);dispatch.registerCanonicalDirect(0x26,0x004b45a0,(_sender,_connection,packet)=>receiveClientMetaGeometry(client,packet));
}
