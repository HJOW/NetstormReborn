// CPP의 FortDescend 준비와 실제 전체 저장에 같은 외곽 입력/현재값 변경만 설치한다.
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {ClientGumpRoot} from '../../webpj/www/ui/client-gump-root.js';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {prepareNativeFortDescendSnapshot} from '../src/network/native-fort-preparation.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {ClientCoreDataGlobals} from '../../webpj/www/core/client-core-data-globals.js';
import {ClientRandomGlobals} from '../../webpj/www/core/random.js';
import {RawFortBadgesGlobals} from '../../webpj/www/core/raw-fort-badges-globals.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {SquidPostPopState} from '../../webpj/www/core/squid-postpop-state.js';
import {ChunkMap} from '../../webpj/www/assets/territory.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {NativeFortSnapshotCall} from '../src/network/native-fort-snapshot.js';
// 실제 main의 보호 파일 장치를 검사에서만 가져온다.
const {EditorFiles}=createRequire(import.meta.url)('../main/editor-files.js');
// 물리 DWORD만 읽고 쓰며 빈 BYTE도 출력한다.
const put=(bytes,at,value)=>new DataView(bytes.buffer,bytes.byteOffset+at,4).setUint32(0,value,true);
const read=(bytes,at)=>new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);
const hex=(bytes)=>bytes.length?Buffer.from(bytes).toString('hex'):'-';
// 자기 절대 임시 경계와 접두를 확인한 뒤에만 이 사례가 만든 파일을 재귀 정리한다.
function removeRoot(root,parent){if(path.dirname(root)!==parent||!path.basename(root).startsWith('netstorm-descend-snapshot-'))throw new Error('검사 임시 파일 경계 이탈');fs.rmSync(root,{recursive:true});}
// 같은 실제 장기 owner로 전체 제품 저장을 실행하며 별도 성공 상태/본문을 합성하지 않는다.
export function nativeFortDescendSnapshotCase(name) {
    const parent=path.resolve(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-descend-snapshot-'));let gump;
    try {

    const game=new ClientGameplayGlobals(),players=new ClientPlayerRecords(),core=new ClientCoreDataGlobals(),random=new ClientRandomGlobals(),badges=new RawFortBadgesGlobals(),templates=new CampaignTemplateStorage(),options=new Uint8Array(87),restrictions=new Uint32Array(256);players.initialize(()=>{});game.player.templateOwner=1;game.player.battleOwner=1;game.player.playerKnown=0;game.fullDeck().value=1;core.players=players.records();
    const types=Array.from({length:256},(_value,index)=>({name:'T'+index,flags1:0,flags2:0,contentListFlags:0,containerListFlags:0,techBitIndex:-1})),frames=Array.from({length:256},()=>({codes:Array.from({length:160},()=>({side:65,variant:0,number:0,flags:0}))})),storage={types,frames,pool:new SidPool(),hash:new SquidHash(),chunks:new ChunkMap(3,2),islands:new Uint8Array(3204),postPopState:new SquidPostPopState(),ownerMode:{fort:true,battle:['battle','both','current-owner','current-mode','present-owner','core'].includes(name)},links:{mission:name==='mission'}};
    if(storage.ownerMode.battle&&name!=='both')storage.ownerMode.fort=false;if(['none','none-missing','present-none','none-owner9','present-owner9'].includes(name))storage.ownerMode.fort=storage.ownerMode.battle=false;if(['wrong-mode','mode-fix'].includes(name))storage.ownerMode.fort=false;if(['wrong-owner','owner-fix','diagnostic-throw'].includes(name))game.player.templateOwner=2;if(['none-owner9','present-owner9'].includes(name))game.player.templateOwner=9;if(name==='core'){core.select(game.player,0,1,1);game.world.missionPost=false;random.fortCoreSeed=0x12345678;}
    const records=badges.records();for(let index=0;index<28;index++){put(records,index*220,1000+index);put(records,index*220+216,0);}put(records,0,2);put(records,216,3); // 같은 첫 type2의 현재 수량만3이다.
    for(const slot of [1,2]){const sections=SECTION_NAMES.map((_section,index)=>Uint8Array.of(slot*16+index));sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28);sections[SECTION_NAMES.indexOf('State')][17]=Number(slot===2||name!=='names-off');sections[SECTION_NAMES.indexOf('Territory')]=new Uint8Array(120);templates.install(slot,{sections},slot===1?'one.fort':'two.fort');put(templates.headers(),slot*20+16,0);} // 두 manager의 모든 원문 입력을 독립 구성한다.
    if(['missing','present-missing','none-missing','missing-fix'].includes(name))templates.clear(1);if(name==='mine')put(templates.headers(),28,1);
    const local=new ClientLocalStateGlobals();local.battleTerritory().value=0x12345678;put(storage.islands,0,1);put(storage.islands,12,1); // 중립 섬0의 현재 Territory0과 존재 입력이다.
    for(let index=0;index<6;index++){const chunk=storage.chunks.at(index%3,Math.floor(index/3));chunk.island=index%3===0?0:127;for(let byte=0;byte<6;byte++)chunk.record[byte]=20+index*6+byte;} // 선택 밖의 지도 BYTE도 보존한다.
    for(const slot of [1,2])templates.writeSection(templates.createSection(slot,'Territory'),Uint8Array.from({length:name==='read-short'&&slot===1?119:120},(_,index)=>((slot===1?0x80:0x40)+index)&255)); // CPP에 전달한 실제 두 입력이다.
    const territory=name==='last'?19:name==='negative'?-1:name==='twenty'?20:name==='invalid'?127:0;
    if(name==='last')storage.islands[16]=19;if(name==='read-only')put(templates.headers(),28,1);if(name==='owner-nine')game.player.templateOwner=9;if(name==='read-end-switch')templates.territory(1).end=1;if(name==='no-island')put(storage.islands,0,0);if(name==='not-fort')storage.ownerMode.fort=false;
    if(name==='disk-dir')fs.mkdirSync(path.join(root,'one.fort'));gump=new ClientGumpRoot(1024,768,()=>false); // 실제 빈 Gump 등록표와 자기 임시 파일만 사용한다.
    let calls=0,trace='',warning='';storage.assertDisplay=(expression,file,line)=>{trace+=expression+':'+file+':'+line+';';if(name==='read-end-switch'&&line===0x2e)game.player.templateOwner=2;if(name==='mode-fix'&&line===0x531)storage.ownerMode.fort=true;if(name==='owner-fix'&&line===0x532)game.player.templateOwner=1;if(name==='missing-fix'&&line===0x530)templates.borrow(1,2);if(name==='diagnostic-throw'&&line===0x24b)throw new Error('observer diagnostic stop');};
    const mission={current:()=>{calls++;if(name==='mission-throw'||(name==='retry'&&calls===1))throw new Error('observer mission stop');if(['current-owner','present-owner'].includes(name))game.player.templateOwner=2;if(name==='current-mode')storage.ownerMode.fort=true;return 0;}},files=new EditorFiles(root),file=files.writer(),surface=Object.assign(Object.create(storage),{islands:{records:storage.islands}}),client={gameplayGlobals:()=>game,playerRecords:()=>players,coreDataGlobals:()=>core,surfaceStorage:()=>surface,localStateGlobals:()=>local,writeDiagnosticLog:(_level,text)=>{warning+=text;},randomGlobals:()=>random,fortBadges:()=>badges,readOnlyForts:()=>0,configuration:()=>({getInt:()=>0})},run=(slot,battle)=>new NativeFortSnapshotCall(client,templates,storage,options,restrictions,mission,file,()=>946684800).run(slot,battle);
    client.saveFortSnapshot=(slot,battle)=>{trace+='S'+slot+';';return run(slot,battle);}; // 저장 순서만 관측하고 실제 전체 부모/파일 장치에 그대로 위임한다.
    let result=null;const rows=[];for(let pass=0;pass<(['retry','twice'].includes(name)?2:1);pass++){let failed=false;result=null;try{result=prepareNativeFortDescendSnapshot(client,templates,{refreshProduction:()=>gump.input().route(0x02000003,0,0,true)},territory);}catch{failed=true;}rows.push(['case',name,pass,Number(failed),hex(Buffer.from(trace))]);
        for(const slot of [1,2]){const manager=read(templates.headers(),slot*20);rows.push(['header',slot,Number(Boolean(manager)),...[4,8,12,16].map((at)=>read(templates.headers(),slot*20+at)),manager?hex(Buffer.from(templates.currentSection(slot))):'-']);if(manager)for(let index=0;index<SECTION_NAMES.length;index++)rows.push(['section',slot,SECTION_NAMES[index],hex(templates.template(slot).sections[index])]);} // 실패/정상 뒤 모든35섹션을 그대로 관측한다.
        rows.push(['globals',game.player.templateOwner,game.player.battleOwner,game.player.playerKnown,Number(storage.ownerMode.fort),Number(storage.ownerMode.battle),calls,templates.serializationGlobals.version,templates.serializationGlobals.scope],['random',random.fortCoreSeed,random.game.state,random.crt.state,random.gameMode]);
        rows.push(['result',result?hex(result):'-'],['warning',hex(Buffer.from(warning))],['local',local.battleTerritory().value],['islands',hex(storage.islands)]);
        for(let index=0;index<6;index++){const chunk=storage.chunks.at(index%3,Math.floor(index/3));rows.push(['chunk',index,chunk.island,hex(chunk.record)]);} // 실제 현재 지도 전체를 기록한다.
        for(const filename of ['one.fort','two.fort']){const full=path.join(root,filename),exists=fs.existsSync(full)&&fs.statSync(full).isFile();rows.push(['file',filename,Number(exists),exists?hex(fs.readFileSync(full)):'-']);} // 실제 파일의 존재와 전체 BYTE를 구별한다.
    }
    return rows;
    }finally{gump?.dispose();removeRoot(root,parent);}
}
