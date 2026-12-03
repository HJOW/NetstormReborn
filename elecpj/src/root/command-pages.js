// 실제 서버 템플릿의 BYTE 섹션/겹침 치환과 현재 OS 시각/존 목록을 구현한다. 근거: CommandPages.cpp.

// 현대 CPP string 입력은 UTF-8, 파일/wire 입력은 raw BYTE로 보존한다.
function rawBytes(input) { if(input instanceof RootCommandPage)return input.raw();const bytes=typeof input==='string'?new TextEncoder().encode(input):input;if(!(bytes instanceof Uint8Array))throw new TypeError('R 명령 페이지 실제 문자열 BYTE 필요');return Array.from(bytes,(byte)=>String.fromCharCode(byte)).join(''); }
// std::string 크기와 CString의 첫NUL 경계를 구별한다.
const cstring=(text)=>text.slice(0,text.indexOf('\0')<0?text.length:text.indexOf('\0'));
// 원문 검색/할당의 signed DWORD 길이를 조용히 절삭하지 않는다.
function length(text) { if(text.length>0x7fffffff)throw new RangeError('R 명령 페이지의 signed DWORD 문자열 범위');return text.length>>>0; }
// 끝NUL 위치에서는 일치 검사를 하지 않는 원문 BYTE 검색이다.
function find(source,tag,first) { length(source);if(first<0||first>source.length)throw new RangeError('R 명령 섹션 검색의 실제 문자열 범위');for(let at=first;at<source.length;at++)if(source.startsWith(tag,at))return at;return-1; }
// 선택된 실제 파일/달력 장치만 요구한다.
function need(device) { if(typeof device!=='function')throw new Error('R 명령 페이지의 선택된 실제 장치 미연결');return device; }

// 가변 std::string의 소유 BYTE를 보관한다. 첫NUL 뒤 tail도 erase/insert 후까지 유지한다.
export class RootCommandPage {
    // 내부 raw 문자열은 BYTE 하나를 JS 코드 단위 하나로 표현한다. UTF-8로 다시 디코딩하지 않는다.
    #raw;
    // 실제 파일/wire 입력을 소유하고 생성 시 IO를 하지 않는다.
    constructor(input='') { this.#raw=rawBytes(input);length(this.#raw); }
    // 내부 치환용 현재 raw std::string 값이며 primitive 사본이다.
    raw() { return this.#raw; }
    // 실제 erase/insert 쓰기를 먼저 보존하고 원문 뒤 길이 관문을 적용한다.
    assignRaw(value) { if(typeof value!=='string')throw new TypeError('R 명령 페이지 내부 BYTE 문자열 필요');this.#raw=value;length(this.#raw); }
    // 실제 wire/파일 소비자에게 현재 전체 BYTE의 소유 사본을 반환한다.
    bytes() { return Uint8Array.from(this.#raw,(character)=>character.charCodeAt(0)); }
}

// 실제 OS 달력 입력이다. 원문32비트 time/localtime 범위 실패를 임의 날짜로 바꾸지 않는다.
function currentCalendar() { const seconds=Math.trunc(Date.now()/1000);if(seconds<0||seconds>0x7fffffff)throw new RangeError('R 명령 페이지의 실제32비트 현지시각 변환 실패');const date=new Date(seconds*1000);return{weekday:date.getDay(),month:date.getMonth(),day:date.getDate(),hour:date.getHours(),minute:date.getMinutes(),second:date.getSeconds()}; }
// asctime의 영어 요일/월 이름이며 OS 사용자 표시 언어와 무관하다.
const DAYS=Object.freeze(['Sun','Mon','Tue','Wed','Thu','Fri','Sat']),MONTHS=Object.freeze(['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec']);

// 같은 현재 존 표/실제 저장소를 CCh callback보다 오래 빌린다. 생성은 파일/시계를 읽지 않는다.
export class RootCommandPages {
    // 실제 현재51칸 표/파일 장치와 선택 달력 입력이다.
    #state;#storage;#calendar;
    // calendar는 현재 OS 현지시각 필드를 반환하며 기본값은 실제 Date의32비트 초 범위다.
    constructor(state,storage,{calendar=currentCalendar}={}) { this.#state=state;this.#storage=storage;this.#calendar=calendar; }
    // 매 요청마다 세 파일을 새로 열어29BYTE get/NUL 미소비로 구분자 없이 연결한다.
    load() {
        let result='';
        // 현재 파일 순서는 고정하되 파일 내용/열기 실패는 같은 실제 storage에서 매회 읽는다.
        for(const name of ['Admin.server','Update.server','Guild.server']){const input=need(this.#storage?.openWorking?.bind(this.#storage))(name);try{while(!input.eof()&&!input.fail()){result+=rawBytes(input.getUntil(30,0));length(result);}}finally{if(input.isOpen())input.close();}}
        return new RootCommandPage(Uint8Array.from(result,(character)=>character.charCodeAt(0))).bytes();
    }
    // marker 부재에서도 -1+marker 길이 뒤 END 검색을 먼저 실행하는 원문 특이동작이다.
    static section(source,name) { source=cstring(rawBytes(source));name=cstring(rawBytes(name));const marker='['+name+']',first=(find(source,marker,0)+length(marker))|0,last=find(source,'[END]',first);if(first<0)return new RootCommandPage(Uint8Array.from(source,(character)=>character.charCodeAt(0)));const end=last<0?length(source):last>>>0;if(end<(first>>>0))throw new RangeError('R 명령 섹션 부분 문자열의 실제 범위');return new RootCommandPage(Uint8Array.from(source.slice(first,end),(character)=>character.charCodeAt(0))); }
    // 원문 사본의 겹치는 일치도 세고 삽입한 문자열은 재검색하지 않는다. limit0도 첫 교체 뒤 반환한다.
    static replace(page,tag,value,limit=-1) {
        if(!(page instanceof RootCommandPage))throw new TypeError('R 명령 페이지의 실제 mutable 소유자 필요');const original=cstring(page.raw()),needle=cstring(rawBytes(tag)),replacement=cstring(rawBytes(value)),oldLength=length(needle),newLength=length(replacement);length(original);if(!oldLength)throw new TypeError('R 명령 페이지의 비어 있지 않은 치환 tag 필요');let ordinal=0,completed=0;limit|=0;
        // 각 원문 BYTE에서 현재 문자열 범위를 다시 보고 inclusive 마지막 문자 관문을 적용한다.
        for(let at=0;at<original.length;at++){if(!original.startsWith(needle,at))continue;const offset=(at-Math.imul(oldLength,ordinal)+Math.imul(newLength,ordinal))>>>0;ordinal=(ordinal+1)>>>0;const signedOffset=offset|0,size=length(cstring(page.raw()));if(signedOffset>=0&&offset<=size&&((offset+oldLength-1)>>>0)<=size)page.assignRaw(page.raw().slice(0,offset)+page.raw().slice(offset+Math.min(oldLength,page.raw().length-offset)));if(signedOffset>=0&&offset<=cstring(page.raw()).length)page.assignRaw(page.raw().slice(0,offset)+replacement+page.raw().slice(offset));completed=(completed+1)>>>0;if(limit!==-1&&limit<(completed|0))return;}
    }
    // signed %d의 같은DWORD를 실제 문자열 치환 장치에 전달한다.
    static replaceInteger(page,tag,value,limit=-1) { RootCommandPages.replace(page,tag,String(value|0),limit); }
    // 실제 asctime 앞19BYTE와 ': '만 만든다. 연도/끝LF를 붙이지 않는다.
    time() { const fields=need(this.#calendar)(),{weekday,month,day,hour,minute,second}=fields;if(!Number.isInteger(weekday)||weekday<0||weekday>6||!Number.isInteger(month)||month<0||month>11||!Number.isInteger(day)||day<1||day>31||![hour,minute,second].every(Number.isInteger)||hour<0||hour>23||minute<0||minute>59||second<0||second>60)throw new RangeError('R 명령 페이지의 실제 asctime 서식 실패');return DAYS[weekday]+' '+MONTHS[month]+' '+String(day).padStart(2,' ')+' '+String(hour).padStart(2,'0')+':'+String(minute).padStart(2,'0')+':'+String(second).padStart(2,'0')+': '; }
    // 현재 비NULL0..50을 읽으며 원문의 herf 철자/괄호 없는 X1 링크를 보존한다.
    zones() { let result='';for(let index=0;index<this.#state.challenges.length;index++)if(this.#state.challenges[index])result+='<a herf="cmd:Tell,ZSEND(ADMIN,GETPLAYER,'+index+'X1">'+index+'</a> ';return result; }
    // TIME의 실제 시계/치환 완료 뒤 현재51칸을 다시 읽고 ZONELIST를 치환한다.
    expand(page) { RootCommandPages.replace(page,'{TIME}',this.time());RootCommandPages.replace(page,'{ZONELIST}',this.zones()); }
    // 같은 장기 owner를 CCh의 실제 템플릿/현재 치환 hook에 연결한다.
    bind(hooks) { hooks.commandTemplates=()=>this.load();hooks.expandCommandPage=(page)=>this.expand(page); }
}
