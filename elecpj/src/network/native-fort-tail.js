// Native 저장 후단의 Money/Mission/Badges를 같은 Client 전역과 고정 stream에 연결한다.
import {saveFortMoney} from '../../../webpj/www/core/raw-fort-money-save.js';
import {saveFortMission,FORT_MISSION_SAVE_ASSERTION} from '../../../webpj/www/core/raw-fort-mission-save.js';
import {saveFortBadges,readFortBadgeCount,FORT_BADGES_SAVE_ASSERTION} from '../../../webpj/www/core/raw-fort-badges-save.js';
import {NativeFortSnapshotStreams} from './native-fort-snapshot-streams.js';

// 현재 Guide runtime의 기존 서비스와 동일한 원문 이름 BYTE·토큰/필드 조회 장치다.
export function makeNativeFortMissionSaveHooks(readRuntime) {
    return{current:()=>readRuntime()?.saveToken??0,name:()=>{const runtime=readRuntime();if(!runtime)throw new Error('현재 Mission 없는 이름 물리 접근');return Uint8Array.from([...Array.from(runtime.init.name,(letter)=>letter.charCodeAt(0)&255),0]);},
        field:(token,offset)=>{const runtime=readRuntime();if(!runtime||token!==runtime.saveToken)throw new Error('선택 Mission의 저장 수명 만료');if(offset===0x58)return runtime.state.sequence>>>0;if(offset===0x54)return runtime.state.flags>>>0;throw new RangeError('Mission 저장의 실제 필드 범위');}};
}

// 전체 Native 부모가 만든 같은 streams와 Mission 읽기 callback도 빌릴 수 있다.
export class NativeFortTail {
    #client;#streams;#mission; // 현재 Client와 이 동기 호출의 고정 stream·값으로 복제한 원문 callback 표다.
    // 생성 자체는 현재 Mission/난수/Badges 장부를 조회하거나 새 Client 전역을 만들지 않는다.
    constructor(client,templates,mission={}, {streams=new NativeFortSnapshotStreams(templates)}={}) { this.#client=client;this.#streams=streams;this.#mission={...mission}; }
    // 실제 현재 표시 장치의 정상 복귀 뒤 원문 부모가 현재 값을 다시 읽는다.
    #assert(expression,line,file='\\Ns\\O\\Template.cpp') { this.#client.surfaceStorage().assertDisplay(expression,file,line); }
    // 부모가 만든 같은 stream에 실제 단일 게임 난수의 Money4BYTE를 저장한다.
    money(stream) { saveFortMoney(stream,this.#client.randomGlobals().game,(token,bytes)=>this.#streams.write(token,bytes)); }
    // 현재 Mission을 이름 뒤 다시 선택하고 Native 이름 진단과 고정 일반 writer를 연결한다.
    mission(stream) { saveFortMission(stream,{...this.#mission,write:(token,bytes)=>this.#streams.write(token,bytes),assertion:(reason)=>{if(reason!==FORT_MISSION_SAVE_ASSERTION.nullName)throw new Error('Native Fort Mission의 미등록 진단');this.#assert('s',0x9b);}}); }
    // 현재 Client의 같은6160BYTE 장부를 getter 호출 위치마다 읽는다.
    badges(slot) { slot>>>=0;saveFortBadges(slot,{manager:(selected)=>this.#streams.manager(selected),create:(manager,name)=>this.#streams.create(slot,manager,name),access:(token,operation)=>this.#streams.access(token,operation),count:(type)=>readFortBadgeCount(this.#client.fortBadges().records(),type),assertion:(reason)=>{if(reason===FORT_BADGES_SAVE_ASSERTION.missingTemplate)this.#assert('tm',0x412);else if(reason===FORT_BADGES_SAVE_ASSERTION.writeCapacity)this.#assert('pos+length <= alloc',0x24,'c:\\ns\\o\\memstream.h');else throw new Error('Native Fort Badges의 미등록 진단');}}); }
    // 원문 전체 부모의 Money Create와 실제 같은 자식 본문을 독립 호출에도 제공한다.
    saveMoney(slot) { slot>>>=0;const stream=this.#streams.create(slot,this.#streams.manager(slot),'Money');this.money(stream); }
    // Mission Create 직전의 현재 manager 진단을 지키고 비활성 Mission도 빈 섹션을 만든다.
    saveMission(slot) { slot>>>=0;if(!this.#streams.manager(slot))this.#assert('tm',0x1e8);const stream=this.#streams.create(slot,this.#streams.manager(slot),'Mission');this.mission(stream); }
}
