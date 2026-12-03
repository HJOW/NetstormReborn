// CCh Root 직접 통지와17h 원격 요약을 같은 현재 표에 연결한다. 근거: cpppj/src/root/Routing.cpp.
import {initializeRootParticipant,ROOT_PARTICIPANT_BYTES} from './participant-state.js';
import {readRootField as read,needRootChallenge as need} from './challenge-detail.js';
import {invokeRootPacketDirect} from './packet-dispatch-async.js';
import {sendRootChallenge,broadcastRootText,broadcastRootBuffer,setRootLoginBlocked,bindRootRouting} from './root-broadcast.js';

// 실제 CCh 참가자40개가 시작하는 원문 offset이며 Client Player 배열과 다르다.
const PARTICIPANT_OFFSET=0xd78;

// 장기 state/transport/challenges/defaults를 빌린다. 생성은 socket/게임/임의 참가자를 만들지 않는다.
export class RootRouting {
    // 같은 현재 모드/연결표·전송·CCh 물리·별도 전역 기본BYTE/프로세스 장치다.
    _state;_transport;_challenges;_defaults;_hooks;
    // hooks.log는 동기 로그, hooks.participantClock은 실제 현재 CRT clock 대응 장치다.
    constructor(state,transport,challenges,defaults,hooks={}) { this._state=state;this._transport=transport;this._challenges=challenges;this._defaults=defaults;this._hooks=hooks; }
    // 원문의 r.cpp 표현식/줄을 현재 lifecycle 진단 장치로 보낸다.
    _assert(expression,line) { need(this._transport.lifecycle().assertion)(expression,'c:\\ns\\r\\r.cpp',line); }
    // C++ array.at의 물리 범위를 유지하며 잘못된 현재 count를 정상 미등록 존으로 만들지 않는다.
    _token(zone) { if(zone<0||zone>=this._state.challenges.length)throw new RangeError('R 현재 Challenge 표 물리 범위');return this._state.challenges[zone]; }
    // NULL 직접 호출과 실제 network 양쪽이 같은17h receiver를 사용한다.
    install() { const dispatch=this._transport.packetHandlers();dispatch.observePacket(0x17,()=>{});dispatch.version(0x17,1,0);dispatch.requireLength(0x17,14);dispatch.registerDirect(0x17,(sender,connection,packet)=>this.receiveChange(sender|0,packet)); }
    // 비Root는 현재 일반1번에 송신하고 Root는 현재 receiver를 sender0/NULL로 직접 호출한다.
    async relay(challenge,packet) {
        if(!(this._state.modeFlags&4))this._assert('smModeFlags & smCHAL',247);const type=read(packet,1,1);if(type===0x7f||type===0x80)return;
        if(!(this._state.modeFlags&2)){const current=this._state.transceivers[1];if(current)await this._transport.send(current,packet);return;}
        const dispatch=this._transport.packetHandlers();if(type>0&&type<=dispatch.registrations.lastType&&dispatch.registration(type).receive)await invokeRootPacketDirect(dispatch,type,0,null,packet);
    }
    // 제공 R의 실제 후처리는 Root mode 진단 외 효과가 없다.
    rootPostChange() { if(!(this._state.modeFlags&2))this._assert('smModeFlags & smROOT',358); }
    // Root의 현재 local CCh receiver를 복합 sender/NULL로 직접 호출하고 완료를 기다린다.
    async sendChallenge(challenge,packet,descriptor=-1) { return sendRootChallenge(this,challenge,packet,descriptor); }
    // 첫NUL 문자열을 UTF-8/raw BYTE와 실제 종단 길이로 안내한다.
    async broadcastText(text,extended=false) { return broadcastRootText(this,text,extended); }
    // 명시 길이 raw 본문 전체를 일반/확장41h로 모든 현재 CCh에 안내한다.
    async broadcastBuffer(text,extended=false) { return broadcastRootBuffer(this,text,extended); }
    // 실제 DWORD 차단값을 현재 local CCh에 직접 전달한다.
    async setLoginBlocked(value) { return setRootLoginBlocked(this,value); }
    // CCh의 현재 통지·안내 장치를 같은 라우터의 비동기 API에 연결한다.
    bind(hooks) { bindRootRouting(this,hooks); }
    // 종료/음수송신자/현재 존·flags를 순서대로 검사하고 원격 mirror만 갱신한다.
    receiveChange(sender,packet) {
        sender|=0;if(this._state.exitRequested){need(this._transport.lifecycle().exit)(0);throw new Error('R Root 통지의 _exit 장치가 복귀했습니다');}
        if(sender<0){need(this._hooks.log)(9,'RootNotifyPlayerChange received from invalid transceiver, id == '+sender+'\n');return;}
        const zone=read(packet,5)|0;need(this._hooks.log)(29,'RootNotifyPlayerChange: id == '+sender+', chalId == '+zone+'\n');
        if(zone<1||zone>=this._state.challengeStateCount||!this._token(zone)){need(this._hooks.log)(9,'notify player change came from unexpected challenge state id\n');return;}
        if(!(read(this._challenges.bytes(this._state.challenges[zone]),4)&1))this.applyChange(this._state.challenges[zone],packet);if(this._state.modeFlags&2)this.rootPostChange();
    }
    // 삭제는0..39 첫subscriber, 가입은1..39 첫 비활성 칸을 선택한다. 중복 subscriber 관문은 없다.
    applyChange(challenge,packet) {
        const subscriber=read(packet,9),adding=read(packet,4,1);
        // 각 칸에서 같은 현재 CCh 물리를 다시 빌린다. 최초 삭제 대상만 실제188BYTE 전체를 지운다.
        for(let participant=adding?1:0;participant<40;participant++){
            const bytes=this._challenges.bytes(challenge),offset=PARTICIPANT_OFFSET+participant*ROOT_PARTICIPANT_BYTES;if(offset+ROOT_PARTICIPANT_BYTES>bytes.length)throw new RangeError('R mirror 참가자 실제 물리 범위');const player=bytes.subarray(offset,offset+ROOT_PARTICIPANT_BYTES);
            if(!adding){if(read(player,4)!==subscriber)continue;player.fill(0);return;}
            if(read(player,0x64)&1)continue;initializeRootParticipant(player,participant,subscriber,null,this._defaults.identity,this._defaults.core,this._defaults.position,0,this._hooks.participantClock);player[0x5e]=read(packet,13,1);return;
        }
    }
}
