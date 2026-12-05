// Native 기술과 객체가 공유하는 현재 내용물 저장을 같은 장기 Pool/TYPE/Template에 연결한다.
import {saveFortContents,FORT_CONTENT_SAVE_ASSERTION} from '../../../webpj/www/core/raw-fort-content-save.js';
import {NativeFortContentCursor} from './native-fort-save-cursors.js';
import {NativeFortSaveVirtual} from './native-fort-save-virtual.js';
import {NativeFortSnapshotStreams} from './native-fort-snapshot-streams.js';

// 전체 Native 저장 호출도 같은 인스턴스와 고정 stream 표를 빌릴 수 있는 동기 어댑터다.
export class NativeFortContents {
    #storage;#game;#players;#streams;#virtual; // 같은 장기 물리와 이 호출에만 발급된 stream 수명이다.
    // 생성은 게임 전역/권한/World를 초기화하거나 Template의 현재 섹션을 바꾸지 않는다.
    constructor(storage,game,players,templates,{streams=new NativeFortSnapshotStreams(templates),virtual=new NativeFortSaveVirtual(storage,game.gameAux())}={}) { this.#storage=storage;this.#game=game;this.#players=players;this.#streams=streams;this.#virtual=virtual; }
    // DWORD SID를 실제 물리 범위에서 검사한 뒤 현재50BYTE를 읽는다.0도 원문처럼 허용한다.
    #raw(sid) { sid>>>=0;if(sid>=this.#storage.pool.capacity||sid>65535)throw new RangeError('Native Fort 내용물의 DWORD SID 물리 범위');return this.#storage.pool.slot(sid); }
    // 현재 TYPE 세 DWORD는 CPP 값형 반환처럼 복제하며 뒤의 TYPE 조회는 다시 수행한다.
    #type(kind) { kind>>>=0;if(kind>=this.#storage.types.length)throw new RangeError('Native Fort 내용물의 현재 TYPE 물리 범위');const type=this.#storage.types[kind];return{flags1:type.flags1>>>0,contentListFlags:type.contentListFlags>>>0,containerListFlags:type.containerListFlags>>>0}; }
    // 현재 known0은 부모0이며 그 외 현재 battleOwner의 Player+9c를 같은 기록에서 조회한다.
    currentTechnology() { if(!this.#game.player.playerKnown)return 0;const records=this.#players.records(),at=(this.#game.player.battleOwner>>>0)*180+0x9c;if(at>records.length||records.length-at<4)throw new RangeError('Native Fort 현재 기술의 Player DWORD 물리 범위');return new DataView(records.buffer,records.byteOffset+at,4).getUint32(0,true); }
    // 이미 생성된 동일 stream에 독립 cursor/현재 가상 Robust를 사용해 재귀 내용물을 쓴다.
    contents(parent,stream) {
        const storage=this.#storage,game=this.#game;
        saveFortContents(parent>>>0,stream,{begin:(selected)=>{const cursor=new NativeFortContentCursor(storage,game,selected,()=>game.finder.containedType);return{current:()=>cursor.current(),next:()=>cursor.next()};},poolLimit:()=>storage.pool.capacity,robust:(selected)=>{this.#raw(selected);return Boolean(this.#virtual.contentRobust(selected));},form:(selected)=>this.#raw(selected),type:(kind)=>this.#type(kind),parentType:(selected)=>this.#type(this.#raw(selected)[10]),
            assertion:(reason)=>{if(reason===FORT_CONTENT_SAVE_ASSERTION.listFlags)storage.assertDisplay('(f.s().getListFlags() & lf) == lf','\\Ns\\O\\Template.cpp',0x116);else if(reason===FORT_CONTENT_SAVE_ASSERTION.writeCapacity)storage.assertDisplay('pos+length <= alloc','c:\\ns\\o\\memstream.h',0x24);else throw new Error('Native Fort 내용물의 미등록 진단');},access:(token,operation)=>this.#streams.access(token,operation)});
    }
    // 원문 전체 부모의 Technology 경계다.현재 기술 부모는 Create 이전에 고정한다.
    technology(slot) { slot>>>=0;if(!this.#streams.manager(slot))this.#storage.assertDisplay('tm','\\Ns\\O\\Template.cpp',0x4a6);const parent=this.currentTechnology(),manager=this.#streams.manager(slot),stream=this.#streams.create(slot,manager,'Technology');this.contents(parent,stream); }
}
