// CCh 전투 재생성·가상 참가자·배치의 현재 난수 소비를 보존한다. 근거: cpppj/src/root/ChallengePeriodic.cpp.
import {readRootField as read,putRootField as put,copyRootBytes as copy} from './challenge-detail.js';
import {initializeRootParticipant} from './participant-state.js';

// PE004cd538의 실제25개 ASCII 이름이다. 참가자 생성자의 공백 제거를 미리 적용하지 않는다.
const NAMES=Object.freeze(['JiMBoB','killer','torpedo','Sgt Bilko','zippy','uppity','psi-master','fanTom','WillyW','JQuest','CaptX','DollarDog','MasterMind','Oinker','PKarpas','Sammy','BB_Ghali','KJohnson','Scratcher','SMeyer','CheeseBoy','ZeroDog','StickMyEye','Mariah','gypsy']);
// 같은 현재 view의 실제 float32/double 폭을 읽고 잘못된 물리는 DataView가 거부한다.
const view=(bytes)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength);
// 위치 쓰기는 원문의 float32 저장 경계를 적용한다.
const putFloat=(bytes,at,value)=>view(bytes).setFloat32(at,value,true);
// dx/dy를 먼저 float32로 저장하고 double 곱/합 뒤 최종 거리만 float32에 저장한다.
function distance(x,y,point) { const dx=Math.fround(x-point[0]),dy=Math.fround(y-point[1]);return Math.fround(dx*dx+dy*dy); }

// 초기0 identity6에 두 난수의 형상/색과 bit100만 쓴다.
export function rootRandomIdentity(runtime) { const identity=new Uint8Array(6);identity[0]=runtime._random.next()%21;identity[3]=runtime._random.next();identity[1]|=1;return identity; }
//26개 난수를 형상→22능력비트→BYTE→WORD 두 개 순서로 소비한다.
export function rootRandomCore(runtime) {
    const core=new Uint8Array(10);put(core,4,runtime._random.next()%10,1);
    // 기존 능력DWORD의 선택된22비트만 OR한다.
    for(let bit=0;bit<22;bit++)if(runtime._random.next()%1000<500)put(core,6,read(core,6)|(1<<bit));
    put(core,5,runtime._random.next()%3,1);put(core,2,runtime._random.next()%1000,2);put(core,0,read(core,2,2)+runtime._random.next()%100,2);return core;
}
// 같은344BYTE의 지정 필드/8회원/현재 게임 시각만 쓴다. 유효 진단이 복귀하면 뒤 쓰기를 계속한다.
export function rootInitializeBattle(runtime,challenge,battle,identity,position) {
    const record=runtime.battle(challenge,battle);if(read(record,0)&1)runtime.assertion('!isValid()',455);put(record,0,1);put(record,4,battle);if(!(identity instanceof Uint8Array)||identity.length!==6)throw new RangeError('R 전투 identity6BYTE 범위');copy(record,8,identity);putFloat(record,0x10,position[0]);putFloat(record,0x14,position[1]);record.fill(0,0x20,0x40);put(record,0x18,0xffffffff);put(record,0x1c,0x100);view(record).setFloat64(0x150,runtime._clock.game,true);
}
// 현재10전투와 원문의 stale 참가자0+10/+14를 조회한다. 유효성 필터를 추가하지 않는다.
export function rootFindPosition(runtime,challenge,center,distanceLimit=0,range=0) {
    distanceLimit|=0;range|=0;const threshold=distanceLimit?Math.imul(distanceLimit,distanceLimit):225,span=range?Math.imul(range,2):50;let bestDistance=0,best=null;
    // 각 후보는 y→x 난수를 소비하며 최대5개까지 현재 거리를 조회한다.
    for(let attempt=0;attempt<5;attempt++){
        const first=runtime._random.next();if(!span)throw new RangeError('R 배치 rand idiv의 원문0 제수');const y=(first|0)%span-Math.trunc(span/2),x=(runtime._random.next()|0)%span-Math.trunc(span/2),point=new Float32Array([center[0]+Math.fround(x),center[1]+Math.fround(y)]);let nearest=100000000;
        //0번과 비활성 레코드도 실제 위치 계산에 포함한다.
        for(let battle=0;battle<10;battle++){const record=view(runtime.battle(challenge,battle)),squared=distance(record.getFloat32(0x10,true),record.getFloat32(0x14,true),point);nearest=nearest<squared?nearest:squared;}
        //457ea6/eb2는 별도 참가자 순회 포인터 대신 같은 stale 전투 끝 주소를40회 읽는다.
        for(let participant=0;participant<40;participant++){const record=view(runtime.player(challenge,0)),squared=distance(record.getFloat32(0x10,true),record.getFloat32(0x14,true),point);nearest=nearest<squared?nearest:squared;}
        if(Math.fround(threshold)<nearest)return point;if(bestDistance<nearest){bestDistance=nearest;best=point;}
    }
    if(!best)throw new RangeError('R 배치의 원문 미초기화 best 위치 읽기 거부');return best;
}
// 현재 전투/참가자를 세고 삭제 대기·가상 참가자 관문 뒤 실제23h/20h 송신을 완료한다.
export async function rootChallengeTick(runtime,challenge) {
    let activeBattles=0,activePlayers=0;
    //1..9의 현재 유효 전투를 센다. 원문의 미사용 firstEmpty 지역은 외부 효과가 없다.
    for(let battle=1;battle<10;battle++)if(read(runtime.battle(challenge,battle),0)&1)activeBattles++;
    // 실제 참가자1..39의 현재 활성 비트만 센다.
    for(let participant=1;participant<40;participant++)if(read(runtime.player(challenge,participant),0x64)&1)activePlayers++;
    // 목표10은 fakeBattles 옵션과 무관하다. 매회 첫 빈 슬롯을 다시 검색한다.
    for(let count=activeBattles;count<10;count++){
        // await 뒤 다음 순회는 현재 유효 비트/삭제시각/옵션/게임 시각을 다시 읽는다.
        for(let battle=1;battle<10;battle++){
            const record=runtime.battle(challenge,battle);if((read(record,0)&1)||!(Number(runtime._options.battleDeadTime)<runtime._clock.game-view(record).getFloat64(0x150,true)))continue;const position=new Float32Array(runtime._store.geometry().ring[battle]),identity=runtime.invoke('randomIdentity');runtime.invoke('initializeBattle',challenge,battle,identity,position);await runtime.broadcast(challenge,runtime.invoke('battlePacket',challenge,battle,false));break;
        }
    }
    if(!runtime._options.fakePlayers||activePlayers>=runtime._options.fakePlayers)return 1;
    // 옵션은 매회 다시 읽는다. count>39는 생성 시도와 clock/난수 소비 뒤에 판정한다.
    for(let count=activePlayers;count<runtime._options.fakePlayers;count++){
        let selected=0;
        // 빈칸이 없으면 원문처럼 마지막39번 포인터가 남는다.
        for(let participant=1;participant<40;participant++){
            selected=participant;const player=runtime.player(challenge,participant);if(read(player,0x64)&1)continue;const core=runtime.invoke('randomCore'),point=runtime.invoke('findPosition',challenge,new Float32Array([128,128])),identity=runtime.invoke('randomIdentity'),name=NAMES[runtime._random.next()%NAMES.length],position=new Uint8Array(8);putFloat(position,0,point[0]);putFloat(position,4,point[1]);initializeRootParticipant(player,participant,0,name,identity,core,position,0,runtime._hooks.participantClock);
            if(runtime._random.next()%4<3){
                const roll=runtime._random.next(),divisor=(runtime._options.fakeBattles-1)|0;if(!divisor)throw new RangeError('R fake battle rand idiv의 원문0 제수');const chosen=(((roll|0)%divisor)+1)>>>0,battle=runtime.battle(challenge,chosen);
                if(read(battle,0)&1){
                    let free=0;
                    // 실제8칸 중 빈칸이4보다 많을 때만 참가자를 배정한다.
                    for(let slot=0;slot<8;slot++)if(!read(battle,0x20+slot*4))free++;
                    if(free>4){
                        put(player,0xa4,chosen);let member=-1;
                        // 첫 빈칸에 쓰고 원문 진단 뒤-1 반환 경계를 유지한다.
                        for(let slot=0;slot<8;slot++)if(!read(battle,0x20+slot*4)){put(battle,0x20+slot*4,participant);member=slot;break;}
                        if(member<0)runtime.assertion('false',441);put(player,0xa8,member);if(free===8)put(player,0x64,read(player,0x64)|4);
                    }
                }
            }
            break;
        }
        if(count>39)return 1;if(!selected){runtime.assertion('c',5516);throw new RangeError('R 가상 참가자의 원문 NULL 포인터 읽기 거부');}await runtime.broadcast(challenge,runtime.invoke('playerPacket',challenge,selected,false));
    }
    return 1;
}

// 후속 전투 시작/재배치도 같은 난수·생성·배치 본문을 재사용한다. 최종 owner 조립은 별도 단위다.
export const ROOT_CHALLENGE_PERIODIC_OPERATIONS=Object.freeze({randomIdentity:rootRandomIdentity,randomCore:rootRandomCore,initializeBattle:rootInitializeBattle,findPosition:rootFindPosition,tick:rootChallengeTick});
