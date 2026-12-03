// Root 문자열 표의 순서·대소문자/체크섬·세미콜론 행 연산이다. 근거: cpppj/src/root/ServerList.cpp.

// string은 UTF-8, wire는 raw BYTE로 첫NUL까지만 빌린다. 소유하는 caller는 명시 복사한다.
function cstring(input) { const bytes=typeof input==='string'?new TextEncoder().encode(input):input;if(!(bytes instanceof Uint8Array))throw new TypeError('R 서버 목록 실제 문자열 BYTE 필요');const end=bytes.indexOf(0);return bytes.subarray(0,end<0?bytes.length:end); }
// 현재 서버 CRT의 C locale256BYTE 관측과 같은 ASCII 소문자 변환이다. 상위BYTE는 그대로 둔다.
export function lowerRootServerBytes(input) { return Uint8Array.from(cstring(input),(byte)=>byte>=65&&byte<=90?byte+32:byte); }
// MSVC 실제 atoi14관측의 signed LONG 포화를 유지한다. 웹 ConfigParseLong의 모듈러 변환과 다르다.
export function parseRootServerInteger(input) {
    const bytes=cstring(input);let at=0,negative=false,value=0n;
    // 현재 CRT 공백6종만 건너뛴다.
    while(at<bytes.length&&(bytes[at]===32||(bytes[at]>=9&&bytes[at]<=13)))at++;
    if(bytes[at]===43||bytes[at]===45){negative=bytes[at]===45;at++;}
    // 첫 비숫자에서 멈추며 최대79BYTE도 부동소수 정밀도를 잃지 않는다.
    while(at<bytes.length&&bytes[at]>=48&&bytes[at]<=57){value=value*10n+BigInt(bytes[at]-48);at++;}
    if(negative)value=-value;return Number(value>2147483647n?2147483647n:value< -2147483648n?-2147483648n:value);
}
// 지정 출력 전체를 지우고 마지막NUL 한BYTE를 남기는 원문 고정 폭 캡처다.
function capture(output,text) { if(output===null||output===undefined)return;if(!(output instanceof Uint8Array))throw new TypeError('R 서버 목록 실제 출력 BYTE 필요');if(!output.length)return;output.set(text.subarray(0,output.length-1));output[Math.min(output.length-1,text.length)]=0; }
// 같은 BYTE 문자열의 전체/부분 일치다. partial은 빈 needle도 첫 현재 행에 일치한다.
function contains(haystack,needle,partial) {
    if(!partial&&haystack.length!==needle.length)return false;
    // 원문 strstr/strcmp처럼 현재 문자열의 순서상 첫 위치를 선택한다.
    for(let at=0;at<=(partial?haystack.length-needle.length:0);at++){
        let same=true;
        // 실제 raw BYTE를 비교하며 Unicode 대소문자/정규화는 적용하지 않는다.
        for(let byte=0;byte<needle.length;byte++)if(haystack[at+byte]!==needle[byte]){same=false;break;}
        if(same)return true;
    }
    return false;
}
//78+78BYTE 이름/설명과 signed 정수를 원문의 세미콜론 행으로 소유한다.
function row(name,description,value) { const integer=new TextEncoder().encode(String(value|0)),bytes=new Uint8Array(name.length+description.length+integer.length+2);bytes.set(name);bytes[name.length]=59;bytes.set(description,name.length+1);bytes[name.length+1+description.length]=59;bytes.set(integer,name.length+description.length+2);return bytes; }

// 같은 options.rootServersChecksum 참조·이름 고리·파일 storage를 빌린다. 생성은 IO 없이20칸/flags7이다.
export class RootServerList {
    // 논리 확장 capacity는 실제 JS allocator 크기/포인터 ABI와 구별한다.
    flags=7;capacity=20;
    // 실제 현재 순서의 독립 문자열과 외부 checksum/파일 이름·장치를 보관한다.
    #entries=[];_options;_names;_storage;_files;
    // 파일 메서드는 후속 실제 파일 장치를 선택할 때만 요구한다.
    constructor(options,names,storage,files) { this._options=options;this._names=names;this._storage=storage;this._files=files;options.rootServersChecksum=0; }
    // flags/capacity는 그대로 두고 현재 문자열/체크섬만 비운다.
    clear() { this.#entries.length=0;this._options.rootServersChecksum=0; }
    // 현재 행의 raw BYTE를 읽기 전용으로 빌린다. Add는 정체성을 보존하며 교체/삭제 후 재사용하지 않는다.
    entry(index) { return Number.isInteger(index)&&index>=0&&index<this.#entries.length?this.#entries[index]:null; }
    // 실제 현재 행 수다. 파일/목록 성공 상태와 혼용하지 않는다.
    count() { return this.#entries.length; }
    // 전체 조회는 양쪽 case2를, 부분 조회는 저장된 행만 소문자로 바꾸는 원문 비대칭을 유지한다.
    find(text,partial=false) {
        const needle=cstring(text);
        // 현재 순서에서 첫 일치만 반환한다.
        for(let index=0;index<this.#entries.length;index++){const current=this.#entries[index],selected=this.flags&2?lowerRootServerBytes(current):current,target=!partial&&(this.flags&2)?lowerRootServerBytes(needle):needle;if(contains(selected,target,partial))return index;}
        return -1;
    }
    // 중복 검사 전에 논리20→30→45 확장을 수행한다. 기본 Add는 체크섬을 자동 갱신하지 않는다.
    add(text,recalculate=false) { if(this.#entries.length>=this.capacity){const grown=this.capacity+Math.floor(this.capacity/2);if(grown>2147483647)throw new RangeError('R 서버 목록 논리 capacity의 signed DWORD 범위');this.capacity=grown;}if((this.flags&4)&&this.find(text)>=0)return false;this.#entries.push(cstring(text).slice());if(recalculate)this.recalculate();return true; }
    // 첫 일치를 제거해 순서를 당기며 재계산 요청은 삭제 여부와 무관하게 실행한다.
    remove(text,recalculate=false) { const index=this.find(text);if(index>=0)this.#entries.splice(index,1);if(recalculate)this.recalculate(); }
    // 현재 유효 행만 바꾸며 중복/체크섬 자동 수정을 추가하지 않는다.
    replace(index,text) { if(this.entry(index))this.#entries[index]=cstring(text).slice(); }
    // 구분자/NUL 없이 unsigned BYTE+1을 DWORD로 합산한다.
    recalculate() {
        this._options.rootServersChecksum=0;
        // 각 현재 행의 실제 C문자열 바이트를 순서대로 더한다.
        for(const entry of this.#entries){
            // 각 unsigned 바이트+1을 원문의 DWORD 모듈러 합으로 누적한다.
            for(const byte of entry)this._options.rootServersChecksum=(this._options.rootServersChecksum+byte+1)>>>0;
        }
        return this._options.rootServersChecksum;
    }
    // 각 행의 strlen+separator를 lowDWORD로 더한 뒤 signed int로 반환한다.
    bufferLength(separatorBytes) { let count=0;for(const entry of this.#entries)count=(count+entry.length+(separatorBytes>>>0))>>>0;return count|0; }
    // 선택 출력부터0으로 쓰고 실제 두 세미콜론/79BYTE atoi 캡처를 처리한다.
    static parseRow(input,name=null,description=null,value=null) {
        name?.fill(0);description?.fill(0);if(value!==null)value.value=0;const bytes=cstring(input),first=bytes.indexOf(59);if(first<0)return;const second=bytes.indexOf(59,first+1);capture(name,bytes.subarray(0,first));capture(description,bytes.subarray(first+1,second<0?bytes.length:second));if(value!==null&&second>=0)value.value=parseRootServerInteger(bytes.subarray(second+1,second+80));
    }
    // 범위 밖이면 caller의 기존 출력도 그대로 둔다.
    decode(index,name=null,description=null,value=null) { const current=this.entry(index);if(current)RootServerList.parseRow(current,name,description,value); }
    // 소문자 이름 부분검색·새 행 재계산과 기존 행의 stale checksum을 보존한다.
    upsert(input,preserveValue=false) { const name=new Uint8Array(79),description=new Uint8Array(79),value={value:0};RootServerList.parseRow(input,name,description,value);const lowered=lowerRootServerBytes(name),index=this.find(lowered,true);if(index<0){this.add(row(lowered,cstring(description),value.value),true);return;}const previous={value:0};this.decode(index,null,null,previous);this.replace(index,row(lowered,cstring(description),preserveValue?previous.value:value.value)); }
    // 기존 이름/설명을78BYTE 고정 캡처한 뒤 false Upsert로 새 정수를 반영한다.
    setValue(index,value) { if(!this.entry(index))return;const name=new Uint8Array(79),description=new Uint8Array(79);this.decode(index,name,description);this.upsert(row(cstring(name),cstring(description),value),false); }
    // 메인 감시가 같은 실제 현재 표를 다시 읽도록 callback만 설치한다. 생성 시 IO가 없다.
    bind(hooks) { hooks.reloadRootServers=()=>this.reload(); }
    // 실제 파일 부모가 주입한 같은 목록의 읽기/쓰기만 실행한다. 누락을 빈 성공으로 바꾸지 않는다.
    reload() { if(typeof this._files?.reload!=='function')throw new Error('R 서버 목록 실제 파일 부모 미연결');return this._files.reload(this); }
    // 사용자 Saves 쓰기는 설치 입력 존재와 별개이며 실제 파일 부모가 수행한다.
    save() { if(typeof this._files?.save!=='function')throw new Error('R 서버 목록 실제 파일 부모 미연결');return this._files.save(this); }
}
