// 동결한 CPP 입력 한 행만 실제 JS wire/불변 경로에 재생하며 기대 결과를 계산하지 않는다.
import * as wire from '../src/network/lan-lobby-wire.js';
import {LanBattleRoutes} from '../src/network/lan-battle-routes.js';
// TSV의 원시 BYTE를 소유 사본으로 읽고 빈 필드는 원문의0BYTE span이다.
export const unhex=(value)=>Uint8Array.from(value==='-'?[]:Buffer.from(value,'hex'));
const hex=(bytes)=>bytes.length?Buffer.from(bytes).toString('hex'):'-'; // 결과/변경 입력의 전체 BYTE 표기다.
// 현재 fixture의 동일 입력을 실제 함수에 넘기며 host 오류 언어 대신 C++ 예외 종류에 대응한다.
export function replayLobbyWire(row){
    const [,op,input,first,second,third]=row,a=Number(first),b=Number(second),c=Number(third);let outcome='ok',result='-',data=new Uint8Array(0);
    try{
        if(op==='Routes'){const entries=input==='-'?[]:input.split(';').filter(Boolean).map((entry)=>entry.split(':').map(Number)),routes=new LanBattleRoutes(entries);result=routes.entries().map((entry)=>entry.subscriber+':'+entry.port+';').join('')+'|'+(routes.find(a)??'null')+'|'+routes.resolve(a,b);}
        else{const fields=input.split('|');data=unhex(fields[0]);if(op==='Envelope')result=hex(wire.encodeLobbyEnvelope(a,b,data));else if(op==='Read')result=String(wire.readLobbyWord(data,a,b));else if(op==='Put')wire.putLobbyWord(data,a,c,b);else if(op==='Text')result=hex(Buffer.from(wire.readLobbyText(data,a,b),'latin1'));else if(op==='Name')wire.validateLobbyName(Buffer.from(data).toString('latin1'));else if(op==='Ports')wire.validateLobbyPorts(a,b);else if(op==='Copy')wire.copyLobbyText(data,a,b,Buffer.from(unhex(fields[1])).toString('latin1'));else if(op==='Peer')result=hex(Buffer.from(wire.lobbyPeerText(data,b),'latin1'));else if(op==='Advertised')result=String(wire.lobbyAdvertisedPort(Buffer.from(data).toString('latin1')));else throw new Error('wire 관측 op 미등록');}
    }catch(error){if(error instanceof RangeError)outcome='range';else if(error instanceof TypeError)outcome='type';else throw error;}
    return [outcome,result,hex(data)];
}
