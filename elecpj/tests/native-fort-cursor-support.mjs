// CPP와 같은 독립 Pool/권한/TYPE·현재 해시 입력만 제공하고 실제 cursor가 후보를 계산한다.
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {NativeFortContentCursor,makeNativeFortChunkCursor} from '../src/network/native-fort-save-cursors.js';
// 현재 슬롯의 지정 폭만 쓴다.
function put(bytes,at,value,width=4) { for(let byte=0;byte<width;byte++)bytes[at+byte]=(value>>>(byte*8))&255; } // 낮은 BYTE부터 기록한다.
// 실제 좌표 입력의 float32 비트를 만든다.
function floatBits(value) { const data=new DataView(new ArrayBuffer(4));data.setFloat32(0,value,true);return data.getUint32(0,true); }
// 한 사례의 실제 내용물/공간 cursor를 호출한다.
export function nativeFortCursorCase(name) {
    const game=new ClientGameplayGlobals(),pool=new SidPool(),types=Array.from({length:188},()=>({footX:1,footY:1,flags1:0,flags2:0})),storage={pool,types,hash:new SquidHash(),containedType:6},ids=Array.from({length:5},()=>pool.allocate()),raw=(index)=>pool.allocated(ids[index]);put(raw(0),6,ids[1],2);
    for(let index=1;index<5;index++){put(raw(index),4,index===4?0:ids[index+1],2);raw(index)[10]=index<3?7:6;raw(index)[11]=4;} // 두 다른 TYPE 뒤에 실제 내용물 두 개를 배치한다.
    let trace='',sequence='',failed=false;storage.assertDisplay=(expression,file,line)=>{trace+=expression+':'+file+':'+line+';';if(name==='dead-head')put(raw(0),6,ids[4],2);if(name==='dead-type')storage.containedType=7;if(name==='dead-throw')throw new Error('현재 진단 실패');};const add=(sid)=>{sequence+=(sid?ids.indexOf(sid)+1:0)+',';};
    try {
        if(name.startsWith('space-')){
            for(let index=1;index<5;index++){raw(index)[10]=70;put(raw(index),4,0,2);put(raw(index),14,floatBits(index===4?20:15+index));put(raw(index),18,floatBits(index===4?23:17));} // 현재 해시의 두 단계에 구별되는 후보를 준다.
            put(raw(1),4,ids[2],2);put(raw(2),4,ids[3],2);storage.hash.setCell(0,16,17,ids[1]);storage.hash.setCell(1,10,11,ids[4]);let bounds=[15,16,22,24];if(name==='space-fraction')bounds=[15.75,16.25,17.00001,17.00001];if(name==='space-negative')bounds=[-0.75,-0.75,17,17];if(name==='space-boundary')bounds=[255,255,256,256];const [left,top,right,bottom]=bounds.map(Math.fround),cursor=makeNativeFortChunkCursor(storage,{left,top,right,bottom});let step=0;
            while(cursor.current()){add(cursor.current());if(!step++){if(name==='space-move')put(raw(2),14,floatBits(250));if(name==='space-remove')storage.hash.setCell(1,10,11,0);if(name==='space-type')raw(2)[10]=255;}cursor.next();} // 아직 읽지 않은 입력만 바꾸며 후보 목록을 미리 만들지 않는다.
        }else{
            let parent=ids[0];if(name==='empty')put(raw(0),6,0,2);if(name==='wide-type')storage.containedType=0x106;if(name==='all-other')storage.containedType=8;if(name==='free')raw(3)[11]=1;if(name==='bad-parent')parent=pool.capacity;if(name==='wide-parent')parent=65536;if(name==='zero-parent')parent=0;if(name==='bad-next')put(raw(3),4,32768,2);if(name==='cycle')put(raw(4),4,ids[3],2);
            if(name.startsWith('dead')){raw(0)[11]|=2;game.finder.bindChecking(null);game.finder.checkingDead=name==='dead-high'?0x80000000:1;game.authority().boss=name==='dead-boss';}const create=()=>new NativeFortContentCursor(storage,game,parent,()=>storage.containedType),cursor=create();let step=0;
            if(name==='nested'){const other=create();add(other.current());cursor.next();add(cursor.current());add(other.current());other.next();add(other.current());}
            else while(cursor.current()){add(cursor.current());if(!step++){if(name==='saved-next')put(raw(3),4,0,2);if(name==='saved-head')put(raw(0),6,0,2);if(name==='changed-type')storage.containedType=7;if(name==='changed-candidate')raw(4)[10]=7;}cursor.next();} // 제품이 보관한 next와 현재 TYPE를 사용한다.
        }
    }catch{failed=true;}
    return{failed,sequence,trace,type:storage.containedType};
}
