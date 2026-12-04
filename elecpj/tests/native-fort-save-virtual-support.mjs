// CPP와 같은 현재 Pool/TYPE/코드/Hash·외곽 진단 입력만 제공하고 결과는 실제 JS 몸체가 계산한다.
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {GameAuxState} from '../../webpj/www/core/game-aux-state.js';
import {NativeFortSaveVirtual} from '../src/network/native-fort-save-virtual.js';
// 지정 현재 슬롯의 원문 DWORD만 쓴다.
function put(bytes,at,value) { new DataView(bytes.buffer,bytes.byteOffset+at,4).setUint32(0,value,true); }
// 현재 좌표 입력의 실제 float32 비트를 쓴다.
function point(bytes,at,value) { new DataView(bytes.buffer,bytes.byteOffset+at,4).setFloat32(0,value,true); }
// 실제 할당/공간 표와 같은 외부 입력에서 한 공개 조회를 선택한다.
export function nativeFortSaveVirtualCase(name) {
    const pool=new SidPool(),types=Array.from({length:188},()=>({footX:1,footY:1,flags1:0,flags2:0})),frames=Array.from({length:188},()=>({codes:Array.from({length:160},()=>({side:65,variant:0,number:0,flags:0}))})),globals=new GameAuxState(),storage={pool,types,frames,hash:new SquidHash()},body=new NativeFortSaveVirtual(storage,globals),sid=pool.allocate(),other=pool.allocate(),raw=pool.allocated(sid),second=pool.allocated(other);
    raw[10]=70;raw[11]=0xe8;put(raw,0,0x501dd0);put(raw,36,0);raw[20]=4;second[10]=165;second[11]=8;put(second,0,0x507950);put(second,36,0);point(raw,14,16);point(raw,18,17);point(second,14,16);point(second,18,17);
    let trace='',method=0,selected=sid,failed=false,value=0,recovery=0;
    storage.assertDisplay=(expression,file,line)=>{trace+=expression+':'+file+':'+line+';';if(name==='content-flip')raw[20]=0x20;if(name==='content-throw')throw new Error('현재 진단 실패');};
    if(name==='object-block')types[70].flags1=0x20000000;
    if(name.startsWith('reject')){put(raw,0,[0x5070c0,0x508cc8,0x5092d0,0x5096a0,0x509758,0x509810,0x50a8e8,0x50db78,0x50ee08][Number(name.slice(6))]);raw[10]=255;}
    if(name.startsWith('balloon')){put(raw,0,name==='balloon-second'?0x504198:0x5040c0);put(raw,36,name==='balloon-negative'?0xffffffff:name==='balloon-last'?159:name==='balloon-past'?160:0);if(name==='balloon-short')frames.length=0;}
    if(name.startsWith('content')){method=1;raw[20]=name==='content-zero'?0:name==='content16'?16:name==='content32'?32:name==='content52'?52:['content80','content-flip','content-throw'].includes(name)?128:4;}
    if(name.startsWith('has')){method=2;if(name==='has-free')raw[11]=1;}
    if(name.startsWith('level')||name.startsWith('dais')||name.startsWith('altar'))method=3;
    if(['object-type','has-type','level-type'].includes(name))raw[10]=255;
    if(name==='object-unknown'||name==='level-unknown')put(raw,0,0x12345678);
    if(name==='level-zero')selected=0;if(name==='level-capacity')selected=pool.capacity;if(name==='level-free')raw[11]=1;
    if(name.startsWith('dais')){raw[10]=165;put(raw,0,0x507950);put(raw,36,name==='dais63'?63:name==='dais64'?64:name==='dais119'?119:name==='dais120'?120:name==='dais-negative'?0xffffffff:name==='dais-end'?160:0);if(['dais-N','dais-M','dais-L'].includes(name))frames[165].codes[0].side=name.charCodeAt(name.length-1);}
    if(name.startsWith('altar')){raw[10]=164;put(raw,0,0x5076b8);put(raw,4,0);if(name!=='altar-none')storage.hash.setCell(name==='altar-surface'?0:1,name==='altar-surface'?16:8,name==='altar-surface'?17:8,other);if(name==='altar-surface')types[165].flags2=2;if(name==='altar-skip')second[10]=166;if(name==='altar-changed'){globals.daisType=166;second[10]=166;}if(name==='altar-type')globals.daisType=0xffffffff;if(name==='altar-nan')put(raw,14,0x7fc00000);if(name==='altar-range')put(raw,18,0x4f000000);if(name==='altar-cycle'){globals.daisType=164;storage.hash.setCell(1,8,8,sid);}}
    try{value=method===0?body.objectRobust(selected):method===1?body.contentRobust(selected):method===2?body.hasLevel(selected):body.level(selected);}catch{failed=true;}
    if(name==='altar-cycle'){put(raw,0,0x501dd0);recovery=body.level(sid);} // 같은 조회기의 예외 복귀 뒤 재호출만 진행한다.
    return{method,failed,value,recovery,daisType:globals.daisType,trace,raw:pool.slot(sid),other:pool.slot(other)};
}
