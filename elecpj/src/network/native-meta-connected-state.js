// 메타 접속 뒤 State29~33의 현재 CS와 연결 인계 본문이다.
import {findMetaBattleMaster} from './native-meta-master.js';
import {resetChallengeState} from './raw-challenge-state.js';
import {CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS} from './raw-challenge-state.js';
// 선택한 하위 장치만 실제 위치에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('State28~33의 실제 장치 미연결:'+name);return h[name];}
// 원본 비정렬 필드의 실제 폭만 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 상태의 실제 CS 필드 부족');let value=0;/* 낮은 바이트부터 지정 폭을 조립한다. */for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 선택한 진입 CS의 참가자 물리를 빌린다.
function participant(cs,index){if(index>=CHALLENGE_PARTICIPANTS)throw new RangeError('메타 상태의 실제 참가자40칸 범위');const at=CHALLENGE_PARTICIPANT_OFFSET+index*CHALLENGE_PARTICIPANT_BYTES;if(at>cs.length||CHALLENGE_PARTICIPANT_BYTES>cs.length-at)throw new RangeError('메타 상태의 실제 참가자 물리 부족');return cs.subarray(at,at+CHALLENGE_PARTICIPANT_BYTES);}
// 네 캐시 뒤에 현재 통지값을 같은 순서로 지운다.
function invalidate(g){g.cache.index=0xffffffff;g.cache.value=0xffffffff;g.cache.battle=0xffffffff;g.cache.slot=0xffffffff;g.notified=0;}
// 원문 UTF-8 char 버퍼의 %s·%%·폭·정밀도를 바이트 단위로 채운다.
function loginText(pattern,reason){
 const encoder=new TextEncoder(),decoder=new TextDecoder('utf-8',{fatal:true}),source=String(pattern).split('\0',1)[0],value=encoder.encode(String(reason).split('\0',1)[0]),chunks=[];let literal='',argument=false,size=0;
 const append=bytes=>{size+=bytes.length;if(size>=256)throw new RangeError('메타 로그인 거부 문구의 원문256BYTE 물리 초과');chunks.push(bytes);};
 const flush=()=>{if(literal){append(encoder.encode(literal));literal='';}};
 for(let index=0;index<source.length;index++){ // 텍스트는 UTF-8로 모으고 변환 인자 폭과 정밀도는 바이트로 센다.
  if(source[index]!=='%'){literal+=source[index];continue;}if(source[index+1]==='%'){literal+='%';index++;continue;}flush();
  const match=/^%(-?)(\d*)(?:\.(\d+))?s/u.exec(source.slice(index));if(!match||argument)throw new Error('메타 로그인 문구의 실제 서식 인자 부족');argument=true;const text=match[3]===undefined?value:value.subarray(0,Number(match[3])),width=Number(match[2]||0);if(width>255)throw new RangeError('메타 로그인 거부 문구의 원문256BYTE 물리 초과');const padding=new Uint8Array(Math.max(0,width-text.length)).fill(32);if(!match[1])append(padding);append(text);if(match[1])append(padding);index+=match[0].length-1;
 }
 flush();const result=new Uint8Array(size);let offset=0;/* 서식 조각을 작성 순서대로 복사한다. */for(const chunk of chunks){result.set(chunk,offset);offset+=chunk.length;}return decoder.decode(result); // 잘린 UTF-8을 다른 문자로 조용히 바꾸지 않는다.
}
// 각 실제 하위 효과를 원문 위치에서 yield하고 Promise의 완료 전에는 다음 쓰기를 하지 않는다.
function* connectedSteps(selected,g){
 selected>>>=0;if(selected<28||selected>33||g.state.current[0]!==selected)throw new Error('메타 State28~33의 실제 current 계약');
 switch(selected){
 case 28:{const code=g.state.current[0x38/4];if(code===1){resetChallengeState(g.challenge.bytes());yield{name:'request',args:[29]};g.zone=g.state.phase[0x34/4];yield{name:'resetCamera',args:[]};}
  else{const format=yield{name:'translate',args:['Challenge server login denied:%s']},unknown=yield{name:'translate',args:['Unknown error']},reasons=['Unspecified reason','Login successful','Initial info sent','Player already logged in','Name length is bad','The server is full'],signed=code|0,reason=yield{name:'translate',args:[signed>=0&&signed<reasons.length?reasons[signed]:unknown]},message=loginText(format,reason);yield{name:'progress',args:[message]};const section=({3:'CSLAlreadyHere',4:'CSLBadNameLen',5:'CSLServerFull',6:'CSLShutdown'})[code]??'CSLGenericFail';g.state.immediate[0x3c/4]=yield{name:'tell',args:[section]};yield{name:'request',args:[32]};yield{name:'resetCamera',args:[]};}break;}
 case 29:{yield{name:'closeProgress',args:[]};g.metadataMode=1;g.connected=1;yield{name:'display',args:[]};yield{name:'rootLogin',args:[11]};const port=g.gamePort;invalidate(g);yield{name:'listen',args:[port]};g.state.next[0]=33;break;}
 case 30:{const text=yield{name:'translate',args:['Communicating with Challenge Server.']};yield{name:'progress',args:[text]};g.connected=0;break;}
 case 31:g.connected=1;break;
 case 32:{const serial=yield{name:'modalSerial',args:[]};if(serial===null||serial===undefined||serial!==g.state.current[0x3c/4])yield{name:'request',args:[20]};else g.state.next[0]=32;break;}
 case 33:{
  const open=yield{name:'open',args:[11]};if(!open){const text=yield{name:'translate',args:['Challenge Server connection lost.']};yield{name:'progress',args:[text]};g.state.next[0]=3;break;}
  if(!g.player.playerKnown)break;const cs=g.challenge.bytes(),own=participant(cs,g.player.battleOwner>>>0),battle=read(own,0xa4);
  if(!battle){yield* closePeerSteps();invalidate(g);}else{
   const master=findMetaBattleMaster(g.challenge,g.player.battleOwner),value=master<0?0xffffffff:read(participant(cs,master>>>0),0xa8);
   if(g.cache.index!==(master>>>0)||g.cache.value!==value||g.cache.battle!==battle||g.cache.slot!==read(own,0xa8)){
    g.cache.index=master>>>0;g.cache.value=value;g.cache.battle=read(own,0xa4);g.cache.slot=read(own,0xa8);g.notified=0;yield* closePeerSteps();
    // master 부재(-1)에는 참가자 주소를 읽거나 접속하지 않고 다음 State33 갱신을 기다린다. cpppj CP1549의 11.01 의도적 차이와 같다(원본은 참가자 배열 앞을 읽을 수 있다).
    // 캐시/통지 갱신·연결 정리·다음33은 유지한다. (2026-12-24 E2993, EL-CP1549-1)
    if((master>>>0)===(g.player.battleOwner>>>0))yield{name:'notifyMaster',args:[]};else if(master>=0)yield* connectMasterSteps(g,master);
   }
   if((master>>>0)!==(g.player.battleOwner>>>0)&&master!==-1){const isOpen=yield{name:'open',args:[9]};if(!isOpen)yield* connectMasterSteps(g,master);const status=yield{name:'status',args:[9]};if((status|0)!==0&&!g.notified){g.notified=1;yield{name:'sendLogin',args:[]};g.state.next[0]=33;return 'Commit';}}
  }g.state.next[0]=33;break;
 }
 default:break;
 }return 'Commit';
}
// 원문은 pending 정리 뒤 1~9 연결을 순서대로 닫는다.
function* closePeerSteps(){yield{name:'closePending',args:[]};/* 연결 1부터 9까지 원문 순서로 닫는다. */for(let id=1;id<=9;id++)yield{name:'closeConnection',args:[id]};}
// 닫기 callback 뒤 현재 포트와 CS 주소를 읽는다.
function* connectMasterSteps(g,master){const port=g.gamePort,record=g.challenge.participant(master>>>0),address=record.subarray(0x1a0);yield{name:'connect',args:[9,address,port]};}
// 선택된 실제 하위만 도달한 위치에서 호출한다.
function invoke(h,step){return need(h,step.name)(...step.args);}
// 독립 동기 CPP 관측에는 Promise를 받아들이지 않는다.
export function runNativeMetaConnectedState(selected,g,h){const body=connectedSteps(selected,g);let step=body.next();/* 동기 효과를 순서대로 소비한다. */while(!step.done){const value=invoke(h,step.value);if(value&&typeof value.then==='function'){void Promise.resolve(value).catch(()=>{});throw new TypeError('동기 메타 상태에 비동기 장치');}step=body.next(value);}return step.value;}
// 실제 Promise만 기다리고 각 대기 뒤 현재 owner 계약을 다시 검사한다.
export async function runNativeMetaConnectedStateAsync(selected,g,h,assertCurrent){const body=connectedSteps(selected,g);let step=body.next();/* 각 실제 완료 뒤 다음 효과를 소비한다. */while(!step.done){let value=invoke(h,step.value);if(value&&typeof value.then==='function'){value=await value;if(typeof assertCurrent!=='function')throw new Error('비동기 메타 상태의 현재 수명 검사 미연결');const checked=assertCurrent();if(checked&&typeof checked.then==='function'){void Promise.resolve(checked).catch(()=>{});throw new TypeError('메타 연결 상태 소유권 검사는 동기여야 한다');}}step=body.next(value);}return step.value;}
