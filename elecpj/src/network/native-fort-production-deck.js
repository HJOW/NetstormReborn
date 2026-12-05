// Native 저장의 현재 Player Deck/공장 제품 갱신을 World 없이 같은 장기 메모리에 연결한다.
import {currentAllocationBytes} from '../../../webpj/www/core/current-allocation-bytes.js';
import {NativeFortContentCursor} from './native-fort-save-cursors.js';

// 실제352BYTE 블록의 개수/가중합 DWORD와 원문 항목5BYTE의 폭이다.
const COUNT=0x14c,TOTAL=0x150,ENTRY=5;
// 현재 선택 필드의 지정 폭만 little endian으로 읽는다.
function read(bytes,at,width=4) { if(at<0||at>bytes.length||width>4||width>bytes.length-at)throw new RangeError('Native Deck 선택 필드의 물리 범위');let value=0;for(let byte=0;byte<width;byte++)value|=bytes[at+byte]<<(byte*8);return value>>>0; } // 이웃 필드를 섞지 않는다.
// 현재 선택 필드의 지정 폭만 저장한다.
function write(bytes,at,value,width=4) { if(at<0||at>bytes.length||width>4||width>bytes.length-at)throw new RangeError('Native Deck 선택 쓰기의 물리 범위');for(let byte=0;byte<width;byte++)bytes[at+byte]=(value>>>(byte*8))&255; } // 낮은 BYTE부터 쓴다.
// signed count의 음수를 정상화하지 않고 실제 항목 주소가 선택된 때만 거부한다.
function entry(index,field=0) { if(index<0)throw new RangeError('Native Deck 선택된 음수 주소의 물리 범위');return index*ENTRY+field; }
// BYTE의 원본 signed char 확장이다.
function signed(value) { return value<<24>>24; }

// 모든 참조는 한 동기 저장보다 오래 살아야 하며 임시 RawProductionDeck 소유자/소멸을 만들지 않는다.
export class NativeFortProductionDeck {
    #client;#storage;#game;#players;#restrictions;#contentType; // 같은 Client/Pool/Player/금지표와 현재 Content TYPE getter다.
    // caller가 CPP와 같은 실제 장기 참조를 명시하며 constructor는 할당/갱신을 수행하지 않는다.
    constructor(client,storage,game,players,restrictions,contentType) { this.#client=client;this.#storage=storage;this.#game=game;this.#players=players;this.#restrictions=restrictions;this.#contentType=contentType; }
    // 현재 Client 중앙 진단이 정상 복귀하면 다음 원문 위치로 이어진다.
    #assert(expression,line,file='\\Ns\\O\\Deck.cpp') { this.#storage.assertDisplay(expression,file,line); }
    // DWORD SID를 먼저 WORD로 자르지 않고 실제 선택된 슬롯에서 읽는다.
    #raw(sid) { sid>>>=0;if(sid>=this.#storage.pool.capacity||sid>65535)throw new RangeError('Native Deck의 DWORD SID 물리 범위');return this.#storage.pool.slot(sid); }
    // 현재 Player+68의 실제 토큰을 빌리며 최초 선택에서만 공통 할당 입력을 사용한다.
    get(owner) { return this.#players.productionDeckMemory().get(this.#players.records(),owner>>>0,currentAllocationBytes); }
    // 같은 장기352BYTE 할당을 반납 없이 빌린다.
    bytes(token) { return this.#players.productionDeckMemory().bytes(token); }
    // 반복 조건도 현재 개수 DWORD를 signed로 다시 읽는다.
    count(token) { return read(this.bytes(token),COUNT)|0; }
    // 현재 개수/진단/원문 필드 쓰기 뒤 현재 가중합과 개수를 갱신한다.
    append(token,type) {
        type>>>=0;for(let index=0;index<this.count(token);index++)if(read(this.bytes(token),entry(index),1)===type)this.#assert('entry[i].type != type',100); // 중복 진단 뒤 현재 개수를 다시 읽는다.
        if(this.count(token)>=66)this.#assert('totalEntries < MAX_ENTRIES',0x66);const at=entry(this.count(token));write(this.bytes(token),at+2,1,1);write(this.bytes(token),at,type,1);write(this.bytes(token),at+1,1,1);write(this.bytes(token),at+3,255,1);write(this.bytes(token),at+4,0,1);
        if((type&255)!==type)this.#assert('type==_type',0x2d);if(read(this.bytes(token),at+1,1)!==1)this.#assert('chance==_chance',0x2e);if(signed(read(this.bytes(token),at+2,1))!==1)this.#assert('power==_power',0x2f);if(read(this.bytes(token),at+3,1)!==255)this.#assert('numRemaining==_numRemaining',0x30);write(this.bytes(token),TOTAL,read(this.bytes(token),TOTAL)+1);write(this.bytes(token),COUNT,read(this.bytes(token),COUNT)+1);
    }
    // 첫 현재 타입 일치의 signed power를 복구/증가하고 없으면 원문 추가를 수행한다.
    activate(token,type) { type>>>=0;for(let index=0;index<this.count(token);index++){const at=entry(index);if(read(this.bytes(token),at,1)!==type)continue;if(signed(read(this.bytes(token),at+2,1))<0)write(this.bytes(token),at+2,0,1);write(this.bytes(token),at+2,read(this.bytes(token),at+2,1)+1,1);return;}this.append(token,type); } // 각 반복 조건에서 현재 count를 조회한다.
    // 현재 TYPE 진단 뒤 실제 금지 DWORD를 읽고 범위가 잘못된 주소를0으로 채우지 않는다.
    allowed(type) { type|=0;const types=this.#storage.types;if(type<1||type>=types.length)this.#assert('typeNum > 0 && typeNum < numTypes',0x1d,'\\Ns\\O\\Totalmade.cpp');if(type<=0||type>=this.#storage.types.length)return false;if(type>=this.#restrictions.length)throw new RangeError('Native Deck 금지 DWORD의 실제 물리 범위');return this.#restrictions[type]===0; }
    // mode0은 현재 제품/허용표를 조회하지만 허용 결과로 Deck 활성화를 생략하지 않는다.
    factoryProducts(factory,token) {
        const raw=this.#raw(factory),type=raw[10],types=this.#storage.types;if(type>=types.length)throw new RangeError('Native Deck Factory 현재 TYPE 물리 범위');if(!(types[type].flags1&0x04000000))return;const table=read(raw,0);if(table!==0x509148&&table!==0x509210)throw new Error('Native Fort 생산의 현재 Factory 가상+b4 미연결');let remaining=(raw[11]>>>5)+2;const seen=new Uint32Array(255),cursor=new NativeFortContentCursor(this.#storage,this.#game,factory,this.#contentType);
        for(;cursor.current();cursor.next()){const item=this.#raw(cursor.current());if(!(item[20]&0x10))continue;const kind=read(item,18,2);if(kind>=this.#storage.types.length)throw new RangeError('Native Fort 제품의 선택 TYPE 물리 범위');this.allowed(kind|0);if(token)this.activate(token,kind);if(kind>=seen.length)throw new RangeError('Native Fort 제품의 원문255DWORD 중복표 물리 범위');if(!seen[kind]){remaining=(remaining-1)|0;seen[kind]=1;}} // 선행 next와 각 후보의 현재 flags/kind를 사용한다.
        void remaining; // 원문의 mode0 반환 계산은 게임 효과를 추가하지 않는다.
    }
    // 현재 Deck 개수·공장 목록·설정·허용표를 원문 위치에서 읽고 압축/합계를 저장한다.
    refresh(owner) {
        owner>>>=0;const token=this.get(owner),s=this.#storage,game=this.#game;if(!s.ownerMode.fort&&!s.ownerMode.battle)this.#assert('inFortMode || inBattleMode',0x14b);if(!s.links.mission&&game.fullDeck().value)return;
        for(let index=0;index<this.count(token);index++)write(this.bytes(token),entry(index,2),255,1); // 기존 power만 -1로 표시한다.
        write(this.bytes(token),TOTAL,0);if(this.#client.configuration().getInt('getTeleportTechFree'))this.activate(token,game.gameAux().freeTechnologyType);const factories=s.postPopState.currentFactories();
        for(let index=0;index<(factories.readCount()|0);index++){const count=factories.readCount()|0;let number=0;if(count){const selected=index%count,physical=factories.storage();if(selected<0||selected>=physical.length)throw new RangeError('Native Fort Factory 현재 목록의 물리 범위');number=physical[selected]>>>0;}const raw=this.#raw(number);if(raw[34]!==owner)continue;const type=raw[10];if(type>=s.types.length)throw new RangeError('Native Fort Factory 현재 TYPE 물리 범위');if(!(s.types[type].flags2&0x200))this.factoryProducts(number,token);else if(this.allowed(game.gameAux().templeProductType|0))this.activate(token,game.gameAux().templeProductType);} // 반복 조건과 modulo 위치의 현재 count를 따로 읽는다.
        let removed=0;
        for(let index=0;index<this.count(token);index++){const source=entry(index),destination=entry(index-removed),bytes=this.bytes(token);if(source>bytes.length||bytes.length-source<5||destination>bytes.length||bytes.length-destination<5)throw new RangeError('Native Fort Deck 압축의 항목 물리 범위');const saved=bytes.slice(source,source+5);bytes.set(saved,destination);if(signed(bytes[source+2])<0)removed++;} // 먼저 같은5BYTE를 복사한 뒤 원래 power를 판정한다.
        write(this.bytes(token),COUNT,read(this.bytes(token),COUNT)-removed);let total=0;const count=this.count(token);
        for(let index=0;index<count;index++){const bytes=this.bytes(token),at=entry(index);if(at>bytes.length||bytes.length-at<3)throw new RangeError('Native Fort Deck 가중합의 항목 물리 범위');if(signed(bytes[at+2])>0)total=(total+bytes[at+1])>>>0;} // 최종 합산은 시작 당시 count만 고정한다.
        write(this.bytes(token),TOTAL,total);
    }
}
