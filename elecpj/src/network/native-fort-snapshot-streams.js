// NoWorld Native snapshot의 현재 Template/State와 한 동기 호출의 고정 stream 반환 수명을 연결한다.
import {RawPlayerTemplateState,PLAYER_TEMPLATE_STATE_ASSERTION as ASSERTION} from '../../../webpj/www/core/raw-player-template-state.js';
import {currentAllocationBytes} from '../../../webpj/www/core/current-allocation-bytes.js';

// 현재 Client 중앙 진단에 원문 식/파일/줄을 그대로 넘기고 정상 복귀를 허용한다.
function reportState(storage,kind) {
    let expression='tm',line=0x1fc;
    if(kind===ASSERTION.dotFileName){expression="tm->fileName[0] != '.'";line=0x1c1;}else if(kind===ASSERTION.mineTransientFlag){expression='0';line=0x1c3;}else if(kind===ASSERTION.inMissionSave){expression='!inMission';line=0x1c6;}else if(kind===ASSERTION.missingNotifyTemplate)line=0x1c7;
    storage.assertDisplay(expression,'\\Ns\\O\\Template.cpp',line);
}
// 같은 Template9의 순수 State view다. 기본 할당 입력은 공통 웹 적응을 쓰고 검사는 명시 입력을 줄 수 있다.
export function makeNativeFortTemplateState(client,templates,{allocationBytes=currentAllocationBytes}={}) {
    if(!templates)throw new Error('Native State Get의 실제 Template owner 미설치');const storage=client.surfaceStorage();
    const state=new RawPlayerTemplateState(templates.headers(),(slot)=>templates.selectState(slot),(slot)=>templates.name(slot),{get value(){return storage.links.mission;}},(kind)=>reportState(storage,kind));
    state.bindInitialization({bytes:(_slot,bytes)=>allocationBytes(bytes),replace:(slot,bytes)=>templates.initializeState(slot,bytes)});state.bindMinimumSize((slot,minimum)=>templates.ensureStateSize(slot,minimum));return state;
}

// 현재 manager 별칭과 Create/Select가 반환한 동일 stream을 동기 저장 복귀까지 보관한다.
export class NativeFortSnapshotStreams {
    #templates;#streams=[]; // 같은 장기 Template와 이 호출에 발급된 반환값의 독립 사본이다.
    // 소유권/World/loaded를 변경하지 않으며 실제 선택 효과는 각 메서드에서만 진행한다.
    constructor(templates) { this.#templates=templates; }
    // signed 고정 슬롯의 현재 첫 DWORD를 매번 조회한다.
    manager(slot) { slot|=0;if(slot<0||slot>=9)throw new RangeError('Native Fort Template9 선택 물리 범위 부족');const bytes=this.#templates.headers();return new DataView(bytes.buffer,bytes.byteOffset+slot*20,4).getUint32(0,true); }
    // 비영 실제 반환만 기억하며 외부에서 반환 객체를 바꿔도 보관한 값은 유지한다.
    remember(stream) { if(!stream.manager||!stream.section)return 0;this.#streams.push({...stream});return this.#streams.length; }
    // 원래 반환 수명의 값 사본을 돌려주며 현재 manager/current로 바꾸지 않는다.
    resolve(token) { token>>>=0;if(!token||token>this.#streams.length)throw new RangeError('Native Fort 저장의 선택 stream 물리 범위 부족');return {...this.#streams[token-1]}; }
    // 고정 this 슬롯의 현재 manager와 선택 인자의 별칭만 검사한다.
    checkManager(slot,manager) { if((manager>>>0)!==this.manager(slot))throw new Error('Native Fort 고정 슬롯 현재 manager 불일치'); }
    // 현재 고정 manager에 새 섹션을 만들고 실제 반환 수명만 발급한다.
    create(slot,manager,name) { this.checkManager(slot,manager);return this.remember(this.#templates.createSection(slot,name)); }
    // 일반 writer는 발급 때 보관한 같은 stream을 사용한다.
    write(token,bytes) { this.#templates.writeSection(this.resolve(token),bytes); }
    // 인라인 writer도 같은 필드/버퍼를 동기 operation에 빌린다.
    access(token,operation) { this.#templates.accessSection(this.resolve(token),operation); }
}
