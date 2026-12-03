// 같은 실제 Transport/Node/소켓을 R NetworkPump에 연결한다. 근거: cpppj/src/root/TransceiverTransport.cpp의 Pump.
import {pumpRootNetwork} from './network-pump.js';
import {closeRootPending} from './connection-lifecycle.js';
import {RootTransceiverCallGuard,needRootTransceiver as need} from './transceiver-internals.js';

// 한 번의 실제 select/수신/flush가 끝날 때까지 owner의 재진입/최종 수거를 막는다. upper는 값 복사로 보존한다.
export async function pumpRootTransceiver(owner,waitSeconds,upper,select) {
    if(owner._pumping)throw new Error('R 메인 통신 순회 재진입');const guard=new RootTransceiverCallGuard(owner);owner._pumping=true;
    try{
        const hooks={...upper,clock:owner._hooks.captureNow,lastReceived:(token)=>owner._get(token).connection.received,noMainTimeout:(token)=>owner._get(token).noMainTimeout,
            socketFlags:(token)=>owner._get(token).socket.flags(),socket:(token)=>owner._get(token).socket.handle(),socketStatus:(token)=>owner._get(token).socket.status(),
            describe:(token)=>need(owner._hooks.formatAddress)(owner._get(token).connection.address),log:owner._hooks.log,assertion:owner._hooks.assertion,exit:owner._hooks.exit,
            terminate:(token)=>owner.terminate(token),closePending:(id)=>closeRootPending(owner._connections,id,owner.lifecycle()),select:(highest,sets,wait)=>need(select)(highest,sets,wait),
            receive:(token,dispatch)=>owner.receiveOne(token,dispatch!==0),flush:(token)=>owner.flush(token)};
        return await pumpRootNetwork(owner._connections,owner._network,waitSeconds,hooks);
    }finally{owner._pumping=false;guard.release();}
}
