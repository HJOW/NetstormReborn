// 메타 참가자의 전투 좌석 진입과 자유 항해 송신 순서를 보존한다.
// 도달한 장치만 선택한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 항해의 선택된 실제 장치 미연결:'+name);return h[name];}
// 같은 비정렬 DWORD와 지정 BYTE·WORD만 읽고 쓴다.
function read(bytes,at){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 항해의 실제 DWORD 읽기 범위');return new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);}
// 범위를 검사해 지정 폭의 값을 리틀 엔디언으로 쓰는 함수이다.
function put(bytes,at,value,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 항해의 실제 필드 쓰기 범위');for(let i=0;i<width;i++)bytes[at+i]=value>>>(8*i);}
// 같은 32비트 float의 저장 비트를 돌려준다.
function bits(value){const d=new DataView(new ArrayBuffer(4));d.setFloat32(0,value,true);return d.getUint32(0,true);}
// 현재 subscriber와 일치한 첫 참가자를 조회하며 별도 active 관문을 두지 않는다.
function own(challenge,h){const index=challenge.findParticipantBySubscriber(need(h,'subscriber')());if(index===null)throw new Error('메타 항해의 Native NULL 참가자 물리 접근');return challenge.participant(index);}
// 실제 고정 14BYTE 1eh 패킷 헤더를 만든다.
function packet(){const p=new Uint8Array(14);p[0]=1;p[1]=0x1e;p[2]=14;return p;}
// 좌표 기록을 먼저 쓰고 현재 값을 패킷에 옮긴 뒤 송신·Rig를 실행한다.
export function joinNativeMetaBattle(challenge,parameter,h){
 parameter>>>=0;const p=packet(),seat=parameter&15,battle=parameter>>>8&255;p[12]=battle;p[13]=seat;const participant=own(challenge,h),point=need(h,'seat')(participant,battle,seat);put(participant,0x9c,bits(point[0]));put(participant,0xa0,bits(point[1]));put(p,4,read(participant,0x9c));put(p,8,read(participant,0xa0));need(h,'send')(p);need(h,'animate')(participant);
}
// 자유 위치는 먼저 송신하고 그 뒤 현재 subscriber와 참가자를 조회한다.
export function sailNativeMetaParticipant(challenge,position,h){
 const x=position[0]>>>0,y=position[1]>>>0,p=packet();put(p,4,x);put(p,8,y);need(h,'send')(p);const participant=own(challenge,h);put(participant,0x9c,x);put(participant,0xa0,y);need(h,'animate')(participant);
}

// 원본 메타 항해 메뉴가 사용하는 네 입력 명령을 확인한다.
export function isNativeMetaSailCommand(code){return [0x0200006b,0x0200006c,0x020000e3,0x020000fe].includes(code>>>0);}
// 뗌과 무관 명령을 먼저 분리하고 경고·직접 진입·억제 선택을 원문 순서로 처리한다.
export function dispatchNativeMetaSailInput(event,h){
 const code=(event.code&0x03ffffff)>>>0;if(!isNativeMetaSailCommand(code))return false;if((event.code>>>0)&0x80000000)return true;const y=event.y|0,parameter=y>>>0;
 if(code===0x0200006c)need(h,'sail')([bits(y>>16),bits(parameter&65535)]);
 else if(code===0x0200006b){const warn=need(h,'passedDiags')()===0&&need(h,'noShowWarn')()===0&&need(h,'serverSelection')()!==-1,battle=(y>>8)>>>0;if(need(h,'freeSlots')(battle)===8&&warn)need(h,'tell')('WarnFailedDiags('+y+')');else need(h,'join')(parameter);}
 else{if(code===0x020000fe)need(h,'suppress')();need(h,'join')(parameter);}return true;
}
