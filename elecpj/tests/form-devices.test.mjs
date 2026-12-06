// 공개 CPP Form 장치/약한 대여 등록과 같은 현재 Content 전역을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {FrameCodeTable} from '../../webpj/www/assets/terrain-tiles.js';
import {RawSurfaceStorage} from '../../webpj/www/core/raw-surface-storage.js';
// 원문 BYTE/출처를 고정하고 새 관측도 같은 방식으로 검증한다.
const file=process.env.NETSTORM_FORM_DEVICES_ORACLE||new URL('./fixtures/form-devices-cpp-20261206.tsv',import.meta.url),bytes=fs.readFileSync(file),metadata=JSON.parse(fs.readFileSync(process.env.NETSTORM_FORM_DEVICES_METADATA||new URL(file.href+'.json'),'utf8')),rows=bytes.toString('utf8').trimEnd().split('\n').map(line=>line.split('\t')),decode=value=>value==='-'?'':Buffer.from(value,'hex').toString('utf8'),hex=value=>value?Buffer.from(value).toString('hex'):'-';
// 첫 예외만 기록하며 실제 상태를 복구하거나 성공으로 바꾸지 않는다.
const capture=work=>{try{work();return '';}catch(cause){return cause.message;}};
//188개 실제 물리 표이며 World/Session은 설치하지 않는다.
function storage(){const types=Array.from({length:188},()=>({}));return new RawSurfaceStorage(types,types.map(()=>new FrameCodeTable([])),types.map(()=>({frameCount:0})));}
// 등록 중 전송 선택은 실패해야 한다.
function native(owner){owner.bindTransmissionDevices({broadcast:()=>{throw new Error('unexpected transport');},connected:()=>{throw new Error('unexpected connected');},send:()=>{throw new Error('unexpected send');}});}
// 같은 현재 상태의 공개 뷰를 CPP와 같은 순서로 읽는다.
function snapshot(owner){const state=owner.contentState;let cursor=0;const error=capture(()=>{cursor=state.readCursor();});return [hex(error),cursor,state.readLocalOwner(),Number(state.readBoss()),state.readNuggetType(),state.notice,owner.contentType].join(',');}

test('CPP 네 Form 약한 통지 등록은 최초·동일/중복·명시 반납·누락과 비선택 pin/통지를 보존한다',()=>{
 assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(rows.length,metadata.rows);
 for(const [,kind,mode,first,second,third,effects,borrowed] of rows.filter(row=>row[0]==='runtime')){ // 같은 장치 입력을 네 공개 등록 API에 공급한다.
  const owner=storage();if(mode!=='noNative')native(owner);let trace='',runtime={notice:()=>{trace+='notice;';throw new Error('unexpected notice');},pin:()=>{trace+='pin;';throw new Error('unexpected pin');}},use,issued;
  const bind=value=>{const method={depend:'bindDependRuntime',gump:'bindGumpRuntime',gumpUi:'bindGumpUiRuntime',content:'bindContentRuntime'}[kind];issued=owner[method](value);};
  try{if(mode==='null')runtime=null;if(mode==='noNotice')runtime.notice=null;if(mode==='noPin')runtime.pin=null;if(mode==='borrowed')use=owner.acquirePrepared();const before=capture(()=>bind(runtime));let again='',retry='';
   if(['repeat','same','expired'].includes(mode)){if(mode==='expired'){runtime=null;issued.release();}const next=mode==='same'?runtime:{notice:()=>{trace+='notice2;';},pin:()=>{trace+='pin2;';return null;}};again=capture(()=>bind(next));runtime=next;}
   if(['null','noNotice','noPin'].includes(mode)){runtime??={};runtime.notice=()=>{trace+='notice3;';};runtime.pin=()=>{trace+='pin3;';return null;};retry=capture(()=>bind(runtime));}use?.release();assert.deepEqual([before,again,retry,trace,Number(owner.borrowed)],[decode(first),decode(second),decode(third),decode(effects),Number(borrowed)],kind+'/'+mode);
  }finally{use?.release();issued?.release();owner.dispose();}
 }
});

test('CPP Content 최초 장치는 누락·선행 공통 해제·대여·값 복사와 현재 DWORD/권한 alias를 보존한다',()=>{
 for(const [,mode,before,first,retry,one,two,identity,effects,borrowed] of rows.filter(row=>row[0]==='content')){ // 현재 owner와 장기 상태를 각 사례에서 독립 생성한다.
  const owner=storage();if(mode!=='noNative')native(owner);const initial=snapshot(owner);let trace='',use;const cursor={value:0x12345678},localOwner={value:3},contentType={value:6},canonical={cursor,localOwner,contentType,effects:{cancelCursor:()=>{trace+='cancel;';throw new Error('unexpected cancel');},localNotice:()=>{trace+='local;';throw new Error('unexpected local');},remoteNotice:()=>{trace+='remote;';throw new Error('unexpected remote');},sound:()=>{trace+='sound;';throw new Error('unexpected sound');}}},devices={...canonical,effects:{...canonical.effects}};
  try{if(mode==='borrowed')use=owner.acquirePrepared();if(mode==='containedFirst')void owner.containedUnpop;if(mode==='stateFirst')void owner.contentState;if(mode==='processesFirst')void owner.processes;if(mode==='noCursor'||mode==='retry')devices.cursor=null;if(mode==='noLocal')devices.localOwner=null;if(mode==='noType')devices.contentType=null;if(mode==='noCancel')devices.effects.cancelCursor=null;if(mode==='noLocalNotice')devices.effects.localNotice=null;if(mode==='noRemote')devices.effects.remoteNotice=null;if(mode==='noSound')devices.effects.sound=null;const bound=capture(()=>{owner.bindContentDevices(devices);if(mode==='repeat')owner.bindContentDevices(devices);}),retried=mode==='retry'?capture(()=>owner.bindContentDevices(canonical)):'';if(mode==='copy'){devices.cursor=devices.localOwner=devices.contentType=null;devices.effects={};}const firstState=snapshot(owner),state=owner.contentState;cursor.value=0xf123abcd;localOwner.value=0x80000003;contentType.value=0x80000006;owner.authority.boss=false;owner.gameAux.nuggetType=0x8000009a;state.notice=0xf0001234;owner.containedType=42;if(mode==='preparedReturn')owner.acquirePrepared().release();if(mode==='generalReturn')owner.acquire().release();const secondState=snapshot(owner);use?.release();assert.deepEqual([initial,bound,retried,firstState,secondState,Number(state===owner.contentState),trace,Number(owner.borrowed)],[before,decode(first),decode(retry),one,two,Number(identity),decode(effects),Number(borrowed)],mode);
  }finally{use?.release();owner.dispose();}
 }
});
