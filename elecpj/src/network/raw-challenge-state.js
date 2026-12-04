// CPP RawChallengeState의 Client CS21328BYTE와 최초 한 번의 공통 좌표를 보존한다. 서버 CCh와 별도 물리다.
export const CHALLENGE_BYTES=0x5350,CHALLENGE_BATTLE_OFFSET=8,CHALLENGE_BATTLE_BYTES=0x124,CHALLENGE_BATTLES=10; // CS 전체 크기와 첫 두DWORD 뒤의 실제 전투10기록이다.
export const CHALLENGE_PARTICIPANT_OFFSET=0xb70,CHALLENGE_PARTICIPANT_BYTES=0x1cc,CHALLENGE_PARTICIPANTS=40; // 각460BYTE 참가자40개가 CS 끝까지 이어진다.
// 보호 PE의 double 각도와 float32 각도 증가량이며 수학 pi/4로 대체하지 않는다.
const ANGLE=(()=>{const view=new DataView(new ArrayBuffer(8));view.setBigUint64(0,0x3fe921f9f01b866en,true);return view.getFloat64(0,true);})(),STEP=(()=>{const view=new DataView(new ArrayBuffer(4));view.setUint32(0,0x3f32b8b8,true);return view.getFloat32(0,true);})();
const RINGS=9; // Native std::array의 고정 링9개이며 JS 배열의 가변 length를 사용하지 않는다.
// 같은 Client가 CS 재생성/Reset 뒤에도 보유하는 BSS·float32 저장소다.
export function createChallengeGeometry() { return{initialized:0,radii:new Float32Array(2),width:0,height:0,origin:new Float32Array(2),ring:Array.from({length:RINGS},()=>new Float32Array(2)),grid:Array.from({length:CHALLENGE_PARTICIPANTS},()=>new Float32Array(2))}; }
// 실제 기록 전체 폭을 확인한 뒤 두DWORD→참가자40→전투10 순서로 지운다.
export function resetChallengeState(bytes) {
    if(!(bytes instanceof Uint8Array)||bytes.length!==CHALLENGE_BYTES)throw new RangeError('CS 초기화의 실제21328BYTE 필요');
    bytes.fill(0,0,8);bytes.fill(0,CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_OFFSET+CHALLENGE_PARTICIPANTS*CHALLENGE_PARTICIPANT_BYTES);bytes.fill(0,CHALLENGE_BATTLE_OFFSET,CHALLENGE_BATTLE_OFFSET+CHALLENGE_BATTLES*CHALLENGE_BATTLE_BYTES);
}
// Windows CPP의 double 중간값과 명시 float32 저장 위치만 사용한다. grid0은 현재 입력을 보존한다.
function initializeGeometry(geometry) {
    if(geometry.initialized)return;const side=Math.floor(Math.sqrt(20)),square=Math.fround(side*8),radius=side*8/(2*Math.cos(ANGLE)),center=Math.fround(44+radius);let index=1;
    while(index<CHALLENGE_PARTICIPANTS) { // 같은4×4 행/열 순회를 반복해39번까지 채운다.
        for(let row=0;row<side;row++) { // 매 사각 순회는0행부터 시작한다.
            if(index>=CHALLENGE_PARTICIPANTS)break;
            for(let column=0;column<side&&index<CHALLENGE_PARTICIPANTS;column++) { // 저장 직전의 현재 번호 홀짝으로 y를 보정한다.
                const half=square*0.5;geometry.grid[index][0]=column*8+center-half+13;geometry.grid[index][1]=row*8+center-half-((index&1)?0:2);index++;
            }
        }
    }
    let angle=0;const ringRadius=30+radius;
    for(let index=0;index<RINGS;index++) { //0..8의9쌍을 쓰며 마지막 증가 각도는 저장하지 않는다.
        const point=geometry.ring[index]; // 원문의 현재 고정 링 한 쌍만 빌린다.
        point[0]=Math.cos(angle)*ringRadius+center+13;point[1]=Math.sin(angle)*ringRadius+center;angle+=STEP;
    }
    geometry.origin[1]=center;geometry.radii[0]=12+radius;geometry.radii[1]=radius+4;geometry.origin[0]=center+13;geometry.width=Math.trunc(center*2+26);geometry.height=Math.trunc(center*2);geometry.initialized=1;
}
// 덮인 자식 생성자 효과를 합성하지 않고 최종 기록 Reset 뒤 최초 좌표만 계산한다.
export function constructChallengeState(bytes,geometry) { resetChallengeState(bytes);initializeGeometry(geometry); }
