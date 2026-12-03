// R listener 수락·부분 헤더/본문·현재 observer/분배를 같은 고정 Node에서 실행한다. 근거: cpppj/src/root/TransceiverReceive.cpp.
import {RootTransceiverCallGuard,rootPacketLength,writeRootPacketHeader,needRootTransceiver as need} from './transceiver-internals.js';
import {registerRootPending} from './connection-lifecycle.js';
import {dispatchRootPacketFrame} from './packet-dispatch-async.js';

// 원문의 NULL 반환과 실제 빈 span을 함께 표현한다. 부모가 정상 패킷으로 처리하면 안 된다.
function stopped() { return{kind:'stopped',bytes:new Uint8Array()}; }
// 아직 완성되지 않은 입력과 길이0 공유 sentinel을 구별하는 반환이다.
function sentinel() { return{kind:'sentinel',bytes:new Uint8Array()}; }
// 선택된 제어 통지를 await하고 같은 Node의 수명은 외곽 guard가 유지한다.
export async function emitRootTransceiverControl(owner,node,type,dispatch=true) {
    if(!dispatch)return;const handlers=owner.packetHandlers();if(!handlers.registration(type).receive||(type===2&&(node.connection.flags&0x10)))return;
    if(type===2)node.connection.flags=(node.connection.flags|0x10)>>>0;writeRootPacketHeader(node.input,type,4);await dispatchRootPacketFrame(handlers,node.connection,node.input.subarray(0,4),owner._dispatchHooks());
}

// 현재 signed pendingCount<31 동안 실제 수락/Adopt/음수 sender 공개를 반복한다.
async function accept(owner,node,adopt) {
    // count는 각 실제 수락/등록 callback 뒤 현재 값을 다시 읽는다.
    while((owner._connections.pendingCount|0)<31){
        const current=node.socket.accept();if(current.result<0){need(owner._hooks.log)(0,'listening socket shutdown\n');return;}if(!current.result)return;
        let token;
        try{token=await need(adopt)(current.device,0,node.acceptedCapacity);}catch(error){current.device.close();throw error;}
        registerRootPending(owner._connections,token,owner.lifecycle());
    }
}

// 실제 Node/input을 다음 owner 변경 호출 전까지 빌린다. false는 observer까지 실행하고 실제 분배만 생략한다.
export async function receiveRootTransceiver(owner,token,dispatch=true,adopt) {
    const guard=new RootTransceiverCallGuard(owner);
    try{
        const node=owner._get(token);if(node.listener){await accept(owner,node,adopt);return stopped();}
        if(node.connection.delayed)throw new Error('R 지연 호출 큐 실제 장치 미연결');
        if(node.connection.flags&0x40){await owner._destroy(node);node.retired=true;return stopped();}
        if(node.connection.flags&1){await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}
        if((node.connection.flags&0x20)&&(node.socket.flags()&0x418)){
            const status=node.socket.status();if(status<0){await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}
            if(status){node.connection.flags=(node.connection.flags&~0x20)>>>0;await emitRootTransceiverControl(owner,node,1,dispatch);if(node.retired||node.destroyed)return stopped();if(node.socket.flags()&0x418)node.connection.address=node.socket.queryPeerAddress();}
        }
        if(!(node.socket.flags()&0x418)){
            const received=node.socket.receiveDatagram(node.input,node.connection.address);node.received=received>>>0;if(received<0){await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}
        }else if(node.received<4){
            const received=node.socket.receive(node.input.subarray(node.received,4));if(received<0){await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}node.received=(node.received+received)>>>0;
        }
        if(node.received<4)return sentinel();
        const type=node.input[1],expected=rootPacketLength(node.input);
        if(!expected||node.bufferSize<=expected||expected<4||expected>node.input.length){need(owner._hooks.log)(0,'packet overflow from R transceiver\n');await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}
        if(!(node.socket.flags()&0x418)){
            if((node.socket.flags()&0x220)&&expected!==node.received){need(owner._hooks.log)(0,'udp packet size underflow\n');await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}
        }else{
            if(node.received>expected){await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}const received=node.socket.receive(node.input.subarray(node.received,expected));if(received<0){await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}node.received=(node.received+received)>>>0;
            if(node.received<expected)return sentinel();if(node.received>expected){await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}
        }
        node.received=0;let packet=node.input.subarray(0,expected);if(type===0x7f||type===0x80)return sentinel();const handlers=owner.packetHandlers();
        if(!handlers.validate(packet)){
            const failure=!type||type>137?'type':type>=10&&!handlers.registration(type).receive?'handler':'length';need(owner._hooks.log)(0,'Packet of type '+type+' failed '+failure+' validation\n');return sentinel();
        }
        if(type!==4)handlers.registration(type).notifyObserver(packet,0);if(node.retired||node.destroyed)return stopped();const currentLength=rootPacketLength(node.input);
        if(currentLength<4||currentLength>node.input.length){await emitRootTransceiverControl(owner,node,2,dispatch);return stopped();}packet=node.input.subarray(0,currentLength);
        if(dispatch&&!await dispatchRootPacketFrame(handlers,node.connection,packet,owner._dispatchHooks()))return stopped();return{kind:'packet',bytes:packet};
    }finally{guard.release();}
}
