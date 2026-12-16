// NSInfo 참가자 목록을 같은 CS와 39행 정렬표에 다시 작성한다.
// 선택한 실제 장치만 호출하며 임의 기본값을 만들지 않는다.
function call(h, name, ...args) { if (typeof h?.[name] !== 'function') throw new Error('NSInfo 목록의 실제 장치 미연결'); return h[name](...args); }
// 실제 CS의 선택된 폭만 낮은 BYTE부터 읽는다.
function read(bytes, at, width=4) { if (!(bytes instanceof Uint8Array) || at > bytes.length || width > bytes.length-at) throw new RangeError('NSInfo 목록의 실제 CS 범위'); let value=0; for (let i=0;i<width;i+=1) value=(value | (bytes[at+i] << (i*8))) >>> 0; return value; } // 각 바이트를 원래 순서로 합친다.
// 참가자 이름은 첫 NUL 앞 바이트를 보존한다.
function name(bytes) { if (!(bytes instanceof Uint8Array) || bytes.length<0x26) throw new RangeError('NSInfo 이름의 실제 CS 범위'); const end=bytes.indexOf(0,0x26); if (end<0) throw new RangeError('NSInfo 이름의 실제 NUL 없음'); let text=''; for (let i=0x26;i<end;i+=1) text+=String.fromCharCode(bytes[i]); return text; } // 표시 코덱에 넘길 원문 BYTE를 순서대로 복사한다.
// 같은 레코드의 열 BYTE 구간을 장치가 실제 범위로 빌리게 한다.
function skills(record) { if (!(record instanceof Uint8Array) || record.length<0x5e) throw new RangeError('NSInfo 기술 BYTE 범위'); return record.subarray(0x54,0x5e); }
// 실제 정렬표를 1~39만 초기화하고 39×39 교환 뒤 유효 행을 출력한다.
export function refreshNativeNsInfoRoster(token, globals, h) {
 if (!globals?.metamap || !globals.known) return;
 const shade=call(h,'read',0x5c78d0),yellow=call(h,'read',0x59afd8),ownContext=[2,0,yellow,0,0,shade,1,1];
 const root=call(h,'root',token);call(h,'replace',root.roster,'');call(h,'wrap',root.roster,0);
 const order=globals.info?.rosterOrder; if (!order || order.length<40) throw new RangeError('NSInfo 실제 정렬표 범위');
 for(let index=1;index<40;index+=1) order[index]=index; // 원문은 0번을 보존한다.
 for(let outer=1;outer<40;outer+=1) { // 교환할 때 바깥 현재 레코드를 다시 조회한다.
  let current=call(h,'participant',order[outer]);if (!(read(current,0x64,1)&1)) continue;
  for(let inner=1;inner<40;inner+=1) { // 모든 유효 상대를 원문 순서로 비교한다.
   const other=call(h,'participant',order[inner]);if (!(read(other,0x64,1)&1)) continue;
   const level=read(current,0x58,1),otherLevel=read(other,0x58,1);let exchange=level<otherLevel;
   if (level===otherLevel) { const otherWeight=call(h,'weight',skills(other)),currentWeight=call(h,'weight',skills(current));exchange=currentWeight<otherWeight; }
   if(exchange){[order[outer],order[inner]]=[order[inner],order[outer]];current=call(h,'participant',order[outer]);}
  }
 }
 for(let row=1;row<40;row+=1) { // 출력 메타데이터는 참가자 번호가 아닌 정렬된 행 번호다.
  const record=call(h,'participant',order[row]);if (!(read(record,0x64,1)&1)) continue;
  const own=call(h,'objectOwner',read(record,0xb8))===globals.owner,rank=call(h,'weight',skills(record));
  const text=` ${read(record,0x58,1)+1}.${rank | 0} ${name(record)}\n`;if(text.length>=120)throw new RangeError('NSInfo 참가자행의 실제 120BYTE 범위');
  const minor=read(record,0xb2,2),context=[2,0,minor>78?0x9d:minor===78?0xc4:0xdf,0,0,call(h,'read',0x5c78d0),1,1];
  const selected=own && call(h,'read',0x5c85c8)?ownContext:context;call(h,'append',root.roster,text,selected,row);
 }
}
