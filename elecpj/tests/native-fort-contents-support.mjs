// 공개 CPP Technology 접두와 동일한 현재 Player/Pool/TYPE와 진단 입력을 제공한다.
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {NativeFortContents} from '../src/network/native-fort-contents.js';
// 현재 지정 폭만 낮은 BYTE부터 쓴다.
function put(bytes,at,value,width=4) { for(let byte=0;byte<width;byte++)bytes[at+byte]=(value>>>(byte*8))&255; } // 이웃 필드는 유지한다.
// 외곽 입력과 진단의 명시 변경만 설치하고 제품 writer로 결과를 관측한다.
export function nativeFortContentsCase(name) {
    const game=new ClientGameplayGlobals(),players=new ClientPlayerRecords();players.initialize(()=>{});const types=Array.from({length:256},()=>({flags1:0,contentListFlags:0,containerListFlags:0})),storage={pool:new SidPool(),types};game.player.templateOwner=1;game.player.playerKnown=name==='unknown'?0:1;game.player.battleOwner=name==='owner0'?0:name==='owner8'?8:1;
    const parent=storage.pool.allocate(),first=storage.pool.allocate(),second=storage.pool.allocate(),child=storage.pool.allocate(),raw=(sid)=>storage.pool.allocated(sid);raw(parent)[10]=50;put(raw(parent),6,name==='empty'?0:first,2);put(raw(first),4,second,2);put(raw(second),4,0,2);put(raw(child),4,0,2);raw(first)[10]=raw(second)[10]=raw(child)[10]=6;raw(first)[20]=raw(second)[20]=raw(child)[20]=4;put(raw(first),18,100,2);put(raw(second),18,101,2);put(raw(child),18,102,2);put(raw(first),12,0xd2c1,2);put(players.records(),game.player.battleOwner*180+0x9c,name==='wide-parent'?0x10005:parent);
    if(name==='wide-content-type')game.finder.containedType=0x106;if(name==='flag-zero')raw(first)[20]=0;if(name==='qa-byte'||name==='qa-both')types[100].flags1|=0x1000;if(name==='qa-word'||name==='qa-both')types[100].flags1|=0x2000;if(name==='list-required')types[100].contentListFlags=4;if(name==='parent-required')types[50].containerListFlags=4;if(name.startsWith('list-')&&name!=='list-required')types[100].contentListFlags=0x104;if(name.startsWith('world-'))raw(first)[20]|=0x80;if(name.startsWith('nested')){types[100].flags1|=0x20000;put(raw(first),6,name==='nested-cycle'?first:child,2);}if(name==='content-cycle')put(raw(second),4,first,2);if(name==='kind-range')put(raw(first),18,256,2);if(name==='kind-zero')put(raw(first),18,0,2);if(name==='kind-last')put(raw(first),18,255,2);
    if(name.startsWith('dead')){raw(parent)[11]|=2;game.finder.bindChecking(null);game.finder.checkingDead=1;game.authority().boss=false;}
    let trace='',failed=false;storage.assertDisplay=(expression,file,line)=>{if(line===0xbb1||line===0x116||line===0x13c)trace+=expression+':'+file+':'+line+';';if(name==='world-fix'&&line===0xbb1)raw(first)[20]=0;if(name==='list-fix'&&line===0x116)raw(first)[21]=1;if(name==='dead-fix'&&line===0x13c)put(raw(parent),6,second,2);if((name==='world-throw'&&line===0xbb1)||(name==='list-throw'&&line===0x116)||(name==='dead-throw'&&line===0x13c))throw new Error('observer diagnostic stop');};
    const templates=new CampaignTemplateStorage();templates.install(1,{sections:SECTION_NAMES.map(()=>new Uint8Array())},'contents.fort');templates.findSection(1,'Deck');const body=new NativeFortContents(storage,game,players,templates);try{body.technology(1);}catch{failed=true;}
    return{failed,trace,saved:templates.template(1).sections[SECTION_NAMES.indexOf('Technology')]};
}
