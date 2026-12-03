// R 진단 수신/역방향 TCP·실제 두 게임 시각과 로그를 현재 Root 제어 부모에 연결한다.
import {RootControl} from './root-control.js';
import {pendingRootTransceiver,closeRootPending,readRootTransceiver} from './connection-lifecycle.js';
import {readRootField as read,putRootField as put,writeRootChallengeHeader,supplyRootAllocationInput,needRootChallenge as need} from './challenge-detail.js';
import {formatRootRemotePrintf} from './remote-command-format.js';

// 원문 모드 진단→별도 시작 시각→실제 접속→별도 종료 시각→level39 로그 순서다.
export async function rootControlConnect(control,text,capacity=512) { if(!(control._state.modeFlags&0x13))control.assertion('smModeFlags & (smDIAG|smROOT)','c:\\ns\\r\\r.cpp',213);const started=control._clock.captureGame(),id=await control._transport.connectStream(text,control._addresses,capacity),finished=control._clock.captureGame(),message=formatRootRemotePrintf('Connection time (start to finish) = %f secs\n',finished-started);if(message.length>=128)throw new RangeError('R 연결 시각 로그의 호스트 버퍼 범위');need(control._log)(39,new TextDecoder().decode(message));return id; }
// 실제12BYTE 지역을 현재 allocator에서 빌리고 header/code만 쓴다. 뒤DWORD는 미작성이다.
function replyPacket(control,code) { const reply=new Uint8Array(12);supplyRootAllocationInput(reply,control._devices.allocate);writeRootChallengeHeader(reply,0x11,12);put(reply,4,code);return reply; }
// 종료/진단 모드 뒤 현재 pending을 빌리고 정상/예외 모두 현재 sender로 guard를 닫는다.
export async function rootReceiveDiagnostic(control,sender,packet) {
    control.checkExit();if(!(control._state.modeFlags&0x11))return;const isReply=read(packet,4)===2,reply=replyPacket(control,read(packet,4));let address=control._addresses.parse('0.0.0.0');
    if(!isReply){const current=pendingRootTransceiver(control._state,sender);
        // 현재 token 자체는 고정하되 guard 종료 때 같은 노드의 현재 sender를 다시 읽는다.
        const close=()=>{if(current)return closeRootPending(control._state,control._transport.connection(current).sender|0,control._transport.lifecycle());};
        try{address=control._transport.connection(current).address.slice();if(read(packet,8)&&(control._state.modeFlags&1)){const text='tcp,'+Array.from(address.subarray(4,8)).join('.')+':'+(read(packet,8)|0)+',cb';need(control._log)(29,'Diag: Calling back to '+text+'\n');if(!await control.connect(text,512))need(control._log)(9,'Diag: Callback failed.\n');}await control._transport.send(current,reply);await control._transport.flush(current);}finally{await close();}
    }
    const at=read(address,0,2)===6?12:2,port=(address[at]<<8)|address[at+1];need(control._log)(29,'Test conn. from '+String(control._addresses.format(address,true))+':'+port+' ('+(isReply?'udp':'tcp')+' code='+(read(packet,4)|0)+' port='+(read(packet,8)|0)+')\n');
}
// 요청12h는 원문처럼 exitRequested를 읽지 않고 diagRecv/현재 상위 노드 동일성만 검사한다.
export async function rootReceiveDiagnosticRequest(control,sender,connection) { if(!(control._state.modeFlags&1))return;const current=readRootTransceiver(control._state,sender,control._transport.lifecycle());if(current?control._transport.connection(current)!==connection:connection!==null)control.assertion('t == _t','c:\\ns\\r\\r.cpp',830);if(!current)return;const reply=replyPacket(control,1);await control._transport.send(current,reply);await control._transport.flush(current);need(control._log)(29,'Diag: Test connection 2 handled from '+String(control._addresses.format(control._transport.connection(current).address,true))+'\n'); }

// 실제 진단 본문만 최종 생성 시 고정한다. 미연결 선택을 빈 성공으로 바꾸지 않는다.
export const ROOT_CONTROL_DIAGNOSTIC_OPERATIONS=Object.freeze({connect:rootControlConnect,receiveDiagnostic:rootReceiveDiagnostic,receiveDiagnosticRequest:rootReceiveDiagnosticRequest});
// 최종 서버 owner는 인사/LAN과 진단을 같은 현재 표/장치로 한 번 조립한다.
export function createRootControl(state,transport,options,addresses,clock,log,devices={}) { return new RootControl(state,transport,options,addresses,clock,log,devices,ROOT_CONTROL_DIAGNOSTIC_OPERATIONS); }
