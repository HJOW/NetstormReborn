// 메타 참가자 입장 시 원본 경고와 채팅 제출 순서를 보존한다.

// 도달한 장치만 요구하여 비활성 옵션에서 불필요한 접근을 피한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 입장 감시의 실제 장치 미연결: '+name);return h[name];}
// NUL로 끝나는 원본 바이트를 한 바이트당 한 문자로 읽는다.
function bytesText(bytes){if(!(bytes instanceof Uint8Array))throw new TypeError('메타 입장 감시 문자열 물리 필요');const end=bytes.indexOf(0);if(end<0)throw new RangeError('메타 입장 감시 문자열 NUL 물리 부족');return Array.from(bytes.subarray(0,end),value=>String.fromCharCode(value)).join('');}
// C 로케일의 대소문자 비교를 위해 영문 대문자만 접는다.
function fold(text){return text.replace(/[A-Z]/gu,value=>value.toLowerCase());}
// 현재 경고 옵션과 이름·설정을 원문 호출 순서로 읽어 채팅을 제출한다.
export function monitorNativeMetaParticipant(state,name,h){
 if(state.alert&&!need(h,'focused')())need(h,'focus')();
 if(!state.monitor)return;
 const own=bytesText(need(h,'handle')()),mine=fold(bytesText(name))===fold(own),message=need(h,'message')();
 const line=`${mine?'EVERYONE':bytesText(name)}: ${message.split('\0',1)[0]}\n`;
 if(line.length>=256)throw new RangeError('메타 입장 감시의 원문256BYTE 서식 범위');
 const format=need(h,'format')();need(h,'submit')(format,line);
}
