// 공개 CPP 전체 저장과 같은 외곽 입력/현재값 변경만 설치한다.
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
import {NativeFortSnapshotCall,snapshotNativeCurrent} from '../src/network/native-fort-snapshot.js';
// 물리 DWORD만 읽고 쓰며 빈 BYTE도 출력한다.
const put=(bytes,at,value)=>new DataView(bytes.buffer,bytes.byteOffset+at,4).setUint32(0,value,true);
// 지정 위치의 little endian DWORD 하나를 읽는다.
const read=(bytes,at)=>new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);
// 바이트 배열을 16진 문자열로 바꾸며 비어 있으면 '-'를 돌려준다.
const hex=(bytes)=>bytes.length?Buffer.from(bytes).toString('hex'):'-';
// 같은 실제 장기 owner로 전체 제품 저장을 실행하며 별도 성공 상태/본문을 합성하지 않는다.
export function nativeFortSnapshotCase(name) {
    const game=new ClientGameplayGlobals(),players=new ClientPlayerRecords(),core=new ClientCoreDataGlobals(),random=new ClientRandomGlobals(),badges=new RawFortBadgesGlobals(),templates=new CampaignTemplateStorage(),options=new Uint8Array(87),restrictions=new Uint32Array(256);players.initialize(()=>{});game.player.templateOwner=1;game.player.battleOwner=1;game.player.playerKnown=0;game.fullDeck().value=1;core.players=players.records();
    const types=Array.from({length:256},(_value,index)=>({name:'T'+index,flags1:0,flags2:0,contentListFlags:0,containerListFlags:0,techBitIndex:-1})),frames=Array.from({length:256},()=>({codes:Array.from({length:160},()=>({side:65,variant:0,number:0,flags:0}))})),storage={types,frames,pool:new SidPool(),hash:new SquidHash(),chunks:new ChunkMap(1,1),islands:new Uint8Array(3204),postPopState:new SquidPostPopState(),ownerMode:{fort:true,battle:['battle','both','current-owner','current-mode','present-owner','core'].includes(name)},links:{mission:name==='mission'}};
    if(storage.ownerMode.battle&&name!=='both')storage.ownerMode.fort=false;if(['none','none-missing','present-none','none-owner9','present-owner9'].includes(name))storage.ownerMode.fort=storage.ownerMode.battle=false;if(['wrong-mode','mode-fix'].includes(name))storage.ownerMode.fort=false;if(['wrong-owner','owner-fix','diagnostic-throw'].includes(name))game.player.templateOwner=2;if(['none-owner9','present-owner9'].includes(name))game.player.templateOwner=9;if(name==='core'){core.select(game.player,0,1,1);game.world.missionPost=false;random.fortCoreSeed=0x12345678;}
    const records=badges.records();for(let index=0;index<28;index++){put(records,index*220,1000+index);put(records,index*220+216,0);}put(records,0,2);put(records,216,3); // 같은 첫 type2의 현재 수량만3이다.
    for(const slot of [1,2]){const sections=SECTION_NAMES.map((_section,index)=>Uint8Array.of(slot*16+index));sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28);sections[SECTION_NAMES.indexOf('State')][17]=Number(slot===2||name!=='names-off');sections[SECTION_NAMES.indexOf('Territory')]=new Uint8Array(120);templates.install(slot,{sections},slot===1?'one.fort':'two.fort');put(templates.headers(),slot*20+16,Number(slot===2||name!=='disk'));} // 두 manager의 모든 원문 입력을 독립 구성한다.
    if(['missing','present-missing','none-missing','missing-fix'].includes(name))templates.clear(1);if(name==='mine')put(templates.headers(),28,1);
    let calls=0,trace='';storage.assertDisplay=(expression,file,line)=>{trace+=expression+':'+file+':'+line+';';if(name==='mode-fix'&&line===0x531)storage.ownerMode.fort=true;if(name==='owner-fix'&&line===0x532)game.player.templateOwner=1;if(name==='missing-fix'&&line===0x530)templates.borrow(1,2);if(name==='diagnostic-throw'&&line===0x24b)throw new Error('observer diagnostic stop');};
    const mission={current:()=>{calls++;if(name==='mission-throw'||(name==='retry'&&calls===1))throw new Error('observer mission stop');if(['current-owner','present-owner'].includes(name))game.player.templateOwner=2;if(name==='current-mode')storage.ownerMode.fort=true;return 0;}},files=new Map(),file={permissions:()=>{},write:(path,bytes)=>files.set(path,bytes.slice())},client={gameplayGlobals:()=>game,playerRecords:()=>players,coreDataGlobals:()=>core,surfaceStorage:()=>storage,randomGlobals:()=>random,fortBadges:()=>badges,readOnlyForts:()=>0,configuration:()=>({getInt:()=>0})},run=(slot,battle)=>new NativeFortSnapshotCall(client,templates,storage,options,restrictions,mission,file,()=>946684800).run(slot,battle);
    const rows=[];for(let pass=0;pass<(['retry','twice'].includes(name)?2:1);pass++){let failed=false,error='';try{if(['current-owner','current-mode','both','none','none-missing','none-owner9'].includes(name))snapshotNativeCurrent(client,templates,storage,options,restrictions,mission,file,()=>946684800,false);else if(name.startsWith('present-'))snapshotNativeCurrent(client,templates,storage,options,restrictions,mission,file,()=>946684800,true);else run(1,['battle','core'].includes(name));}catch(caught){failed=true;error=caught.message;}rows.push(['case',name,pass,Number(failed),hex(Buffer.from(trace))]);
        for(const slot of [1,2]){const manager=read(templates.headers(),slot*20);rows.push(['header',slot,Number(Boolean(manager)),...[4,8,12,16].map((at)=>read(templates.headers(),slot*20+at)),manager?hex(Buffer.from(templates.currentSection(slot))):'-']);if(manager)for(let index=0;index<SECTION_NAMES.length;index++)rows.push(['section',slot,SECTION_NAMES[index],hex(templates.template(slot).sections[index])]);} // 실패/정상 뒤 모든35섹션을 그대로 관측한다.
        rows.push(['globals',game.player.templateOwner,game.player.battleOwner,game.player.playerKnown,Number(storage.ownerMode.fort),Number(storage.ownerMode.battle),calls,templates.serializationGlobals.version,templates.serializationGlobals.scope],['random',random.fortCoreSeed,random.game.state,random.crt.state,random.gameMode],['outer',hex(Buffer.from(error))],['file',hex(files.get('one.fort')??new Uint8Array())]);} // 같은 단일 난수와 실제 생성된 전체 파일을 보존한다.
    return rows;
}
