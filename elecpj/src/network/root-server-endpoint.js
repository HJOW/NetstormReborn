// CPP RootServerEndpoint의 첫 패턴·80BYTE 지역 입력·현재 설정 조회 순서를 보존한다.
import {configParseLong} from '../../../webpj/www/assets/config.js';
// 입력은 원문 좁은 BYTE 문자열 또는 실제 BYTE 배열이다. 첫NUL 뒤는 읽지 않는다.
function text(input) { if(input instanceof Uint8Array)input=Array.from(input,(byte)=>String.fromCharCode(byte)).join('');if(typeof input!=='string')throw new TypeError('Root endpoint의 실제 BYTE 문자열 필요');const value=input.split('\0')[0];for(let index=0;index<value.length;index++)if(value.charCodeAt(index)>255)throw new TypeError('Root endpoint는 좁은 BYTE 문자열입니다.');return value; } // 각 문자에 원문 BYTE 하나만 허용한다.
// 최대 size−1BYTE 복사와 마지막NUL만 쓰며 목적지가 비어 있으면 무효과다.
function copy(target,source) { if(!(target instanceof Uint8Array))throw new TypeError('Root 서버 필드 실제 BYTE 목적지 필요');if(!target.length)return;const count=Math.min(target.length-1,source.length);for(let index=0;index<count;index++)target[index]=source.charCodeAt(index);target[count]=0; } // 지정한 복사 앞부분만 쓴다.
// 유효 행을 선택한 caller가 endpoint/name 출력·선택 subscriber box를 전달한다. 무효 인덱스 관문은 caller에 남긴다.
export function readRootServerRecord(record,endpoint=new Uint8Array(0),name=new Uint8Array(0),subscriber=null) {
    endpoint.fill(0);name.fill(0);if(subscriber)subscriber.value=0;record=text(record);const first=record.indexOf(';');if(first<0)return;const second=record.indexOf(';',first+1);copy(endpoint,record.slice(0,first));copy(name,record.slice(first+1,second<0?undefined:second));if(subscriber){const suffix=second<0?'':record.slice(second+1),newline=suffix.indexOf('\n');subscriber.value=configParseLong((newline<0?suffix:suffix.slice(0,newline)).slice(0,79));}
}
// 사용: resolveRootServerEndpoint(raw,명시DWORD,현재설정getter). 파싱 실패 때만 기본 포트를 읽고 마지막에 명시값이 덮는다.
export function resolveRootServerEndpoint(input,port,configuredPort) {
    const value=text(input);if(value.length>=80)throw new RangeError('원문 root endpoint 지역80BYTE 물리 부족');const result={host:value,port:0};let begin=0,matched=false;
    for(let colon=value.indexOf(':');colon>=0;colon=value.indexOf(':',begin)){ // 실패한 콜론 뒤부터 첫 성공 패턴을 선택한다.
        if(colon+1<value.length&&value[colon+1]>='0'&&value[colon+1]<='9'){let end=colon+1;while(end<value.length&&value[end]>='0'&&value[end]<='9')end++;result.host=value.slice(begin,colon);result.port=configParseLong(value.slice(colon+1,end))>>>0;matched=true;break;}begin=colon+1; // 연속 십진 그룹만 탐욕적으로 읽는다.
    }
    if(!matched){if(typeof configuredPort!=='function')throw new Error('현재 rootServerBasePort 조회 미연결');result.port=configuredPort()>>>0;}if(port>>>0)result.port=port>>>0;return result;
}
