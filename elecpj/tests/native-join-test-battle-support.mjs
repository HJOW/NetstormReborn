// CPP 공개 Join의 명시 외곽 입력만 재현하며 같은 실제 장기 State/Subscriber/기록 owner를 사용한다.
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ClientSubscriberGlobals} from '../../webpj/www/core/client-subscriber-globals.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientPacketRecord} from '../src/network/client-packet-record.js';
import {joinNativeTestBattle} from '../src/network/native-join-test-battle.js';
// 실제 main의 사용자 파일 장치와 BYTE 출력만 준비한다.
const {ClientPacketRecordFiles}=createRequire(import.meta.url)('../main/client-packet-record.js'),hex=(bytes)=>Buffer.from(bytes).toString('hex');
// 자기 절대 임시 루트를 검사한 뒤에만 정리한다.
function removeRoot(root,parent){if(path.dirname(root)!==parent||!path.basename(root).startsWith('netstorm-native-join-'))throw new Error('Join 검사 임시 파일 경계 이탈');fs.rmSync(root,{recursive:true});}
// 공개 API의 실패 뒤에도720BYTE·현재 이름/주소·실제 빈 기록 파일을 그대로 관측한다.
export function nativeJoinTestBattleCase(id,name) {
    const parent=fs.realpathSync(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-native-join-')),files=new ClientPacketRecordFiles(root),local=new ClientLocalStateGlobals(),subscribers=new ClientSubscriberGlobals(),game=new ClientGameplayGlobals(subscribers),record=new ClientPacketRecord({wall:0,number:0},files);
    try {
        const state=local.state();let block=0;for(const words of local.blocks()){for(let word=0;word<words.length;word++)words[word]=(0xa0b0c000+id*1024+block*64+word)>>>0;block++;} // 실제 다섯 블록의 미작성 DWORD도 구별한다.
        state.phase[0]=33;state.current[0]=6;game.server().value=true;game.gameServerPort().value=0x12345678;subscribers.mySubscriber().value=0xfedcba98;
        let handle='zsimpson',address='tcp,127.0.0.1:6799,c';if(name==='greer')handle='jgreer';if(name==='demarest')handle='kdemarest';if(name==='bratton')handle='tbratton';if(name==='mixed')handle='ZsImPsOn';if(name==='denied')handle='visitor';if(name==='suffix')handle='zsimpsonx';if(name==='empty-name')handle='';if(name==='high-name')handle='\xe9simpson';
        if(name==='empty-address')address='';if(name==='last-address')address='A'.repeat(31);if(name==='long-address')address='B'.repeat(32);if(name==='unterminated')address='C'.repeat(64);
        subscribers.handle().set(Buffer.from(handle,'latin1'));local.testBattleAddress().set(Buffer.from(address));if(name==='denied-no-storage'){subscribers.handle().fill(0);subscribers.handle()[0]=120;}
        if(name==='pending')local.zonePending().value=1;if(name==='pending-high')local.zonePending().value=0x80000000;
        if(name==='header')Object.assign(game.gameAux().battleStartPeerHeader(),{message:0x97,protocol:0xff,length:3});if(name==='header-large')Object.assign(game.gameAux().battleStartPeerHeader(),{message:0x1b,protocol:0x81,length:65535});
        if(['record','record-pending','record-empty'].includes(name))record.requested=0x80000000;if(name==='record-pending')local.zonePending().value=1;if(name==='record-empty')local.testBattleAddress()[0]=0;
        let trace='',error='',failed=false,selected=0,warning='';const storage={checking:()=>0,assertDisplay:()=>{throw new Error('관측 밖 진단');}},client={localStateGlobals:()=>local,gameplayGlobals:()=>game,packetRecordOwner:()=>record,surfaceStorage:()=>{if(name==='denied-no-storage'||name==='allowed-no-storage')throw new Error('Client 실제 월드 물리 초기화 전 조회');return storage;},menu:()=>null,writeDiagnosticLog:(_level,text)=>{warning=text;}};
        try{joinNativeTestBattle(client,name==='missing-source'?undefined:()=>{selected++;trace+='select:'+state.current[0]+':'+state.current[31]+';';if(name==='source-mutates'){game.gameServerPort().value=7;state.next[0]=19;}if(name==='menu-missing'||name==='source-mutates')return{network:{},meta:null,device:null};throw new Error('observer Source stop');},{allocationBytes:(bytes)=>bytes.fill(0xa5)});}catch(caught){failed=true;error=caught instanceof RangeError?'range':caught.message;}
        const physical=Buffer.concat(local.blocks().map((words)=>Buffer.from(words.buffer,words.byteOffset,words.byteLength))),file=path.join(root,'Diagnostics','00000000.FEDCBA98.c.dat'),exists=fs.existsSync(file);
        return[['case',id,name,Number(failed),hex(Buffer.from(error)),hex(Buffer.from(trace)),selected],['state',hex(physical)],['globals',Number(game.server().value),local.zonePending().value,game.gameServerPort().value,subscribers.mySubscriber().value,record.requested],['handle',hex(subscribers.handle())],['address',hex(local.testBattleAddress())],['warning',hex(Buffer.from(warning))],['record',Number(exists),exists?hex(fs.readFileSync(file)):'']];
    }finally{record.close();files.dispose();removeRoot(root,parent);}
}
