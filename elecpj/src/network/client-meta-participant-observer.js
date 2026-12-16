// 참가자 추가 20h 송신의 현재 이름 길이와 패킷 길이를 검사한다.
export function observeNativeMetaParticipantAdd(packet,sending,assertion){
 if(!sending)return;
 if(!(packet instanceof Uint8Array)||packet.length<=0x12)throw new RangeError('참가자 추가의 실제 이름 길이 물리 부족');
 if(packet[0x12]===0xff){if(typeof assertion!=='function')throw new Error('20h 이름 길이 실제 진단 미연결');assertion('nameLen != (unsigned char)-1',0x534);}
 // 진단 복귀 뒤 변경되었을 수 있는 현재 길이를 다시 읽는다.
 const length=packet[0x12]+0x35;packet[2]=length;packet[3]=length>>>8;
}

// 같은 전송 등록표에서 실제 표면 진단 장치를 이용한다.
export function installClientMetaParticipantObserver(client,dispatch){
 const storage=client.surfaceStorage();dispatch.observePacket(0x20,(packet,sending)=>observeNativeMetaParticipantAdd(packet,sending,(expression,line)=>storage.assertDisplay(expression,'\\Ns\\O\\_p_packets.cpp',line)));dispatch.version(0x20,1,0);dispatch.requireLength(0x20,0xffff);
}
