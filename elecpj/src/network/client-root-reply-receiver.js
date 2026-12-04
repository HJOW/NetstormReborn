// Client 수명의 Root0Fh 고정 F를 현재 전역/목록/사용자 파일에 연결한다. Meta/World 존재를 수신 자격으로 삼지 않는다.
import {observeRootLoginReply,receiveRootLoginReply,isCompact1071RootLoginReply} from './raw-root-login-reply.js';
import {saveClientRootServerList} from './root-server-list-disk.js';
// 원문10.78 비교는 minor 차이를 기록하고 major 차이에서만 현재 옵션/실제 Tell로 거부한다.
export function checkClientMetaVersion(client,tell,major,minor) { if(major!==10||minor!==78){client.writeDiagnosticLog(0x1d,'VERSION DIFFERENCE: You are 10.78. Meta Server is '+major+'.'+minor+'.\n');if(major!==10&&!client.configuration().getInt('suppressVersionMessage')){tell('MetaVerDiff('+major+'.'+minor+')');return false;}}return true; }
// 같은 장기 Client만 캡처하고 실제 선택한 시점의 UI·phase·표를 다시 읽는다.
export function receiveClientRootReply(client,host,packet) {
    const local=client.localStateGlobals();receiveRootLoginReply(packet,{state:local.state(),zones:local.metaZones().records,refresh:local.metaRefresh()},{version:(major,minor)=>checkClientMetaVersion(client,(section)=>{const menu=client.menu();if(typeof menu?.showNativePacketTell!=='function')throw new Error('0Fh 버전 안내의 현재 실제 UI 없음');menu.showNativePacketTell(section);},major,minor),clearZones:()=>client.clearMetaZoneRecords(),checksum:(value)=>client.nsInfoGlobals().setServerValue(local.state().phase[0x44/4]|0,value),server:(row)=>client.nsInfoGlobals().upsertServer(row,true),saveServers:()=>saveClientRootServerList(client,host)});
}
// observer와 canonical F는 Session 대여 전에 설치하고 수신 sender/nullable 연결/phase/known을 앞에서 검사하지 않는다.
export function installClientRootReplyReceiver(client,host,dispatch) {
    const storage=client.surfaceStorage();dispatch.observePacket(0x0f,(packet,sending)=>{if(sending&&packet.length>=22&&packet.length===(packet[2]|packet[3]<<8)&&isCompact1071RootLoginReply(packet))return;observeRootLoginReply(packet,sending,(expression,line)=>storage.assertDisplay(expression,'\\Ns\\O\\_p_packets.cpp',line));}); // 이미 받은 완성 compact의 지연 observer1이47BYTE 길이로 바꾸는 CPP 통합 오류만 막는다.
    dispatch.version(0x0f,1,0);dispatch.requireLength(0x0f,0xffff);dispatch.registerCanonicalDirect(0x0f,0x004b4250,(_sender,_connection,packet)=>receiveClientRootReply(client,host,packet));
}
