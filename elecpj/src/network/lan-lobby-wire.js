// LanBattleLobby.cpp의 NRL1 제어 포장/고정 BYTE 필드만 담당한다. 소켓·Player·Ready는 만들지 않는다.
export const LOBBY_PACKET_TYPE=0x87,LOBBY_ENVELOPE_BYTES=11,LOBBY_ZONE_HEADER_BYTES=15,LOBBY_ZONE_CLIENT_BYTES=71; // 원문 프레임/NRL1/Zone의 물리 폭이다.
export const LobbyCommand=Object.freeze({Join:1,Roster:2,Start:3,Acknowledge:4,Reject:5}); // 11.01 로컬 제어이며 Native 게임 명령과 구별한다.
// JS 경계는 실제 BYTE 뷰와 유효한 비음수 정수 범위만 받는다. 폭0도 원문처럼 허용한다.
function span(bytes,at,width){if(!(bytes instanceof Uint8Array)||!Number.isSafeInteger(at)||!Number.isSafeInteger(width)||at<0||width<0||at>bytes.length||width>bytes.length-at)throw new RangeError('LAN 대기실 BYTE 필드 범위');}
// 원문 BYTE/WORD/DWORD의 비정렬 little endian 조회다. 4BYTE를 넘긴 C++ shift의 미정의 동작은 API 범위가 아니다.
export function readLobbyWord(bytes,at,width=4){span(bytes,at,width);if(width>4)throw new RangeError('LAN 대기실 정수 폭');let value=0;for(let index=0;index<width;index++)value|=bytes[at+index]<<(8*index);return value>>>0;} // 낮은 BYTE부터 실제 지정 폭만 읽는다.
// 현재 DWORD의 하위 지정 BYTE만 쓰며 인접 저장소와 폭0은 그대로 보존한다.
export function putLobbyWord(bytes,at,value,width=4){span(bytes,at,width);if(width>4||!Number.isInteger(value)||value<0||value>0xffffffff)throw new RangeError('LAN 대기실 정수 입력/폭');for(let index=0;index<width;index++)bytes[at+index]=(value>>>(8*index))&255;} // 전방 실제 BYTE 순서로 쓴다.
// 고정 필드 안에서 첫 NUL까지 원문 좁은 문자열을 복사한다. UTF-8/표시 codec 해석은 caller가 맡는다.
export function readLobbyText(bytes,at,width){span(bytes,at,width);const field=bytes.subarray(at,at+width),end=field.indexOf(0);if(end<0)throw new TypeError('LAN 대기실 문자열 NUL 누락');return String.fromCharCode(...field.subarray(0,end));}
// 원문 std::string_view에 대응하는 이미 부호화한 BYTE 문자열만 받는다.
function byteText(text){if(typeof text!=='string')throw new TypeError('LAN 대기실 BYTE 문자열 필요');const bytes=new Uint8Array(text.length);for(let index=0;index<text.length;index++){const code=text.charCodeAt(index);if(code>255)throw new TypeError('LAN 대기실 부호화 전 Unicode 입력');bytes[index]=code;}return bytes;} // UTF-16을 임의로 절삭하지 않는다.
// 이름을 잘라 다른 사용자로 바꾸지 않고 원문 제어문자/1~31BYTE 관문을 적용한다.
export function validateLobbyName(text){const bytes=byteText(text);if(!bytes.length||bytes.length>31||bytes.some((value)=>value<32||value===127))throw new TypeError('LAN 이름의 원문1~31BYTE/제어문자 범위');}
// 제어 listener와 실제 게임 listener의 서로 다른1..65535 포트를 검사한다.
export function validateLobbyPorts(lobby,game){if(!Number.isInteger(lobby)||!Number.isInteger(game)||lobby<1||lobby>65535||game<1||game>65535||lobby===game)throw new TypeError('LAN 대기실/게임 포트 범위 또는 중복');}
// 원문 문자열+종료 NUL만 전방 복사하고 고정 필드의 뒤 stale BYTE는 지우지 않는다.
export function copyLobbyText(bytes,at,width,text){const input=byteText(text);span(bytes,at,width);if(input.length>=width)throw new RangeError('LAN 대기실 문자열 출력 범위');bytes.set(input,at);bytes[at+input.length]=0;}
// Native4BYTE 프레임 뒤 NRL1/명령/자기 광고 WORD 포트를 쓰며 payload를 소유 복사한다.
export function encodeLobbyEnvelope(command,port,payload=new Uint8Array(0)){if(!Number.isInteger(command)||command<0||command>255||!Number.isInteger(port)||port<0||port>0xffffffff||!(payload instanceof Uint8Array))throw new TypeError('LAN 대기실 제어 포장 입력');const bytes=new Uint8Array(LOBBY_ENVELOPE_BYTES+payload.length);bytes[0]=1;bytes[1]=LOBBY_PACKET_TYPE;putLobbyWord(bytes,2,bytes.length,2);bytes.set([78,82,76,49,command],4);putLobbyWord(bytes,9,port,2);bytes.set(payload,LOBBY_ENVELOPE_BYTES);return bytes;}
// 실제 peer의 IPv4 네 BYTE와 caller가 광고한 게임 포트만 사용한다. ephemeral socket 포트를 조회하지 않는다.
export function lobbyPeerText(address,port){span(address,4,4);if(!Number.isInteger(port)||port<0||port>0xffffffff)throw new TypeError('LAN peer 포트 DWORD');return [...address.subarray(4,8)].join('.')+':'+port;}
// 원문 주소의 마지막 콜론 뒤 십진수만 상한을 매 단계 확인하며 읽는다.
export function lobbyAdvertisedPort(address){if(typeof address!=='string')throw new TypeError('LAN 광고 주소 문자열 필요');const colon=address.lastIndexOf(':');if(colon<0||colon+1===address.length)throw new TypeError('LAN 광고 포트 누락');let port=0;for(const digit of address.slice(colon+1)){if(digit<'0'||digit>'9')throw new TypeError('LAN 광고 포트 숫자 오류');port=port*10+Number(digit);if(port>65535)throw new TypeError('LAN 광고 포트 범위');}if(!port)throw new TypeError('LAN 광고 포트0 금지');return port;} // 감김 없이 넓은 정수로 검사한다.
