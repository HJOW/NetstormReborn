// 현재 관리 표/뉴스와 실제 사용자 파일 장치를 같은 owner에서 연결한다. 근거: SharedFiles.cpp.
import {rootSharedCString,readRootSharedInteger,readRootSharedChars,insertRootSharedNumber} from './shared-files-detail.js';
import {ROOT_SHARED_GUILD_FILE_OPERATIONS} from './shared-guild-files.js';

// C locale의 실제 공백6종이며 NUL을 공백으로 소비하지 않는다.
const space=(byte)=>byte===32||(byte>=9&&byte<=13);
// 선택된 실제 로그/파일 장치만 요구한다. 미선택 장치를 빈 성공 함수로 바꾸지 않는다.
function need(device) { if(typeof device!=='function')throw new Error('R 관리 표의 선택된 실제 장치 미연결');return device; }
// 각 현재 표는 서로 다른 PE 전역이며 뉴스/blacklist의 BSS 시각도 별도로 유지한다.
export function createRootSharedFileTables() { return{
    blockedSubscribers:[], // 현재 차단 구독자 DWORD 순서이며 일반 재해석은 추가한다.
    markedSubscribers:[], // 차단과 별개인 현재 marked 구독자 표다.
    blockedAddresses:[], // 현재 정규화한16BYTE 주소/와일드카드 표다.
    guilds:[], // 현재 길드 레코드/회원 순서이며 길드 파일 재읽기에서 비운다.
    guildRequests:[], // 현재 가입 요청 순서이며 요청 파일 재읽기에서 비운다.
    filter:new Uint8Array(), // 파일 token을 '/'로 잇는 현재 raw 문자열이다.
    newsTime:0, // 뉴스의 BSS0 변경 시각이며 checksum과 별개다.
    blacklistTime:0, // blacklist의 독립 BSS0 변경 시각이다.
}; }
// 주소 지역의 CString/실제16BYTE 물리를 확인한다.
function address(input) { const bytes=rootSharedCString(input);if(bytes.length>15)throw new RangeError('R IP 문자열의 실제16BYTE 지역 범위');return bytes; }
// 원문의 줄어든 strlen/index 비교는 절반 앞부분만 본다. 어느 쪽 '*'도 같은 한 문자로 처리한다.
function matches(first,second) { if(first.length!==second.length)return false;for(let index=0;index<first.length-index;index++)if(first[index]!==second[index]&&first[index]!==42&&second[index]!==42)return false;return true; }
// 빈 '.' 구간도000이며 각 구간을3BYTE로 왼쪽0 보충한다. 숫자/IP 재검증을 추가하지 않는다.
function normalizeAddress(source) {
    const input=address(source),output=[];let first=0;
    // 현재 실제 구간과 마지막 빈 구간도 같은 순서로 변환한다.
    for(;;){const dot=input.indexOf(46,first),count=(dot<0?input.length:dot)-first;if(count>3)throw new RangeError('R IP 구간의 실제4BYTE 지역 범위');for(let pad=count;pad<3;pad++)output.push(48);output.push(...input.subarray(first,first+count));if(dot<0)break;output.push(46);first=dot+1;}return address(Uint8Array.from(output));
}
// std::string 형식 추출은 공백에서만 멈추므로 embeddedNUL도 token에 포함한다.
function word(input) {
    if(input.fail())return null;if(input.eof()){input.setFail();return null;}let next=input.peek();while(next!==null&&space(next)){input.get();next=input.peek();}if(next===null){input.setFail();return null;}const result=[];
    // 길드 char 지역과 달리 이 주소 token은 원문의 동적 std::string이다.
    while(next!==null&&!space(next)){result.push(input.get());next=input.peek();}if(input.fail()||!result.length){input.setFail();return null;}return Uint8Array.from(result);
}
// 실제 MSVC sscanf의 signed64 포화→하위DWORD 정책이다. atoi의 signed32 포화와 구별한다.
function scanInteger(input) {
    // 공백과 부호를 읽고 십진 정수를 signed64 포화 뒤 하위 32비트로 바꾼다.
    let at=0,negative=false,value=0n;while(at<input.length&&space(input[at]))at++;if(input[at]===43||input[at]===45){negative=input[at]===45;at++;}if(at>=input.length||input[at]<48||input[at]>57)return null;const maximum=negative?9223372036854775808n:9223372036854775807n;
    // 모든 현재 십진 BYTE를 읽되 포화 뒤 BigInt를 키우지 않는다.
    while(at<input.length&&input[at]>=48&&input[at]<=57){if(value<maximum){value=value*10n+BigInt(input[at]-48);if(value>maximum)value=maximum;}at++;}return Number(BigInt.asIntN(32,negative?-value:value));
}
// 실제 파일 장치의 optional signed DWORD 이외 반환을 임의0 시각으로 해석하지 않는다.
function modificationTime(shared,path) { const value=need(shared._devices.modificationTime)(path);if(value!==null&&(!Number.isInteger(value)||value< -2147483648||value>2147483647))throw new TypeError('R 실제 파일 mtime의 signed DWORD 입력 필요');return value; }
// 전체 읽기도 NULL과 소유 BYTE만 허용하며 미연결/비동기 잘못된 결과를 빈 뉴스로 만들지 않는다.
function readWhole(shared,path) { const value=need(shared._devices.readWhole)(path);if(value!==null&&!(value instanceof Uint8Array))throw new TypeError('R 실제 전체 파일의 소유 BYTE 입력 필요');return value; }

// 같은 현재 표/뉴스/저장소를 Config와 CCh보다 오래 유지한다. 생성은 IO/등록을 하지 않는다.
export class RootSharedFiles {
    // 같은 실제 전역/장치를 하위 길드 본문도 빌린다.
    _tables; // 현재 서로 다른 관리 표/변경 시각을 빌린다.
    _messages; // 같은 CCh 뉴스/체크섬 소유자를 빌린다.
    _storage; // 실제 사용자 우선 파일/자동 저장 장치다.
    _log; // 현재 level/완성 문자열을 받는 프로세스 로그다.
    _devices; // 실제 mtime/전체 binary 읽기 장치다.
    // 생성 시 고정한 실제 길드 본문이며 누락은 선택할 때 명시 오류다.
    #guild;
    // devices는 실제 mtime/readWhole, guildOperations는 후속 GuildManagement의 실제 본문이다.
    constructor(tables,messages,storage,log,devices={},guildOperations={}) { this._tables=tables;this._messages=messages;this._storage=storage;this._log=log;this._devices=devices;this.#guild=Object.freeze({...ROOT_SHARED_GUILD_FILE_OPERATIONS,...guildOperations}); }
    // 같은 현재 owner에 실제 선택 본문을 호출한다. 가짜 길드/성공 결과를 만들지 않는다.
    invokeGuild(name,...args) { const operation=this.#guild[name];if(typeof operation!=='function')throw new Error('R 관리 표 실제 길드 본문 미연결:'+name);return operation(this,...args); }
    // 실제 현재 표를 읽기용으로 빌린다. 재로드 뒤 이전 레코드를 재사용하지 않는다.
    tables() { return this._tables; }
    // 같은 owner의 재읽기/차단·표/길드 조회를 실제 Config/CCh hook에 연결한다.
    bind(config,challenge) { challenge.sharedFiles=this;config.reloadModeration=()=>this.reload();challenge.blockedSubscriber=(subscriber)=>this.blockedSubscriber(subscriber);challenge.markedSubscriber=(subscriber)=>this.markedSubscriber(subscriber);challenge.banAndSave=(subscriber)=>this.banAndSave(subscriber);challenge.blockedAddress=(text)=>this.blockedAddress(text);challenge.guildName=(subscriber)=>this.guildName(subscriber); }
    // 현재 차단 DWORD만 조회한다.
    blockedSubscriber(subscriber) { return this._tables.blockedSubscribers.includes(subscriber>>>0); }
    // 차단 표와 다른 현재 marked DWORD 표다.
    markedSubscriber(subscriber) { return this._tables.markedSubscribers.includes(subscriber>>>0); }
    // 입력 주소를 다시 정규화하지 않고 현재 주소 표의 원문 절반/와일드카드 비교를 사용한다.
    blockedAddress(source) { const input=address(source);for(const current of this._tables.blockedAddresses)if(matches(rootSharedCString(current),input))return true;return false; }
    // 같은 파일을 새로 열고 현재 숫자 표에 순서/중복 제외로 추가한다. 기존 표를 먼저 지우지 않는다.
    #appendSubscribers(name,values) { const input=this._storage.openWorking(name);try{const value={value:0};while(readRootSharedInteger(input,value))insertRootSharedNumber(values,value.value);}finally{if(input.isOpen())input.close();} }
    // 현재 주소 표도 clear 없이 실제 std::string token의 정규화/중복 제외 결과를 추가한다.
    #loadAddresses() { const input=this._storage.openWorking('ipbanlist.txt');try{for(;;){const token=word(input);if(token===null)break;const normalized=normalizeAddress(token);if(this.blockedAddress(normalized))continue;const value=new Uint8Array(16);value.set(normalized);this._tables.blockedAddresses.push(value);}}finally{if(input.isOpen())input.close();} }
    // 필터는 완료된 로컬 token 목록만 '/'로 연결해 마지막에 현재 문자열을 교체한다.
    #loadFilter() { const input=this._storage.openWorking('filter.txt'),result=[];let first=true;try{for(;;){const token=readRootSharedChars(input,32);if(token===null)break;if(!first)result.push(47);result.push(...token);first=false;}this._tables.filter=Uint8Array.from(result);}finally{if(input.isOpen())input.close();} }
    // 실제 원문 여섯 파일의 현재 순서이며 중간 실패의 앞선 표 효과를 보존한다.
    reload() { this.#appendSubscribers('blacklist.txt',this._tables.blockedSubscribers);this.#loadAddresses();this.#appendSubscribers('chatlist.txt',this._tables.markedSubscribers);this.invokeGuild('loadGuilds');this.invokeGuild('loadGuildRequests');this.#loadFilter(); }
    // 삽입 여부와 무관하게 같은 현재 전체 blacklist를 사용자 Saves에 저장한다.
    banAndSave(subscriber) { insertRootSharedNumber(this._tables.blockedSubscribers,subscriber);this._storage.saveBlacklist(this._tables.blockedSubscribers); }
    // marked 삽입/첫 일치 삭제만 수행하고 실제 참가자 flag와 파일 저장은 caller가 순서대로 수행한다.
    markSubscriber(subscriber,marked) { subscriber>>>=0;if(marked)insertRootSharedNumber(this._tables.markedSubscribers,subscriber);else{const index=this._tables.markedSubscribers.indexOf(subscriber);if(index>=0)this._tables.markedSubscribers.splice(index,1);} }
    // 같은 현재 marked 목록을 실제 사용자 파일에 저장한다.
    saveMarkedSubscribers() { this._storage.saveSubscribers('chatlist.txt',this._tables.markedSubscribers); }
    // 원문 정규화/현재 비교 뒤 중복이어도 전체 주소 목록을 저장한다.
    banAddressAndSave(source) { const normalized=normalizeAddress(source);if(!this.blockedAddress(normalized)){const value=new Uint8Array(16);value.set(normalized);this._tables.blockedAddresses.push(value);}this._storage.saveAddresses(this._tables.blockedAddresses); }
    // 실제 OS mtime 변경에서만 이전 뉴스를 반납하고 raw 전체 읽기/현재 checksum을 갱신한다.
    checkNews() { need(this._log)(29,'Checking for new news..\n');const path=this._storage.dataFile('news.txt'),changed=modificationTime(this,path);if(changed===null||changed===this._tables.newsTime)return;need(this._log)(29,'New news!\n');this._tables.newsTime=changed|0;this._messages.news=null;this._messages.news=readWhole(this,path);this._messages.newsChecksum=this._tables.newsTime>>>0;if(this._messages.news===null)need(this._log)(9,'Failed to load the news file.\n'); }
    // 변경된 실제 blacklist만 비우고 첫NUL 전 LF별 선두 정수 하나를 삽입한다.
    checkBlacklist() {
        const path=this._storage.dataFile('blacklist.txt'),changed=modificationTime(this,path);if(changed===null||changed===this._tables.blacklistTime)return;need(this._log)(29,'New blacklist!\n');this._tables.blacklistTime=changed|0;this._tables.blockedSubscribers.length=0;const bytes=readWhole(this,path);if(bytes===null){need(this._log)(9,'Failed to load the blacklist file.\n');return;}let first=0;
        // embeddedNUL 뒤의 LF는 strchr에서 보이지 않으므로 다음 행으로 진행하지 않는다.
        while(first<bytes.length){const end=bytes.indexOf(0,first),limit=end<0?bytes.length:end,newline=bytes.indexOf(10,first),at=newline>=0&&newline<limit?newline:-1,line=bytes.subarray(first,at<0?limit:at),value=scanInteger(line);if(value!==null)insertRootSharedNumber(this._tables.blockedSubscribers,value);if(at<0)break;first=at+1;}
    }
    // 같은 현재 길드/회원 첫 일치를 조회한다.
    guildFor(subscriber) { return this.invokeGuild('guildFor',subscriber); }
    // 같은 현재 이름의 optional 소유 BYTE를 조회한다.
    guildName(subscriber) { return this.invokeGuild('guildName',subscriber); }
    // 후속 길드 관리의 현재 이름 조회다.
    guildIndex(name) { return this.invokeGuild('guildIndex',name); }
    // 후속 길드 생성의 실제 파일/현재 상태 본문이다.
    createGuild(...args) { return this.invokeGuild('createGuild',...args); }
    // 현재 길드 한 행의 제거/실제 저장이다.
    removeGuild(...args) { return this.invokeGuild('removeGuild',...args); }
    // 현재 회원 끝 추가/실제 저장이다.
    addGuildMember(...args) { return this.invokeGuild('addGuildMember',...args); }
    // 현재 첫 회원/빈 길드 제거와 실제 저장이다.
    leaveGuild(...args) { return this.invokeGuild('leaveGuild',...args); }
    // 현재 모집 상태 토글/실제 저장이다.
    toggleGuildRecruiting(...args) { return this.invokeGuild('toggleGuildRecruiting',...args); }
    // 현재 비밀번호 변경/실제 저장이다.
    setGuildPassword(...args) { return this.invokeGuild('setGuildPassword',...args); }
    // 현재 요청자 소속/이름/비밀번호의 실제 로그인 관문이다.
    guildLogin(...args) { return this.invokeGuild('guildLogin',...args); }
    // 현재 길드 가입 요청/실제 저장 본문이다.
    requestGuildJoin(...args) { return this.invokeGuild('requestGuildJoin',...args); }
    // 현재 첫 길드/구독자 요청 승인/저장이다.
    approveGuildRequest(...args) { return this.invokeGuild('approveGuildRequest',...args); }
    // 현재 가입 요청 한 행 제거/저장이다.
    removeGuildRequest(...args) { return this.invokeGuild('removeGuildRequest',...args); }
    // 원문0번 누락을 보존하는 구독자별 요청 제거다.
    removeGuildRequestsFor(...args) { return this.invokeGuild('removeGuildRequestsFor',...args); }
}
