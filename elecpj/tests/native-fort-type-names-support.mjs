// CPP와 같은 현재 TYPE/State/헤더·진단 입력만 제공하고 실제 TypeNames 부모를 실행한다.
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {snapshotNativeFortTypeNames} from '../src/network/native-fort-type-names.js';
// 실제 State+17 입력을 같은 두 Template에 설치한다.
function install(templates,slot,length,enabled) { const sections=SECTION_NAMES.map(()=>new Uint8Array()),bytes=Uint8Array.from({length},(_value,index)=>32+index);if(length>17)bytes[17]=Number(enabled);sections[SECTION_NAMES.indexOf('State')]=bytes;templates.install(slot,{sections},slot===1?'first.fort':'second.fort'); }
// 한 외곽 입력에서 진단의 선택된 효과만 변경한다.
export function nativeFortTypeNamesCase(name) {
    const count=name==='count-zero'?0:name==='count256'?256:3,types=Array.from({length:count},(_value,type)=>({name:type===0?'Alpha':type===1?'Beta':'type'+type}));if(name==='nul-name')types[1].name='Beta\0Tail';if(name==='high-name')types[1].name=String.fromCharCode(0x80,0xff);const templates=new CampaignTemplateStorage(),game={player:{templateOwner:['other-owner','owner-fix','names-throw','types-shrink','types-grow'].includes(name)?2:1}},storage={types,links:{mission:false}};install(templates,1,name==='short6'?6:name==='short27'?27:28,name!=='flag-zero');install(templates,2,28,true);if(['manager-zero','manager-repair','manager-throw'].includes(name))new DataView(templates.headers().buffer).setUint32(20,0,true);try{templates.findSection(1,'Technology');}catch{ /* 공개 CPP 관측과 같은 선택 전 manager0이다. */ }
    let trace='',failed=false;storage.assertDisplay=(expression,file,line)=>{trace+=expression+':'+file+':'+line+';';if(line===0x24a&&name==='manager-repair')templates.borrow(1,2);if(line===0x24a&&name==='manager-throw')throw new Error('observer manager failure');if(line===0x24b){if(name==='owner-fix')game.player.templateOwner=1;if(name==='names-throw')throw new Error('observer names failure');if(name==='types-shrink')types.length=1;if(name==='types-grow')types.push({name:''},{name:''});}};
    try{snapshotNativeFortTypeNames({surfaceStorage:()=>storage,gameplayGlobals:()=>game},templates,1);}catch{failed=true;}
    return{templates,failed,trace,owner:game.player.templateOwner,count:types.length};
}
