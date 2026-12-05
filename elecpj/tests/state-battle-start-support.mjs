// CPP의 명시 입력/외부 효과를 실제 JS 등록표/소유 복제 장부와 같은 현재 State에 재생한다.
import {observeBattleStartZone,receiveBattleStartZone,receiveBattleStartPeer} from '../src/network/raw-state-battle-start.js';
import {RawPacketCopies} from '../../webpj/www/core/raw-packet-copy.js';
import {RawPacketDispatch} from '../../webpj/www/core/raw-packet-dispatch.js';
import {PacketRegistrationTable} from '../../webpj/www/core/packet-registration-table.js';
// 원시 hex는 새 소유 BYTE로 읽고 다른 기대 상태를 계산하지 않는다.
const bytes=(hex)=>Uint8Array.from(Buffer.from(hex,'hex'));
// 현재 DWORD를 외부 효과의 지정 위치에만 쓴다.
function put(storage,at,value){new DataView(storage.buffer,storage.byteOffset,storage.byteLength).setUint32(at,value,true);}
// 같은 실제 상태/패킷/장부와 선택한 공개 함수의 전체 결과만 반환한다.
export function replayStateBattleStart(row,makeBytes=bytes,signed=false){
    const input=row.input,tape=makeBytes(input.state),storage=makeBytes(input.packet),packet=row.nullPacket?null:storage.subarray(0,row.length),values={checking:input.checking,zonePending:input.zonePending,gamePort:input.gamePort,subscriber:input.subscriber,recordRequested:input.recordRequested},state={},globals={state},events=[],records=[],copies=new RawPacketCopies(),issued=[],table=new PacketRegistrationTable(),actor={id:row.id},lease=table.bindSession(actor);
    for(const [index,name] of ['old','phase','immediate','current','next'].entries())state[name]=new (signed?Int32Array:Uint32Array)(tape.buffer,tape.byteOffset+index*144,36); // 실제 다섯144BYTE 뷰를 같은 저장소에 연결한다.
    for(const key of Object.keys(values))Object.defineProperty(globals,key,{get:()=>values[key],set:(value)=>{values[key]=value>>>0;}}); // CPP의 현재 unsigned 참조와 같은 저장 폭이다.
    for(let index=0;index<row.prefill;index++)issued.push(copies.adopt(Uint8Array.of(index+1,0xa5,0))); // 같은 실제 소유 할당으로 첫1 상수를 사용하지 않는다.
    const unused=()=>{throw new Error('미선택 분배 장치');},dispatch=new RawPacketDispatch({now:unused,record:unused,terminate:unused,close:unused,release:unused},table),event=(kind,value='')=>{events.push(kind+value);if(row.throwAt===kind)throw new Error('hook:'+kind);},address=(text)=>{storage.set(Buffer.from(text),8);storage[8+text.length]=0;},hooks={}; // 선택되지 않은 시계/IO는 호출되면 실패한다.
    hooks.assertion=(expression,file,line)=>{event('assert',':'+expression+':'+file+':'+line);if((row.mode&1)&&line===0x48f)storage[14]=2;if((row.mode&2)&&line!==0x48f){state.phase[0]=33;values.gamePort=7010;values.subscriber=0x1234;values.recordRequested=1;state.next[23]=0xa1b2c3d4;put(storage,row.operation==='zone'?10:4,0x12345678);}};
    hooks.duplicate=(packet)=>{event('duplicate',':'+(state.next[0]>>>0)+':'+(state.next[31]>>>0));const token=copies.duplicate(packet,dispatch);if(token)issued.push(token);event('copied',':'+token);if(row.throwAt==='duplicateAfter')throw new Error('hook:duplicateAfter');if(row.mode&4){values.zonePending=0xffffffff;values.gamePort=7777;values.subscriber=0xabcd;values.recordRequested=0x100;put(storage,10,0x0badf00d);}return token;};
    hooks.openRecord=(name)=>{event('record',':'+name);records.push(name);if(row.mode&8){address('ipx,1');values.gamePort=65535;hooks.run=()=>{event('runReplacement',':'+(state.current[0]>>>0)+':'+(state.current[31]>>>0));state.next[0]=24;};}};
    hooks.disconnect=(sender)=>event('disconnect'+sender);
    hooks.run=()=>{event('run',':'+(state.current[0]>>>0)+':'+(state.current[31]>>>0));if(row.mode&16){state.current[0]=8;state.next[0]=9;values.zonePending=17;}};
    const names={assert:'assertion',duplicate:'duplicate',record:'openRecord',run:'run'};if(row.missing==='all')for(const name of Object.keys(hooks))hooks[name]=null;else if(row.missing)hooks[names[row.missing]]=null; // 미선택 장치는 정상값을 대신 반환하지 않는다.
    dispatch.observePacket(0x1a,(packet,sending)=>{event('observer',':'+sending+':'+(table.connectionCallbackActive()?1:0));observeBattleStartZone(packet,sending,hooks);});
    const selected=()=>{if(row.operation==='observe')observeBattleStartZone(packet,row.sending,hooks);else if(row.operation==='zone')receiveBattleStartZone(packet,globals,hooks);else receiveBattleStartPeer(packet,globals,input.server,hooks);}; // CPP와 같은 명시 공개 진입점을 선택한다.
    let error='none';try{selected();if(row.mode&32)selected();}catch(failure){error=failure instanceof RangeError?'range':failure instanceof TypeError?'type':failure.message.startsWith('hook:')?failure.message:'logic';}
    const result={state:Buffer.from(tape).toString('hex'),packet:Buffer.from(storage).toString('hex'),...values,server:input.server,callbackActive:table.connectionCallbackActive(),leaseActive:lease.active,copies:issued.map((token)=>({token,bytes:Buffer.from(copies.acquire(token)).toString('hex')})),records};
    if(actor.id!==row.id)throw new Error('실제 등록 대여 owner 교체');lease.detach();return{result,error,events}; // 관측이 끝날 때까지 같은 실제 owner를 강하게 보유한 뒤 자기 등록만 반납한다.
}
