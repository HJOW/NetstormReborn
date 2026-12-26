// 실제 CPP 수신 저장소와 같은 명시 입력/진단 callback을 실행하고 전체 manager/노드/버퍼를 기록한다.
import fs from 'node:fs';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
// 보호 입력은 한 번 읽고 사례마다 별도 BYTE를 복사한다.
const original=fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort',import.meta.url));
// 비정렬 DWORD와 전체 실제 BYTE의 관측/입력 작성 도구다.
const hex=(view)=>Buffer.from(view).toString('hex'),read=(bytes,at)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(at,true),put=(bytes,at,value)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true);
// 모든 실제 섹션을 Find로 빌린 뒤 원래 current를 복원한다. pos/end와 버퍼는 초기화하지 않는다.
function snapshot(storage){
    const images=[];
    for(let slot=0;slot<9;slot++){const token=read(storage.headers(),slot*20);if(!token)continue;const current=storage.currentSection(slot),sections=[];
        for(const name of storage.sectionOrder(slot)){const stream=storage.findSection(slot,name);storage.accessSection(stream,(fields,memory)=>{const pointer=read(fields,0);sections.push({name,node:stream.section,generation:stream.generation,fields:hex(fields),bytes:pointer?hex(memory.buffer(pointer)):''});});} // 비활성 용량을 포함한 전체 물리를 기록한다.
        storage.findSection(slot,current||'__관측_누락__');images.push({slot,current,sections,manager:hex(storage.managerBytes(token))});
    }
    return{headers:hex(storage.headers()),version:storage.serializationVersion,depth:storage.loadingDepth,owned:storage.ownedImages(),images,managers:Array.from({length:storage.ownedImages()},(_,index)=>hex(storage.managerBytes(index+1)))};
}
// 실제 공개 수신 부모를 호출한다. 실패 뒤 앞선 manager/섹션/서명 쓰기를 보존한다.
export function replayTemplateRemoteImage(id){
    const storage=new CampaignTemplateStorage(),battle=id!==12&&id!==13,slot=id===19?9:id===20?0xffffffff:1,events=[];let image=new Uint8Array(original);
    const install=(target,name)=>storage.install(target,{},name); // 빈 실제 manager이며 섹션은 미리 생성하지 않는다.
    // 독립 JS 저장소는 파일/등록 대여를 갖지 않으며 같은 수명 종료에서 전체 heap 소유권을 놓는다.
        if(id!==14&&id!==15)install(1,'Receiver.fort');if(id===16||id===17)install(2,'Replacement.fort');
        if([1,2,18].includes(id)){let stream=storage.createSection(1,'State');const old=Uint8Array.of(9,8,7,6,5);storage.writeSection(stream,old);stream=storage.createSection(1,'Temp');storage.writeSection(stream,old);}
        if(id===18)storage.borrow(3,1);if(id===3)image=new Uint8Array(0);if([4,5,17].includes(id))image[0]^=1;if(id===6)image=image.slice(0,1);if(id===7)image=image.slice(0,8);if(id===21)image=image.slice(0,Math.floor(image.length/2));if(id===22){image[0]=0x46;image[1]=0xfe;}
        if(id===23){put(storage.headers(),28,1);put(storage.headers(),32,1);put(storage.headers(),36,1);} // 같은 실제 헤더의 서로 다른 정책 필드 입력이다.
        const hooks={assertion:(kind)=>{const label={MissingManager:'tm',NotInBattle:'inBattleMode',InvalidImage:'valid'}[kind];events.push('assert:'+label);if(id===15&&label==='tm')install(1,'Repaired.fort');else if(![5,13,17].includes(id))throw new Error('hook:assert:'+label);},typeCount:()=>{events.push('types');if(id===10)throw new Error('hook:types');if(id===16)put(storage.headers(),20,read(storage.headers(),40));return id===8||id===9?256:188;},tooManyTypes:()=>{events.push('many');if(id===9)throw new Error('hook:many');},rejectFile:(name)=>{events.push('reject:'+name);if(id===17)put(storage.headers(),20,read(storage.headers(),40));},changed:()=>{events.push('changed');if(id===11)throw new Error('hook:changed');}};
        storage.serializationVersion=0x12345678;storage.loadingDepth=9;const input=snapshot(storage);let error='none';
        try{storage.readImage(slot,image,battle,hooks);if(id===2)storage.readImage(slot,image,battle,hooks);}catch(failure){error=failure.message.startsWith('hook:')?failure.message:failure instanceof RangeError?'range':failure instanceof TypeError?'argument':'logic';}
        return{id,input,result:snapshot(storage),error,events};
}
