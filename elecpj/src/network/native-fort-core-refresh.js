// 현재 Core 포인터와 기술/다이스 하한 갱신을 같은 장기 Player/Pool의 순수 부모에 연결한다.
import {refreshPlayerCore} from '../../../webpj/www/core/raw-player-core-refresh.js';
import {NativeFortContentCursor} from './native-fort-save-cursors.js';
import {NativeFortSaveVirtual} from './native-fort-save-virtual.js';
import {NativeFortContents} from './native-fort-contents.js';
// 같은 실제50BYTE Pool의 주소 계산을 나타내는 opaque32 기준이며 별도 물리를 만들지 않는다.
const POOL_BASE=0x12000000;

// 동기 저장 호출이 보유한 실제 물리만 빌리며 현재 Core/Player를 새 사본으로 바꾸지 않는다.
export class NativeFortCoreRefresh {
    #storage;#game;#core;#contents;#virtual; // 같은 현재 저장소/게임/Core 조회와 기술·가상 Count 장치다.
    // 기본 장치도 같은 실제 소유자에서 만들며 생성 자체로 조회/저장 효과를 수행하지 않는다.
    constructor(storage,game,players,core,templates,{contents=new NativeFortContents(storage,game,players,templates),virtual=new NativeFortSaveVirtual(storage,game.gameAux())}={}) { this.#storage=storage;this.#game=game;this.#core=core;this.#contents=contents;this.#virtual=virtual; }
    // 현재 실제 전체 Pool 뷰를 빌린다. bytes()의 읽기 사본으로 객체 정체성을 바꾸지 않는다.
    #pool() { const pool=this.#storage.pool,first=pool.capacity?pool.physical(0):new Uint8Array();return{bytes:new Uint8Array(first.buffer,first.byteOffset,pool.capacity*50),address:POOL_BASE,capacity:pool.capacity}; }
    // 실제 현재 Core getter·기술 cursor·TYPE/소유자와 가상 Count를 원문의 읽기 위치에서 선택한다.
    refresh() {
        const storage=this.#storage,game=this.#game;
        refreshPlayerCore({core:()=>this.#core.read(game.player,Number(Boolean(storage.ownerMode.challenge)),{assertion:(line)=>storage.assertDisplay('_myCoreData == &lastKnownCoreData','\\Ns\\O\\Player.cpp',line)}),technologyParent:()=>this.#contents.currentTechnology(),begin:(parent)=>{const cursor=new NativeFortContentCursor(storage,game,parent,()=>game.finder.containedType);return{current:()=>cursor.current(),next:()=>cursor.next()};},pool:()=>this.#pool(),
            technologyBit:(type)=>{if(type>=storage.types.length)throw new RangeError('Native Fort Core의 현재 TYPE 기술 bit 물리 범위');return storage.types[type].techBitIndex;},playerType:()=>game.gameAux().daisType,owner:()=>game.player.battleOwner,
            level:(form)=>{const pool=this.#pool(),number=(form.address-POOL_BASE)/50;if(form.address<POOL_BASE||!Number.isInteger(number)||number>=pool.capacity||form.bytes.length!==50||form.bytes.buffer!==pool.bytes.buffer||form.bytes.byteOffset!==pool.bytes.byteOffset+number*50)throw new RangeError('Native Fort Core 가상 Count의 실제 객체 정체성');return this.#virtual.level(number)|0;},assertion:(line)=>storage.assertDisplay('techBitIndex >= 0 && techBitIndex < 32','\\Ns\\O\\Ch.cpp',line)});
    }
}
