// NoWorld 저장의 종속 내용물과 청크 공간 검색을 같은 현재 장기 물리에서 독립 cursor로 진행한다.
import {RawSquidFinder} from '../../../webpj/www/core/raw-squid-finder.js';
import {RawCursorPosition} from '../../../webpj/www/core/raw-cursor-position.js';
import {RawCarrierDropPoint} from '../../../webpj/www/core/raw-carrier-drop-point.js';
import {fortSaveCoordinate} from '../../../webpj/www/core/raw-fort-object-save.js';

// 현재 비정렬 WORD의 두 BYTE만 읽는다.
function word(raw,at) { return raw[at]|raw[at+1]<<8; }
// 같은 현재 Content TYPE getter와 Pool/권한을 빌리며 생성에서 첫 후보까지 진행한다.
export class NativeFortContentCursor {
    #storage;#game;#type;#current=0;#next=0;#visited=new Set(); // 장기 참조와 이 cursor의 현재/미리 읽은 다음·순환 표식이다.
    // type은 CPP Storage::ContentType의 현재 getter다. 실제 Client는 같은 finder DWORD를 명시 연결한다.
    constructor(storage,game,parent,type) {
        this.#storage=storage;this.#game=game;this.#type=type;const raw=this.#raw(parent);
        if(this.#game.finder.currentChecking&&(raw[11]&2)&&!this.#game.finder.currentBoss)storage.assertDisplay('!p.isDead() || boss || yesIKnowThatIShouldntLookInsideMyselfDuringADestroy','\\Ns\\O\\Squidfinder.cpp',0x13c);
        this.#next=word(this.#raw(parent),6);this.next();
    }
    // DWORD SID를 먼저 WORD로 자르지 않고 선택된 실제 Pool에서만 읽는다.
    #raw(sid) { sid>>>=0;if(sid>=this.#storage.pool.capacity||sid>65535)throw new RangeError('Native Fort 내용물 finder의 실제 SID 물리 범위');return this.#storage.pool.slot(sid); }
    // 후보나 next를 다시 읽지 않고 마지막 Begin/Next의 현재 DWORD만 돌려준다.
    current() { return this.#current; }
    // 후보의 next를 반환 전에 저장하고 현재 Content TYPE는 매 후보마다 읽는다.
    next() {
        this.#current=0;
        while(this.#next){const selected=this.#next;if(this.#visited.has(selected))throw new Error('Native Fort 내용물 finder의 종속 순환');this.#visited.add(selected);const raw=this.#raw(selected);this.#next=word(raw,4);if(raw[10]===this.#type()){this.#current=selected;return;}} // 다른 TYPE와 free/dead/void를 새 자격으로 거르지 않는다.
    }
}

// 청크 한 번의 실제 경계 변환/Pool·Hash·TYPE finder와 현재 SID만 보관한다.
export function makeNativeFortChunkCursor(storage,area) {
    const finder=new RawSquidFinder(storage.pool,storage.hash,storage.types),lower=RawCursorPosition.truncatePoint([area.left,area.top]),upper=RawCarrierDropPoint.snap([area.right,area.bottom]);let current=finder.begin({left:fortSaveCoordinate(lower[0]),top:fortSaveCoordinate(lower[1]),right:fortSaveCoordinate(upper[0]),bottom:fortSaveCoordinate(upper[1])},0);
    return{current:()=>current,next:()=>{current=finder.next();}};
}
