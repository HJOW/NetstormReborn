// 관리 파일의 실제 stream/C문자열·signed 정수/char 추출과 현재 숫자 삽입이다. 근거: SharedFilesDetail.h.

// C locale의 공백6종이며 상위 BYTE/NUL을 공백으로 바꾸지 않는다.
const space=(byte)=>byte===32||(byte>=9&&byte<=13);
// 실제 std::string_view의 첫NUL 전 BYTE를 빌린다. 문자열 인자만 현대 CPP UTF-8로 바꾼다.
export function rootSharedCString(input) { const bytes=typeof input==='string'?new TextEncoder().encode(input):input;if(!(bytes instanceof Uint8Array))throw new TypeError('R 관리 파일 실제 문자열 BYTE 필요');const end=bytes.indexOf(0);return bytes.subarray(0,end<0?bytes.length:end); }
// 형식 추출 sentry는 현재 fail/eof와 선두 공백을 소비하며 EOF 도달 때 fail도 쓴다.
function sentry(input) { if(input.fail())return false;if(input.eof()){input.setFail();return false;}let byte=input.peek();while(byte!==null&&space(byte)){input.get();byte=input.peek();}if(byte===null){input.setFail();return false;}return true; }

// 실제 int64 추출 뒤 int32 범위를 확인한다. 실패하면 caller의 기존 value를 보존한다.
export function readRootSharedInteger(input,output) {
    if(!sentry(input))return false;let negative=false,value=0n,digits=0,overflow=false,byte=input.peek();if(byte===43||byte===45){negative=byte===45;input.get();byte=input.peek();}
    // 모든 실제 십진 BYTE를 소비한 뒤 overflow/fail을 판정하며 뒤 비숫자는 남긴다.
    while(byte!==null&&byte>=48&&byte<=57){if(!overflow){value=value*10n+BigInt(byte-48);if(value>9223372036854775808n)overflow=true;}digits++;input.get();byte=input.peek();}
    const parsed=negative?-value:value;if(input.fail()||!digits||overflow||parsed< -9223372036854775808n||parsed>9223372036854775807n||parsed< -2147483648n||parsed>2147483647n){input.setFail();return false;}output.value=Number(parsed);return true;
}
// char*의 실제 capacity-1까지만 읽고 공백/EOF/NUL 앞에서 멈춘다. NUL 자체는 소비하지 않는다.
export function readRootSharedChars(input,capacity) {
    if(!Number.isSafeInteger(capacity)||capacity<0)throw new RangeError('R 관리 파일 char 실제 capacity');if(!sentry(input))return null;const bytes=[];
    // 다음 BYTE의 지역 물리를 검사한 뒤에만 실제 get을 수행한다.
    for(;;){const next=input.peek();if(next===null||next===0||space(next))break;if(bytes.length+1>=capacity)throw new RangeError('R 관리 파일 char 지역 버퍼 범위');bytes.push(input.get());}
    if(!bytes.length){input.setFail();return null;}return Uint8Array.from(bytes);
}
// 원문 미초기화 필수 정수 지역을 임의0으로 성공시키지 않는다.
export function requiredRootSharedInteger(input) { const output={value:0};if(!readRootSharedInteger(input,output))throw new RangeError('R 길드 파일의 미초기화 정수 입력 거부');return output.value; }
// 필수 문자열도 같은 실제 stream/물리 범위와 실패 상태를 유지한다.
export function requiredRootSharedChars(input,capacity) { const text=readRootSharedChars(input,capacity);if(text===null)throw new RangeError('R 길드 파일의 필수 문자열 입력 없음');return text; }
// 기본 현재 숫자 표의 실제 append이며 선택된 host는 같은 계약으로 할당 실패를 전달할 수 있다.
const appendNumber=(values,value)=>values.push(value);
// 중복을 먼저 검사하고 현재 순서를 유지한다. 명시 host ENOMEM만 원문 bad_alloc처럼 미삽입으로 처리한다.
export function insertRootSharedNumber(values,value,append=appendNumber) { value>>>=0;if(values.includes(value))return false;try{if(typeof append!=='function')throw new Error('R 숫자 표 실제 append 장치 미연결');append(values,value);return true;}catch(error){if(error?.code==='ENOMEM')return false;throw error;} }
