// CCh 준비/시작/퇴장 요청의 현재 대상·명단·플래그를 보존한다. 근거: cpppj/src/root/ChallengeReady.cpp.
import {RootChallengeDirectoryView} from './root-directory.js';
import {readRootField as read,putRootField as put,copyRootBytes as copy,needRootChallenge as need} from './challenge-detail.js';

// 활성 여부와 무관하게 subscriber가 처음 같은 참가자0..39를 찾는다.0번도 정상 일치다.
function find(runtime,challenge,subscriber) { for(let candidate=0;candidate<40;candidate++)if(read(runtime.player(challenge,candidate),4)===subscriber)return candidate;return null; }

// 같은 mutable 입력·현재 target을 사용하고 실제 종료/전투 시작/퇴장 완료 뒤에만 다음 효과를 실행한다.
export async function rootReadyParticipant(runtime,challenge,participant,input) {
    participant>>>=0;const found=find(runtime,challenge,read(input,4));
    if(found===null){need(runtime._hooks.log)(9,'could not find player ['+read(input,4)+']: c:\\ns\\o\\ch.cpp 3264\n');const current=new RootChallengeDirectoryView(runtime._store.bytes(challenge)).transceiver(participant);if(!current)need(runtime._hooks.log)(0,'NULL transceiver <'+participant+'>: c:\\ns\\o\\ch.cpp 3268\n');else{await runtime._transport.terminate(current);need(runtime._hooks.log)(0,'Kicking Player\n');}return;}
    const target=runtime.player(challenge,found),battle=read(target,0xa4);if(battle>=10)return;const record=runtime.battle(challenge,battle);
    if(read(input,8)&0x4000){
        put(input,8,read(input,8)&~0x4000);put(input,8,read(input,8)&~2);
        // 22h 작성 뒤 현재 target 소속을 다시 읽어 공유 입력 별칭도 보존한다.
        for(let slot=0;slot<8;slot++){const member=read(record,0x20+slot*4);if(!member)continue;const player=runtime.player(challenge,member);put(player,0x64,read(player,0x64)&~2);const change=runtime.invoke('playerChange',challenge,member);await runtime.sendBattle(challenge,read(target,0xa4),change);}
    }
    put(target,0x64,read(target,0x64)&0x1f6d);put(target,0x64,(read(input,8)&0xffffe092)|read(target,0x64));let sailed=false;
    if(read(runtime.player(challenge,participant),0x64)&4){
        if(read(input,8)&0x10){
            let unready=0;
            // 첫 미준비 참가자에서 즉시 멈춘다. 폐기 pirate 제한/외부 검증은 추가하지 않는다.
            for(let slot=0;slot<8;slot++){const member=read(record,0x20+slot*4);if(!member)continue;const flags=read(runtime.player(challenge,member),0x64);if(!(flags&2)){unready++;break;}}
            if(!unready){await runtime.invoke('startBattle',challenge,read(target,0xa4));return;}
        }
        if(read(input,8)&8){
            const current=find(runtime,challenge,read(input,4));if(current===null)throw new RangeError('R 준비 퇴장의 원문 NULL 대상 읽기 거부');if(read(target,0xa4)!==read(runtime.player(challenge,current),0xa4))return;const banned=read(input,4);copy(record,0x10c,record.subarray(0x110,0x14c));put(record,0x148,banned);await runtime.invoke('sailOut',challenge,found,battle,false);sailed=true;
        }
    }
    const change=runtime.invoke('playerChange',challenge,found);
    if(!sailed){
        // 각 await 뒤 초기 target 전투의 다음 현재 명단을 읽고 같은 공유22h를 보낸다.
        for(let slot=0;slot<8;slot++){const member=read(record,0x20+slot*4);if(member)await runtime.send(challenge,member,change);}
    }else await runtime.broadcast(challenge,change);
}

// 실제 준비 본문만 고정 함수 표에 제공한다. StartBattle/SailOut은 전투 시작 단위가 공급한다.
export const ROOT_CHALLENGE_READY_OPERATIONS=Object.freeze({readyParticipant:rootReadyParticipant});
