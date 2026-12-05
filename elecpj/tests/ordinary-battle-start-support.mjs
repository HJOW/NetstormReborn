// CPP가 출력한 명시 입력/외부 효과만 재생하며 일반 시작의 기대 결과를 JS로 계산하지 않는다.
import {RawOrdinaryBattleStart} from '../src/network/raw-ordinary-battle-start.js';
// 원시 BYTE와 double 비트를 변환하며 출력값을 문자열 반올림하지 않는다.
const bytes=(hex)=>Uint8Array.from(Buffer.from(hex,'hex'));
// 같은 실제 double 저장 비트를 기록한다.
function bits(value){const data=new Uint8Array(8);new DataView(data.buffer).setFloat64(0,value,true);return Buffer.from(data).toString('hex');}
// CPP가 저장한 현재 double 비트를 읽는다.
function double(hex){const value=bytes(hex);return new DataView(value.buffer,value.byteOffset,value.byteLength).getFloat64(0,true);}
// 지정 Player DWORD만 외부 효과로 변경한다. 제품 본문을 대신 수행하지 않는다.
function put(players,at,value){new DataView(players.buffer,players.byteOffset,players.byteLength).setUint32(at,value,true);}
// 전체 현재 BYTE/전역과 실제 호출 순서를 같은 CPP 출력 모양으로 반환한다.
export function replayOrdinaryBattleStart(row,makeBytes=bytes){
    const input=row.input,players=makeBytes(input.players),options=makeBytes(input.options),cores=makeBytes(input.cores),targets=bytes(row.targets),state={server:input.server,battle:input.battle,templateOwner:input.templateOwner,battleOwner:input.battleOwner,spellCount:input.spellCount,spellDeadline:double(input.deadline)},globals={players:players.subarray(0,row.playerSize),options:options.subarray(0,row.optionSize)},events=[];let calls=0;
    for(const key of Object.keys(state))Object.defineProperty(globals,key,{get:()=>state[key],set:(value)=>{state[key]=value;}}); // CPP의 참조 전역은 생성 뒤 외부 효과와 같은 칸을 유지한다.
    const event=(kind,value='')=>{events.push(kind+value);if(row.throwAt===kind)throw new Error('hook:'+kind);},hooks={}; // 실제 선택 장치의 진입/오류만 기록한다.
    hooks.core=()=>{const call=++calls,index=targets[Math.min(call-1,7)];event('core',':'+index);if((row.mode&64)&&call===1)hooks.writeCore=null;return cores.subarray(index*8,index*8+(row.badCoreCall===call?1:8));};
    hooks.writeCore=(owner)=>{event('writeCore',':'+owner);if(row.mode&1)state.templateOwner=3;if(row.mode&32){globals.players=new Uint8Array(1620);globals.options=new Uint8Array(87);}};
    hooks.touchFort=(owner)=>{event('touchFort',':'+owner);if(row.mode&1)state.battleOwner=4;};
    hooks.status=(kind,owner,value)=>{event('status',':'+kind+':'+owner+':'+value);if(row.mode&1){state.server=true;options[8]=1;}};
    hooks.broadcastPlayer=(owner)=>{event('broadcast',':'+owner);if((row.mode&2)&&owner===1){put(players,360+0x2c,0);options[8]=1;state.server=false;}};
    hooks.log=(kind,text)=>{event('log',':'+kind+':'+text);if(row.mode&4){state.battle=false;state.spellCount=999;}};
    hooks.gameSeconds=()=>{event('game');if(row.mode&4)state.spellCount=777;return 17.25;};
    hooks.queueAlliance=(packed)=>{event('alliance',':'+packed);if(row.mode&8){put(players,360+0x50,0);options[0x46+3]=99;}if(row.mode&16){const owner=packed>>>16,target=packed&65535;put(players,owner*180+0x54,1<<target);}};
    const names={core:'core',touchFort:'touchFort',broadcast:'broadcastPlayer',log:'log',alliance:'queueAlliance',game:'gameSeconds'};if(row.missing)hooks[names[row.missing]]=null;
    let error='none';try{const ordinary=new RawOrdinaryBattleStart(globals,hooks);ordinary.run();if(row.mode&128)ordinary.run();}catch(failure){error=failure instanceof TypeError?'type':failure instanceof RangeError?'range':failure.message.startsWith('hook:')?failure.message:'logic';}
    const {spellDeadline,...values}=state,result={players:Buffer.from(players).toString('hex'),options:Buffer.from(options).toString('hex'),cores:Buffer.from(cores).toString('hex'),...values,deadline:bits(spellDeadline)};return{result,error,events};
}
