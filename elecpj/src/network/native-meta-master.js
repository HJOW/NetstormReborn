// 메타 전투의 현재 master와 로그인 거부 사유를 원문 순서로 찾는다.
// 선택 장치는 실제 호출 시에만 요구한다.
function need(fn){if(typeof fn!=='function')throw new Error('State28~33 실제 장치 미연결');return fn;}
// 현재 기록의 비정렬 필드를 지정 폭만 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 상태의 실제 CS 필드 부족');let v=0;/* 낮은 바이트부터 지정 폭을 조립한다. */for(let i=0;i<width;i++)v|=bytes[at+i]<<(8*i);return v>>>0;}
// 자기 전투의 여덟 슬롯을 순서대로 조회해 첫 bit4 참가자를 선택한다.
export function findMetaBattleMaster(challenge,owner){const battle=read(challenge.participant(owner>>>0),0xa4);if(!battle)return -1;const current=challenge.battle(battle);/* 현재 여덟 좌석을 원래 순서대로 찾는다. */for(let slot=0;slot<8;slot++){const candidate=read(current,0x38+slot*4);if(!candidate)continue;if(read(challenge.participant(candidate),0x64,1)&4)return candidate|0;}return -1;}
// Unknown을 먼저 번역하고 선택한 여섯 사유 또는 해당 결과를 다시 번역한다.
export function metaLoginReason(code,translate){let reason=need(translate)('Unknown error');const reasons=['Unspecified reason','Login successful','Initial info sent','Player already logged in','Name length is bad','The server is full'];code|=0;if(code>=0&&code<reasons.length)reason=reasons[code];return need(translate)(reason);}
