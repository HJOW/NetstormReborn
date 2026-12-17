// 메타 전투섬 생성의 캡처 입력과 같은 CS·객체 효과 순서를 보존한다.
// 필요한 실제 장치는 도달한 위치에서만 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타전투 생성의 실제 장치 미연결:'+name);return h[name];}
// 비정렬 BYTE·WORD·DWORD만 낮은 바이트부터 읽고 쓴다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타전투 생성의 실제 필드 읽기 범위');let value=0;/* 낮은 바이트부터 지정 폭만 읽는다. */for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 같은 원문 물리의 지정 폭만 낮은 바이트부터 쓴다.
function put(bytes,at,value,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타전투 생성의 실제 필드 쓰기 범위');/* 지정 폭만 원문 순서로 쓴다. */for(let i=0;i<width;i++)bytes[at+i]=value>>>(8*i);}
// 같은 단정도 비트를 좌표 인자로 해석한다.
function floating(bits){const d=new DataView(new ArrayBuffer(4));d.setUint32(0,bits,true);return d.getFloat32(0,true);}
// 입력값은 caller가 이미 캡처했으며 기존 진단·객체·Pop·Rig를 원문 순서로 실행한다.
export function constructNativeMetaBattle(record,input,h){
 input={id:input.id,existing:input.existing,position:[...input.position],identity:input.identity.slice()}; // 값 인자는 하위 callback보다 앞서 독립 캡처한다.
 if(read(record,0,1)&1)need(h,'assertion')('!isValid()','\\Ns\\O\\Ch.cpp',0x1d1);
 put(record,4,input.id);put(record,8,read(input.identity,0));put(record,0xc,read(input.identity,4,2),2);put(record,0x10,input.position[0]);put(record,0,1);put(record,0x14,input.position[1]);
 for(let slot=0;slot<8;slot++)put(record,0x38+slot*4,0); // 여덟 슬롯만 원래 순서로 지운다.
 put(record,0x18,0xffffffff);put(record,0x1c,0x100);const type=need(h,'battleType')(),object=need(h,'create')(type,2);need(h,'setKind')(object,read(record,4));const raw=need(h,'raw')(object);put(raw,8,0,2);put(raw,0x1a,0);const y=read(record,0x14),x=read(record,0x10);need(h,'pop')(object,floating(x),floating(y),0);put(record,0x20,object);if(!input.existing)need(h,'animate')(object,10);
}
// 현재 ID가 활성이라면 다른 필드를 읽기 전에 진단 후 반환한다.
export function receiveNativeMetaBattleAdd(challenge,packet,h){
 const id=read(packet,4,1),record=challenge.battle(id);if(read(record,0,1)&1){need(h,'log')('ERROR in handleChalBattleAdd: battle '+id+' already exists!\n');return;}
 const existing=read(packet,5,1)&2,y=read(packet,0x10),x=read(packet,0xc),identity=new Uint8Array(6),word=read(packet,6),tag=read(packet,10,2);put(identity,0,word);put(identity,4,tag,2);constructNativeMetaBattle(record,{id,existing,position:[x,y],identity},h);
}
