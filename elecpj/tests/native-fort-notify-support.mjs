// 공개 CPP 통지와 같은 두 manager·현재 정책·이미지 진단 변경만 입력한다.
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {NativeFortNotify} from '../src/network/native-fort-notify.js';
// 물리 DWORD의 낮은 BYTE부터 입력하거나 읽는다.
const put=(bytes,at,value)=>new DataView(bytes.buffer,bytes.byteOffset+at,4).setUint32(0,value,true);
// 지정 위치의 little endian DWORD 하나를 읽는다.
const read=(bytes,at)=>new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);
// 원문 파일명은 UTF-8 BYTE 문자열이고 출력은 전체 BYTE를 보존한다.
const raw=(name)=>Buffer.from(name,'utf8').toString('latin1');
// 바이트 배열을 16진 문자열로 바꾸며 비어 있으면 '-'를 돌려준다.
const hex=(bytes)=>bytes.length?Buffer.from(bytes).toString('hex'):'-';
// 현재 입력과 외부 callback 변화만 설치하며 통지/이미지/저장 본문은 제품을 실행한다.
export function nativeFortNotifyCase(name) {
    const templates=new CampaignTemplateStorage(),options=new Uint8Array(87),storage={types:new Array(3),links:{mission:name.startsWith('mission')}},game={player:{battleOwner:name==='owner0'?0:name==='owner8'?8:['owner9','read-only-owner9'].includes(name)?9:1}};
    let readOnly=['read-only','read-only-owner9'].includes(name)?1:0,trace='',failed=false,error='';const files=new Map(),dot=['dot','dot-throw','dot-borrow','dot-clear-mine'].includes(name);
    for(const slot of [0,2]){const value=slot===0?1:slot,sections=SECTION_NAMES.map((_section,index)=>Uint8Array.of(value*16+index,0,255));sections[SECTION_NAMES.indexOf('State')]=Uint8Array.from({length:28},(_byte,index)=>value*16+index);if(name==='large-section'&&slot===0)sections[0]=new Uint8Array(70000).fill(65);templates.install(slot,{sections},raw(slot===2?'second.fort':dot?'.\\dot.fort':name==='unicode'?'한글 요새.fort':'first.fort'));} // 소유 슬롯0/2가 현재 두 manager를 유지한다.
    templates.borrow(1,0);const headers=templates.headers(),first=read(headers,0),second=read(headers,40);
    if(name==='hidden')options[0x3e+game.player.battleOwner]=1;if(name==='prevent-save'||name==='mission-saved')put(headers,36,1);if(['mine','mine-transient','mine-clear','dot-clear-mine'].includes(name))put(headers,28,1);if(['mine-transient','mine-clear','dot-clear-mine'].includes(name))put(headers,32,1);if(name==='manager-zero')put(headers,20,0);if(name==='types256'||name==='types-repair'||name.startsWith('image-'))storage.types.length=256;if(name==='tail')files.set('first.fort',Buffer.alloc(4096,0xcc));
    storage.assertDisplay=(expression,file,line)=>{trace+=expression+':'+file+':'+line+';';if(name==='mine-clear'&&line===0x1c3)put(headers,28,0);if(name==='dot-clear-mine'&&line===0x1c1)put(headers,28,0);if(name==='dot-borrow'&&line===0x1c1)templates.borrow(1,2);if((name==='dot-throw'&&line===0x1c1)||(name==='mission-throw'&&line===0x1c6))throw new Error('observer diagnostic stop');if(name==='mission-clear'&&line===0x1c6)storage.links.mission=false;if(['mission-manager-zero','mission-manager-repair'].includes(name)&&line===0x1c6)put(headers,20,0);if(name==='mission-manager-repair'&&line===0x1c7)templates.borrow(1,2);if(line===0xda){if(name!=='types256')storage.types.length=3;if(name==='image-read-only')readOnly=1;if(name==='image-hidden')options[0x3e+game.player.battleOwner]=1;if(name==='image-owner'){game.player.battleOwner=2;options[0x3e+2]=1;}if(name==='image-borrow')templates.borrow(1,2);if(name==='image-name'){const bytes=templates.managerBytes(first).subarray(12,268);bytes.fill(0);bytes.set(Buffer.from('renamed.fort'));}}};
    const client={surfaceStorage:()=>storage,gameplayGlobals:()=>game,readOnlyForts:()=>readOnly},file={permissions:()=>{},write:(path,bytes)=>{if(name==='write-failure')throw new Error('observer write failure');const key=path.replaceAll('\\','/').replace(/^\.\//u,''),previous=files.get(key),saved=Buffer.alloc(Math.max(previous?.length??0,bytes.length));if(previous)saved.set(previous);saved.set(bytes);files.set(key,saved);}};
    try{new NativeFortNotify(client,templates,options,file).changed(name==='slot9'?9:name==='slot0'?0:1);}catch(caught){failed=true;error=caught.message;}
    const rows=[['case',name,Number(failed),hex(Buffer.from(trace))]];
    for(let slot=0;slot<3;slot++){const manager=read(headers,slot*20),fields=[4,8,12,16].map((at)=>read(headers,slot*20+at));rows.push(['template',slot,manager===first?1:manager===second?2:0,...fields,...(manager?[read(templates.managerBytes(manager),0x10c),read(templates.managerBytes(manager),0x110),hex(Buffer.from(templates.currentSection(slot))),hex(Buffer.from(templates.name(slot),'latin1'))]:[0,0,'-','-'])]);} // 같은 정체성만 정규화하고 헤더/서명/current/이름은 보존한다.
    for(const label of ['first.fort','second.fort','dot.fort','renamed.fort','한글 요새.fort'])rows.push(['file',hex(Buffer.from(label)),Number(files.has(label)),hex(files.get(label)??new Uint8Array())]); // 저장을 거친 실제 전체 BYTE와 이전 꼬리를 비교한다.
    rows.push(['globals',readOnly,game.player.battleOwner,Number(storage.links.mission),hex(options.subarray(0x3e,0x3e+9))],['outer',hex(Buffer.from(error))]);return rows;
}
