// Native 현재 Fort 이름의 장치를 같은 원문 부모·실제 Template/설정과 선택 작업 namespace에 연결한다.
import {setCurrentFortName} from '../../../webpj/www/core/raw-fort-current-name.js';
import {encodeOriginalText,decodeWindows1252} from '../../../webpj/www/assets/text-encoding.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {currentAllocationBytes} from '../../../webpj/www/core/current-allocation-bytes.js';
import {normalizeEditorGamePath} from '../../../webpj/www/editor/editor-fort-file-devices.js';
// 실제 NUL 앞 BYTE만 빌리며 없는 종료를 빈 이름으로 바꾸지 않는다.
function terminated(bytes) { const end=bytes.indexOf(0);if(end<0)throw new RangeError('Native Fort 이름 장치의 NUL 물리 범위');return bytes.subarray(0,end); }
// 고정 크기 지역 scratch의 미작성 입력 정책을 기존 Client 할당 장치에 맡긴다.
function scratchBytes() { const bytes=new Uint8Array(256);currentAllocationBytes(bytes);return bytes; }
// 원문 UTF-8 경로 문자열을 NUL 포함 같은 BYTE로 전달한다.
function pathBytes(value) { return new TextEncoder().encode(value+'\0'); }
// CRT 비교는 UTF-8 해독/Unicode 접기 없이 원문 ASCII BYTE만 접는다.
function pathKey(bytes) { return String.fromCharCode(...terminated(bytes)).replace(/[A-Z]/gu,(letter)=>letter.toLowerCase()); }

// 인자 없는 PathSpec 조회가 끝난 뒤에만 선택 장치를 요구하며 다시 빈 이름을 검사하지 않는다.
export function selectConfiguredNewFort(data,select) { const name=data.pathSpec('newFort');if(typeof select!=='function')throw new Error('기본 Fort의 실제 전체 이름 선택 장치 미연결');select(name); }
// 자기 owner 진단 뒤 현재 이름과 signed owner 문자열로 같은 BattleFortSpec을 조회한다.
export function selectRemoteFortPath(names,data,owner,localOwner,assertion) {
    owner>>>=0;localOwner>>>=0;if(owner===localOwner){if(typeof assertion!=='function')throw new Error('원격 Fort의 자기 owner 진단 미연결');assertion('playerId != myPlayerId()');}const current=displayTextCodec.decode(terminated(names.currentBytes()));return data.pathSpec('BattleFortSpec',current,String(owner|0));
}

// 네 장기 소유자와 실제 동기 경계만 빌리며 Session/World나 새 이름 버퍼를 만들지 않는다.
export class NativeFortCurrentNameDevices {
    #names;#templates;#data;#globals;#hooks;#work;#resolve; // 같은 물리와 CPP 값형 callback 표 및 선택 작업 경로 장치다.
    // dirty는 같은 Client 목록의 실제 DWORD 상자여야 한다. 생성은 조회/저장을 실행하지 않는다.
    constructor(names,templates,data,globals,hooks,work=null,resolve=null) {
        if(globals.dirty!==names.catalogDirty())throw new Error('Native Fort 이름과 목록의 dirty 물리 불일치');this.#names=names;this.#templates=templates;this.#data=data;this.#globals={...globals};this.#hooks={...hooks};this.#work=work;this.#resolve=resolve;
    }
    // 현재 지정9슬롯의 실제20BYTE 헤더만 빌린다.
    #header(slot) { slot>>>=0;if(slot>=9)throw new RangeError('Native Fort 이름의 Template9 물리 범위');return this.#templates.headers().subarray(slot*20,slot*20+20); }
    // 사용자 문자열은 원문 좁은 표시 부호화와 NUL로 한 번만 변환한다.
    set(value) { const bytes=encodeOriginalText(value),source=new Uint8Array(bytes.length+1);source.set(bytes);this.setBytes(source); }
    // 같은 입력 주소/명시 scratch로 원래 Snapshot·파일명·Notify·삭제·제목·설정 순서를 수행한다.
    setBytes(value,scratch=scratchBytes()) {
        const names=this.#names,templates=this.#templates,data=this.#data,source=this.#globals,work=this.#work,globals={owner:source.owner,fort:source.fort,editor:source.editor,mission:source.mission,get dirty(){return source.dirty.value;},set dirty(value){source.dirty.value=value;}},hooks={...this.#hooks,header:(slot)=>this.#header(slot),managerName:(token)=>templates.managerBytes(token).subarray(12,268),currentName:()=>names.currentBytes(),selectFileSpec:()=>names.selectFileSpec(),
            pathSpec:(name)=>{let path=data.pathSpec(names.selectedFileSpec(),decodeWindows1252(terminated(name)));if(work)path=this.#resolve?this.#resolve(path):work.resolvePath(/^[A-Za-z]:[\\/]|^\\\\|^\//u.test(path)?path:normalizeEditorGamePath(path));return pathBytes(path);},samePath:(first,second)=>pathKey(first)===pathKey(second),deleteRequest:(path)=>{if(!work)throw new Error('현재 Fort 삭제의 실제 작업 namespace 미연결');work.remove(new TextDecoder('utf-8',{fatal:true}).decode(terminated(path)));},config:(key,bytes)=>data.set(key,displayTextCodec.decode(terminated(bytes)))};
        setCurrentFortName(value,scratch,globals,hooks);
    }
}
