// R CCh의 실제 기록 배치/생성자와 프로세스 최초 float32 좌표 표다. 근거: cpppj/src/root/ChallengeState.cpp.

// 실제 CCh 요청 크기·참가자/전투/연결 배치이며 Client 배열과 다르다.
export const ROOT_CHALLENGE_BYTES=0x2b80,ROOT_CHALLENGE_PARTICIPANT_OFFSET=0xd78,ROOT_CHALLENGE_PARTICIPANT_BYTES=188,ROOT_CHALLENGE_PARTICIPANTS=40;
// 실제 전투10개·각344BYTE와 마지막 초기화 카운터/미작성 DWORD의 접합이다.
export const ROOT_CHALLENGE_BATTLE_OFFSET=8,ROOT_CHALLENGE_BATTLE_BYTES=344,ROOT_CHALLENGE_BATTLES=10,ROOT_CHALLENGE_CONNECTION_OFFSET=0x2ad8,ROOT_CHALLENGE_COUNTER_OFFSET=0x2b78;
// PE004bdac0의 double 각도와0044cc5d의 float32 증가량을 비트로 복원한다.
const ANGLE=(()=>{const view=new DataView(new ArrayBuffer(8));view.setBigUint64(0,0x3fe921f9f01b866en,true);return view.getFloat64(0,true);})(),STEP=(()=>{const view=new DataView(new ArrayBuffer(4));view.setUint32(0,0x3f32b8b8,true);return view.getFloat32(0,true);})();
// 원문 지역 격자 간격8과 PE의 x 보정13이다.
const SPACING=8,X_OFFSET=13;

// CCh 재생성에서도 같은 프로세스 owner가 보관할 최초 BSS 좌표 표다.
export function createRootChallengeGeometry() { return{initialized:0,radii:new Float32Array(2),width:0,height:0,ring:Array.from({length:10},()=>new Float32Array(2)),grid:Array.from({length:40},()=>new Float32Array(2)),origin:new Float32Array(2)}; }
// 최초 계산이 끝난 뒤에만 initialized=1을 쓴다. ring/grid0은 기존 바이트를 보존한다.
export function initializeRootChallengeGeometry(geometry) {
    if(geometry.initialized)return;const root=Math.fround(Math.sqrt(20)),side=Math.floor(root),radius=Math.fround(side*SPACING/(2*Math.cos(ANGLE))),center=Math.fround(44+radius),ringRadius=Math.fround(30+radius);let gridIndex=1;
    // 같은4×4 행/열 순회를 반복해1..39를 채운다.
    while(gridIndex<40){
        // 다음 사각 순회는 행0부터 다시 읽는다.
        for(let row=0;row<side&&gridIndex<40;row++){
            // 좌표 홀짝은 현재 저장 번호를 사용하고 각 결과를 float32에 저장한다.
            for(let column=0;column<side&&gridIndex<40;column++){const half=side*SPACING/2;geometry.grid[gridIndex][0]=Math.fround(column*SPACING+center-half+X_OFFSET);geometry.grid[gridIndex][1]=Math.fround(row*SPACING+center-half-((gridIndex&1)?0:2));gridIndex++;}
        }
    }
    let angle=0;
    // 각 점 작성 뒤 다음 각도를 float32 지역에 다시 저장한다.
    for(let index=1;index<10;index++){geometry.ring[index][0]=Math.fround(Math.cos(angle)*ringRadius+center+X_OFFSET);geometry.ring[index][1]=Math.fround(Math.sin(angle)*ringRadius+center);angle=Math.fround(angle+STEP);}
    // 실제 두 반경도 각각 float32로 저장한다.
    for(let index=0;index<2;index++)geometry.radii[index]=Math.fround(4+(1-index)*8+radius);
    geometry.origin[0]=Math.fround(center+X_OFFSET);geometry.origin[1]=center;geometry.width=Math.trunc(center*2+26);geometry.height=Math.trunc(center*2);geometry.initialized=1;
}
// 두 DWORD→참가자→전투→연결표→카운터만 지우고 마지막+2b7c DWORD는 유지한다.
export function resetRootChallengeState(bytes) {
    if(!(bytes instanceof Uint8Array)||bytes.length!==ROOT_CHALLENGE_BYTES)throw new RangeError('R CCh 초기화의 실제2b80BYTE 필요');bytes.fill(0,0,8);bytes.fill(0,ROOT_CHALLENGE_PARTICIPANT_OFFSET,ROOT_CHALLENGE_PARTICIPANT_OFFSET+ROOT_CHALLENGE_PARTICIPANTS*ROOT_CHALLENGE_PARTICIPANT_BYTES);bytes.fill(0,ROOT_CHALLENGE_BATTLE_OFFSET,ROOT_CHALLENGE_BATTLE_OFFSET+ROOT_CHALLENGE_BATTLES*ROOT_CHALLENGE_BATTLE_BYTES);bytes.fill(0,ROOT_CHALLENGE_CONNECTION_OFFSET,ROOT_CHALLENGE_CONNECTION_OFFSET+ROOT_CHALLENGE_PARTICIPANTS*4);bytes.fill(0,ROOT_CHALLENGE_COUNTER_OFFSET,ROOT_CHALLENGE_COUNTER_OFFSET+4);
}
// 자식의 일시 초기화는 뒤 Reset으로 덮이므로 최종 기록/최초 좌표 외 임의 효과를 추가하지 않는다.
export function constructRootChallengeState(bytes,geometry) { resetRootChallengeState(bytes);initializeRootChallengeGeometry(geometry); }
