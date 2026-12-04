// CPP와 같은 독립 입력만 구성하며 기대 기록/쓰기 순서는 제품이 결정한다.
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ChunkMap} from '../../webpj/www/assets/territory.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {prepareNativeFortDescend} from '../src/network/native-fort-preparation.js';
// 비정렬 입력 DWORD만 작성한다.
function put(bytes,at,value) { new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true); }
// trace용 빈 문자열과 실제 UTF-8 바이트를 구별한다.
function hex(text) { return text?Buffer.from(text).toString('hex'):'-'; }
// 실제 Template manager에 서로 다른 두 owner의 원래 Territory를 설치한다.
function install(templates,slot,shortInput) { const records=Uint8Array.from({length:shortInput?119:120},(_,index)=>((slot===1?0x80:0x40)+index)&255),sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('Territory')]=records;templates.install(slot,{sections,territory:records},slot===1?'first.fort':'second.fort'); }
// 같은23입력의 실제 Template/ChunkMap·현재 Client 전역과 진단만 준비한다.
export function nativeFortPreparationCase(name) {
    const game=new ClientGameplayGlobals(),local=new ClientLocalStateGlobals(),templates=new CampaignTemplateStorage(),storage={ownerMode:{fort:true},chunks:new ChunkMap(3,2),islands:{records:new Uint8Array(3204).fill(0xa5)}};
    install(templates,1,name==='read-short');install(templates,2,false);game.player.templateOwner=1;game.player.battleOwner=1;local.battleTerritory().value=0x12345678;put(storage.islands.records,0,3);
    for(let island=0;island<3;island++){const at=4+island*32;put(storage.islands.records,at+4,island?1:0);put(storage.islands.records,at+8,island===1?0:2);storage.islands.records[at+12]=0;storage.islands.records[at+13]=1;} // 중립/적 소유와 첫 존재 일치를 구별한다.
    for(let index=0;index<6;index++){const chunk=storage.chunks.at(index%3,Math.floor(index/3));chunk.island=index%3===0?1:index===2?127:2;for(let byte=0;byte<6;byte++)chunk.record[byte]=20+index*6+byte;} // 선택 섬 밖 기록도 서로 다른 입력이다.
    let trace='',warning='',failed=false,result=null,refreshes=0;
    // CPP 진단과 같은 시점의 로그/파일/줄을 관측하고 현재 외곽 입력만 바꾼다.
    storage.assertDisplay=(expression,file,line)=>{trace+='A'+expression+':'+file+':'+line+':'+hex(warning)+';';if(name==='assert-failure')throw new Error('선택 진단 실패');if(name==='assert-owner'&&line===0x91b)game.player.templateOwner=2;if(name==='read-end-switch'&&line===0x2e)game.player.templateOwner=2;if(name==='mode-fix'&&line===0xb7)storage.chunks.mode=1;if(name==='write-manager-zero'&&line===0x139)game.player.templateOwner=0;};
    const client={gameplayGlobals:()=>game,localStateGlobals:()=>local,surfaceStorage:()=>storage,writeDiagnosticLog:(_level,text)=>{warning=text;}},controls={refreshProduction:()=>{refreshes++;}}; // 현재 owner와 실제 공유 물리만 빌리는 외곽 장치다.
    const territory=name==='last'?19:name==='negative'?-1:name==='twenty'?20:name==='invalid'?127:0;
    if(name==='last')storage.islands.records[4+32+12]=19;
    if(name==='read-only')put(templates.headers(),28,1);
    if(['not-fort','assert-failure','assert-owner'].includes(name))storage.ownerMode.fort=false;
    if(name==='owner-nine')game.player.templateOwner=9;
    if(name==='manager-zero')put(templates.headers(),20,0);
    if(name==='read-end'||name==='read-end-switch')templates.territory(1).end=1;
    if(name==='no-island'||name==='write-manager-zero')put(storage.islands.records,0,0);
    if(name==='negative-count')put(storage.islands.records,0,0xffffffff);
    if(name==='large-count'){put(storage.islands.records,0,101);storage.islands.records[4+32+12]=1;storage.islands.records[4+64+12]=1;}
    if(name==='mode-zero'||name==='mode-fix')storage.chunks.mode=0;
    // 마지막 동기 snapshot 호출만 관측하고 실제 전체 저장을 합성하지 않는다.
    const snapshot=name==='snapshot-missing'?undefined:(slot)=>{trace+='S'+slot+':'+hex(warning)+';';if(name==='snapshot-failure')throw new Error('선택 snapshot 실패');if(name==='snapshot-owner')game.player.templateOwner=2;};
    try{result=prepareNativeFortDescend(client,templates,controls,territory,snapshot);}catch{failed=true;}
    return{game,local,templates,storage,trace,warning,failed,result,refreshes};
}
