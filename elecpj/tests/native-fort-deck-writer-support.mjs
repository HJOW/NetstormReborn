// 보존된 CPP 입력을 그대로 사용하되 제품 Native Deck writer를 실행한다. (E1746)
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidPostPopState} from '../../webpj/www/core/squid-postpop-state.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {snapshotNativeFortDeck} from '../src/network/native-fort-deck.js';
import {NativeFortSnapshotStreams} from '../src/network/native-fort-snapshot-streams.js';
import {NativeFortProductionDeck} from '../src/network/native-fort-production-deck.js';
// 현재 지정 폭만 낮은 BYTE부터 기록한다.
function put(bytes,at,value,width=4) { for(let byte=0;byte<width;byte++)bytes[at+byte]=(value>>>(byte*8))&255; } // 이웃 필드는 유지한다.
// 실제 장기 메모리에 같은 외곽 입력을 설치하고 제품 Native Deck writer로 접두를 관측한다.
export function nativeFortDeckWriterCase(name) {
    const game=new ClientGameplayGlobals(),players=new ClientPlayerRecords();players.initialize(()=>{});const token=players.productionDeckMemory().get(players.records(),1,(bytes)=>bytes.fill(0xa5)),deck=players.productionDeckMemory().bytes(token);
    for(let index=0;index<3;index++){const at=index*5;deck[at]=100+index;deck[at+1]=2+index*2;deck[at+2]=index===1?255:3-index;deck[at+3]=255;deck[at+4]=0x50+index;} // 서로 다른 기존 power/chance와 런타임 꼬리를 제공한다.
    put(deck,0x14c,name==='empty'?0:name==='negative-count'?0xffffffff:3);put(deck,0x150,1234);const types=Array.from({length:256},()=>({flags1:0,flags2:0}));types[70].flags2=0x200;types[71].flags1=0x04000000;const storage={pool:new SidPool(),types,ownerMode:{fort:false,battle:name!=='mode-guard'&&name!=='mode-fix'},links:{mission:name==='full-deck-mission'},containedType:6,postPopState:new SquidPostPopState()};game.player.templateOwner=1;game.player.playerKnown=0;game.fullDeck().value=name==='full-deck'||name==='full-deck-mission'?1:0;
    const factory=storage.pool.allocate(),first=storage.pool.allocate(),second=storage.pool.allocate(),raw=(sid)=>storage.pool.allocated(sid);raw(factory)[10]=name.startsWith('temple')?70:71;raw(factory)[34]=name==='factory-other'?2:1;put(raw(factory),0,name==='factory-alt'?0x509210:0x509148);put(raw(factory),6,first,2);raw(first)[10]=6;raw(first)[20]=0x10;put(raw(first),18,100,2);put(raw(first),4,second,2);raw(second)[10]=6;raw(second)[20]=0x10;put(raw(second),18,103,2);put(raw(second),4,0,2);
    const factories=storage.postPopState.currentFactories();factories.entries=new Array(500).fill(0);factories.setCount(['normal','empty','negative-count'].includes(name)||name.startsWith('full-deck')||name.startsWith('teleport')||name.startsWith('mode-')?0:1);factories.storage()[0]=factory;const restrictions=new Uint32Array(256);if(name==='teleport-banned')restrictions[153]=1;if(name==='temple-banned')restrictions[133]=1;if(name==='factory-banned')restrictions[100]=1;
    if(name==='factory-no-class'){types[71].flags1=0;put(raw(factory),0,0x12345678);}if(name==='factory-bad-vt')put(raw(factory),0,0x12345678);if(name==='factory-bad-type'){raw(factory)[10]=255;types.length=188;}if(name==='factory-duplicate')put(raw(second),18,100,2);if(name==='product-skip')raw(first)[20]=raw(second)[20]=0;if(name==='product-other-type')raw(first)[10]=raw(second)[10]=7;if(name==='product-wide-type')storage.containedType=0x106;if(name==='product-zero')put(raw(first),18,0,2);if(name==='product-last')put(raw(first),18,255,2);if(name==='product-range')put(raw(first),18,256,2);if(name==='content-cycle')put(raw(second),4,first,2);if(name==='factories-negative')factories.setCount(0xffffffff);if(name==='factories-large')factories.setCount(501);if(name==='temple-switch'){types.length=100;game.gameAux().templeProductType=133;}
    if(name.startsWith('dead-')){raw(factory)[11]|=2;game.finder.bindChecking(null);game.finder.checkingDead=1;game.authority().boss=false;}
    // 저장소 단언을 가로채 식과 파일, 줄 번호를 기록하고, 사례에 따라 특정 줄에서 현재 상태를 바꾼다.
    let trace='',failed=false;storage.assertDisplay=(expression,file,line)=>{trace+=expression+':'+file+':'+line+';';if(line===0x14b&&name==='mode-fix')storage.ownerMode.battle=true;if(line===0x13c&&name==='dead-head')put(raw(factory),6,second,2);if(line===0x1d&&name==='temple-switch'){while(types.length<256)types.push({flags1:0,flags2:0});game.gameAux().templeProductType=134;}};
    const client={surfaceStorage:()=>storage,configuration:()=>({getInt:(key)=>{if(key!=='getTeleportTechFree')throw new Error('선택하지 않은 설정 키');return Number(name.startsWith('teleport'));}})},body=new NativeFortProductionDeck(client,storage,game,players,restrictions,()=>storage.containedType),templates=new CampaignTemplateStorage();templates.install(1,{sections:SECTION_NAMES.map(()=>new Uint8Array())},'deck.fort');templates.findSection(1,'Terr00');const streams=new NativeFortSnapshotStreams(templates);
    try{snapshotNativeFortDeck(client,templates,1,body,{streams});}catch{failed=true;}
    return{failed,trace,deck:players.productionDeckMemory().bytes(token),saved:templates.template(1).sections[SECTION_NAMES.indexOf('Deck')]};
}
