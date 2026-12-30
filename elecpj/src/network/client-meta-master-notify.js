// 현재 자기 CS에 master 플래그를 먼저 쓰고 같은 연결표의 1fh를 전송한다.
// 실제 참가자 DWORD만 낮은 바이트부터 읽고 쓴다.
function read(bytes,at){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 master 실제 DWORD 읽기 범위');return new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);}
// 참가자 버퍼의 범위를 검사해 DWORD를 쓴다.
function put(bytes,at,value){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 master 실제 DWORD 쓰기 범위');new DataView(bytes.buffer,bytes.byteOffset+at,4).setUint32(0,value>>>0,true);}
// 현재 owner 참가자 캡처→subscriber→flags 쓰기→동일 TCP11 송신 순서다.
export function notifyClientMetaMaster(client){
 const own=client.challengeGlobals().participant(client.gameplayGlobals().player.battleOwner),packet=Uint8Array.of(1,0x1f,12,0,0,0,0,0,0,0,0,0);put(packet,4,client.currentSubscriber());const flags=read(own,0x64)|0x2000;put(own,0x64,flags);put(packet,8,flags);
 const storage=client.surfaceStorage();client.connectionGlobals().sendMutableNative(11,packet,client.playerRecords().records(),(...args)=>storage.assertDisplay(...args));
}
