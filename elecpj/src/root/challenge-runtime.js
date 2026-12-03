// CCh 현재 슬롯·공유 scratch/등록·종료 부모다. 근거: cpppj/src/root/ChallengeRuntime.cpp.
import {RootChallengeDirectoryView} from './root-directory.js';
import {readRootField as read,putRootField as put,rootChallengePacket,writeRootChallengeHeader,needRootChallenge as need} from './challenge-detail.js';
import {observeRootPacketFields} from './packet-observers.js';

// 같은 프로세스 전역/실제 하위 본문을 빌린다. 생성은 IO/등록/가짜 참가자를 실행하지 않는다.
export class RootChallengeRuntime {
    // 같은 현재 Root/전송·CCh/옵션·뉴스/시계·난수·프로세스 장치다. 하위 모듈도 이 참조만 빌린다.
    _state;_transport;_store;_options;_messages;_clock;_random;_hooks;
    // PE loader 최초0인5000BYTE scratch는 재초기화/packet 생성 때 본문을 지우지 않는다.
    #scratch=new Uint8Array(5000);
    // 별도 소스 단위의 실제 본문만 생성 시 연결한다. 누락을 빈 handler/성공 응답으로 만들지 않는다.
    #operations;
    // operations의 각 함수는(runtime,...인자) 계약이다. 최종 서버 owner가 모든 실제 이식 본문을 조립한다.
    constructor(state,transport,store,options,messages,clock,random,hooks={},operations={}) { this._state=state;this._transport=transport;this._store=store;this._options=options;this._messages=messages;this._clock=clock;this._random=random;this._hooks=hooks;this.#operations=Object.freeze({...operations}); }
    // 현재 선택된 실제 본문을 같은 runtime으로 호출한다. sync packet 결과와 async IO 결과의 종류를 유지한다.
    invoke(name,...args) { const operation=this.#operations[name];if(typeof operation!=='function')throw new Error('R CCh 실제 하위 본문 미연결:'+name);return operation(this,...args); }
    // 실제188BYTE 참가자0..39를 같은 현재 CCh에서 빌린다.
    player(challenge,participant) { participant>>>=0;if(participant>=40)throw new RangeError('R CCh 참가자40칸 범위');return this._store.bytes(challenge).subarray(0xd78+participant*188,0xd78+(participant+1)*188); }
    // 실제344BYTE 전투0..9를 같은 현재 CCh에서 빌린다.
    battle(challenge,battle) { battle>>>=0;if(battle>=10)throw new RangeError('R CCh 전투10칸 범위');return this._store.bytes(challenge).subarray(8+battle*344,8+(battle+1)*344); }
    // 현재 ch.cpp 표현식/줄 진단이 복귀하면 뒤의 원문 현재 쓰기를 계속한다.
    assertion(expression,line) { need(this._transport.lifecycle().assertion)(expression,'c:\\ns\\o\\ch.cpp',line); }
    // 실제 공유5000BYTE 전체를 빌린다. 다음 packet/재초기화에서 본문을 새0으로 채우지 않는다.
    sharedPacket() { return this.#scratch; }
    // 현재 등록 길이로 헤더만 쓰며 가변 타입은 선언4를 쓴다. 미작성 본문은 그대로 남긴다.
    shared(type) { const length=this._transport.packetHandlers().registration(type).length;writeRootChallengeHeader(this.#scratch,type,length===0xffff?4:length);return this.#scratch; }
    // 현재 참가자의 token이 있을 때만 실제 Send를 완료한다.
    async send(challenge,participant,packet) { const current=new RootChallengeDirectoryView(this._store.bytes(challenge)).transceiver(participant);if(current)await this._transport.send(current,packet); }
    // 원문40슬롯의 현재 token/valid 진단 뒤 Send가 token을 다시 읽게 한다.
    async broadcast(challenge,packet) {
        // await/진단 callback 뒤 다음 참가자의 현재 슬롯을 새로 읽는다.
        for(let participant=0;participant<40;participant++){const current=new RootChallengeDirectoryView(this._store.bytes(challenge)).transceiver(participant);if(!current)continue;if(!(read(this.player(challenge,participant),0x64)&1))this.assertion('chalPlayer[i].isValid()',2253);await this.send(challenge,participant,packet);}
    }
    // 논리10칸 관문 대신 DWORD 주소 계산/실제 물리 경계만 적용하는 원문 전투8명 송신이다.
    async sendBattle(challenge,battle,packet) {
        const at=(8+Math.imul(battle>>>0,344))>>>0,bytes=this._store.bytes(challenge);if(!(read(bytes,at)&1))return;
        // 각 await 뒤 같은 현재 전투 물리의 다음 참가자 번호를 다시 읽는다.
        for(let slot=0;slot<8;slot++){const participant=read(bytes,at+0x20+slot*4);if(participant)await this.send(challenge,participant,packet);}
    }
    // 같은 mutable 물리·NULL 가능한 메타 receiver와20종 observer/원문 길이·버전을 등록한다.
    installPacketObservers() {
        const dispatch=this._transport.packetHandlers();
        //41h 등록 version1과 실제 작성기의version3을 구별한다. 현재 진단은 매 호출 시 읽는다.
        for(const type of [0x10,0x17,0x1a,0x1b,0x1d,0x1e,0x1f,0x20,0x21,0x22,0x23,0x24,0x25,0x26,0x41,0x67,0x68,0x71,0x7b,0x87]){dispatch.observePacket(type,(packet,sending)=>observeRootPacketFields(type,packet,sending,this._transport.lifecycle().assertion));dispatch.version(type,1,0);}
        dispatch.requireLength(0x41,0xffff);dispatch.registerDirect(0x41,(sender,connection,packet)=>this.invoke('receiveChat',sender>>>0,packet));
        //83은 별도 observer/version을 추가하지 않는 수신 전용이며 실제 본문이 선택될 때만 필요하다.
        for(const[type,length]of [[0x10,8],[0x1e,14],[0x1f,12],[0x67,0xffff],[0x68,5],[0x71,0xffff],[0x83,176],[0x87,274]]){dispatch.requireLength(type,length);dispatch.registerDirect(type,(sender,connection,packet)=>this.invoke('receiveBattleControl',type,sender>>>0,packet));}
        dispatch.requireLength(0x1a,0xffff);dispatch.requireLength(0x1b,38);dispatch.requireLength(0x24,5);dispatch.requireLength(0x25,8);dispatch.observePacket(0x88,()=>{});dispatch.version(0x88,1,0);dispatch.requireLength(0x88,98);
    }
    // 현재 이전 전투를 고정한 뒤 Root 통지/삭제·현재 연결 close/0·삭제 명단·기존 전투 master 순서를 지킨다.
    async endParticipant(challenge,participant) {
        const oldBattle=read(this.player(challenge,participant),0xa4);need(this._hooks.log)(29,'Terminating '+participant+'\n');await this.invoke('notifyRoot',challenge,participant,false,0);await this.invoke('deletePlayer',challenge,participant);const bytes=this._store.bytes(challenge),current=read(bytes,0x2ad8+participant*4);
        if(current){if(this._transport.socketFlags(current)&0x2000)need(this._hooks.log)(29,'Remote Shutdown '+participant+'\n');await this._transport.close(current);put(this._store.bytes(challenge),0x2ad8+participant*4,0);}
        const packet=rootChallengePacket(0x21,50);put(packet,4,1,1);put(packet,5,participant,1);await this.broadcast(challenge,packet);if(oldBattle)await this.invoke('updateBattleMaster',challenge,oldBattle);
    }
    // 실제 로그인/주기 본체는 별도 이식 단위가 공급하며 반환 Promise/현재 정수 값을 그대로 유지한다.
    login(challenge,source,request) { return this.invoke('login',challenge,source,request); }
    // 메인 Step은 이 반환이 비동기일 때 완료된 정수까지 기다린다.
    tick(challenge) { return this.invoke('tick',challenge); }
}
