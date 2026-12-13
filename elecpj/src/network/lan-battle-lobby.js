// LanBattleLobby.cpp의 별도 로컬 TCP/MOD 제어 수명이다. Native Player/Ready/World를 만들거나 변경하지 않는다.
import {LocalTcpTransport} from './local-tcp-transport.js';
import {LanSocketPort} from './lan-socket-port.js';
import {RawConnectionRegistry} from '../../../webpj/www/core/raw-connection-registry.js';
import {PacketExecutionLedger} from './packet-execution-ledger.js';
import {decodeOriginalText} from '../../../webpj/www/assets/text-encoding.js';
import {LanBattleRoutes} from './lan-battle-routes.js';
import {assertDeliveryOwner} from './delivery-owner.js'; // 실제 완료 전후 같은 Client/World의 동기 소유자를 검사한다.
import {LobbyCommand as CMD,LOBBY_PACKET_TYPE as TYPE,LOBBY_ENVELOPE_BYTES as HEAD,LOBBY_ZONE_HEADER_BYTES as ZONE_HEAD,LOBBY_ZONE_CLIENT_BYTES as ZONE_CLIENT,readLobbyWord as read,putLobbyWord as put,readLobbyText as text,copyLobbyText as copy,validateLobbyName as nameInput,validateLobbyPorts as portsInput,encodeLobbyEnvelope,lobbyPeerText,lobbyAdvertisedPort} from './lan-lobby-wire.js';
// 공개 명단은 원문 const span의 값만 빌리며 caller가 현재 합의를 변경하지 못한다.
const roster=(entries)=>Object.freeze(entries.map((entry)=>Object.freeze({...entry})));
// 한 현재 Client의 Player 주소/수명/시계·채널을 빌리고 소켓은 Host/Join에서만 연다.
export class LanBattleLobby {
    #players;#lifetime;#now;#channel;#mods;#execution; // 같은 장기 입력이며 실제 게임의 연결표는 받지 않는다.
    #registry=new RawConnectionRegistry();#tcp=null; // 이 대기실 전용 연결표와 실제 TCP owner다.
    #host=false;#open=false;#starting=false;#joinSent=false;#ackSent=false;#ready=false;#taken=false; // 제어 단계이며 Native 성공 값과 구별한다.
    #subscriber=0;#gamePort=0;#zoneId=0;#hostGamePort=null;#serverAddress=new Uint8Array(20);#admittedBattle=null; // 현재 명시 ID/광고 포트/합의/실제 서버 주소다.
    #name='';#error='';#warning='';#participants=roster([]); // 실제 현재 명단과 fatal/개별 거부를 분리한다.
    #tokens=new Map();#peerGamePorts=new Map();#acknowledged=new Set();#rejecting=new Set();#pendingSince=new Map(); // 현재 실제 token/슬롯/광고 값과 ACK/최초 관측 시각이다.
    #frozenZone=new Uint8Array(0);#frozenRoutes=null;#deadline=0; // Start에서 고정한 요청과 원문 벽시각 마감이다.
    #opening=null;#polling=false;#disposed=false;#disposal=null; // 비동기 OS 준비/현재 Poll/최종 반납의 JS 대여다.
    #ioPoll=null; // 실제 한 순회의 완료 Promise이며 중복 caller와 최종 종료가 같은 대여를 기다린다.
    // 생성은 현재 주소/owner/실제 벽시계만 확인한다. 채널은 Client가 소유하고 이 객체는 자기 소켓만 반납한다.
    constructor(players,lifetime,wallSeconds,channel,mods=null,execution=null){
        if(!(players instanceof Uint8Array)||players.length!==1620||!lifetime||typeof wallSeconds!=='function'||!(channel instanceof LanSocketPort)||(execution!==null&&!(execution instanceof PacketExecutionLedger))||(mods!==null&&!mods.config))throw new TypeError('LAN 대기실의 실제 Player/장기 owner/벽시계/채널 누락');
        this.#players=players;this.#lifetime=lifetime;this.#now=wallSeconds;this.#channel=channel;this.#mods=mods;this.#execution=execution;
    }
    // 최종 반납한 owner를 다음 Client의 대기실로 재사용하지 않는다.
    #live(){if(this.#disposed||!this.#lifetime)throw new Error('반납한 LAN 대기실');}
    // 같은 실제 전송/별도 등록표·현재 정책과 wire 수신기를 한 번만 구성한다.
    #prepare(){
        if(this.#tcp||this.#open)throw new Error('LAN 대기실 새 수명 필요');const hooks={now:()=>Math.trunc(this.#now())>>>0,record:()=>{},execution:this.#execution,executionChannel:'lobby',terminate:(connection)=>this.#tcp.close(connection.sender|0),close:()=>{},release:()=>{}};
        this.#tcp=new LocalTcpTransport(this.#players,this.#host,hooks,this.#channel,this.#registry);
        if(this.#mods)this.#tcp.setModAdmission({rules:{verifyBattle:false,verifySeed:false,sendEmptyProfile:true},offer:()=>({config:this.#mods.config,battleId:this.#zoneId,seed:0}),accepted:(_incoming,offer)=>{this.#admittedBattle=offer.battleId;this.#warning='';},rejected:(_incoming,code,id)=>{const message=code+(id?':'+id:'');if(this.#host)this.#warning=message;else this.#error=message;}});
        const dispatch=this.#tcp.dispatch;dispatch.observe(TYPE,null);dispatch.version(TYPE,1,0);dispatch.requireLength(TYPE,0xffff);dispatch.register(TYPE,(_sender,connection,bytes)=>{try{this.#receive(connection,bytes);}catch(error){if(error instanceof RangeError){if(!this.#host)this.#error='LAN 대기실 서버의 명단/제어 범위가 잘못됐습니다.';}else if(error instanceof TypeError){if(!this.#host)this.#error='LAN 대기실 서버의 명단/제어 형식이 잘못됐습니다.';}else throw error;this.#tcp.close(connection.sender|0);}});this.#open=true;
    }
    // Node의 실제 OS 준비 완료까지 수명을 빌리며 취소한 준비가 늦게 소켓을 다시 열지 못하게 한다.
    async #openDevice(task){this.#opening=task;try{await task;if(this.#disposed||!this.#open){this.#tcp.closeAll();throw new Error('LAN 대기실 준비 중 반납/취소');}}finally{if(this.#opening===task)this.#opening=null;}}
    // 현재 실제 노드의 가상 직접 송신으로 제어 포장만 보낸다. 게임 Player gate를 적용하지 않는다.
    #send(token,command,payload=new Uint8Array(0)){this.#registry.sendDirect(token,encodeLobbyEnvelope(command,this.#gamePort,payload));}
    // 실제 가입 순서의 고유 슬롯/ID와 이름/주소를 전체 가변 Zone에 작성한다.
    #zone(){
        if(!this.#participants.length||this.#participants.length>8)throw new Error('LAN Zone 실제 참가자1~8명 필요');const bytes=new Uint8Array(ZONE_HEAD+this.#participants.length*ZONE_CLIENT).fill(255);bytes[0]=1;bytes[1]=0x1a;put(bytes,2,bytes.length,2);put(bytes,4,0xb8000112);put(bytes,8,0,2);put(bytes,10,this.#zoneId);bytes[14]=this.#participants.length;
        for(let index=0;index<this.#participants.length;index++){const participant=this.#participants[index],at=ZONE_HEAD+index*ZONE_CLIENT;bytes[at]=participant.slot;put(bytes,at+1,participant.subscriber);put(bytes,at+5,0);copy(bytes,at+9,32,participant.name);copy(bytes,at+41,30,participant.address);}return bytes; // 원문71BYTE의 남은 stale 기본값255를 보존한다.
    }
    // 원격 명단의 실제 폭·고유성·자기 ID/MOD 전투를 확인하고 끝까지 성공한 뒤에만 현재 명단을 교체한다.
    #readZone(bytes){
        if(bytes.length<ZONE_HEAD||bytes[0]!==1||bytes[1]!==0x1a||read(bytes,2,2)!==bytes.length||!bytes[14]||bytes[14]>8||bytes.length!==ZONE_HEAD+bytes[14]*ZONE_CLIENT)throw new TypeError('LAN 대기실 Zone 형식 오류');if(this.#mods&&(this.#admittedBattle===null||read(bytes,10)!==this.#admittedBattle))throw new TypeError('LAN MOD battle identity differs from Zone');
        const entries=[],ids=new Set(),slots=new Set();let own=false;for(let index=0;index<bytes[14];index++){const at=ZONE_HEAD+index*ZONE_CLIENT,participant={slot:bytes[at],subscriber:read(bytes,at+1),name:text(bytes,at+9,32),address:text(bytes,at+41,30)};nameInput(participant.name);if(participant.slot>=8||!participant.subscriber||ids.has(participant.subscriber)||slots.has(participant.slot))throw new TypeError('LAN 대기실 참가자 중복/번호 오류');ids.add(participant.subscriber);slots.add(participant.slot);own=own||participant.subscriber===this.#subscriber;entries.push(participant);} // 실제 순서/번호를 새 슬롯으로 재배치하지 않는다.
        if(!own)throw new TypeError('LAN 대기실 명단에 자기 subscriber 없음');this.#participants=roster(entries);this.#zoneId=read(bytes,10);
    }
    // 명단 변경 때 현재 연결된 원격 token에만 실제 Roster를 전달한다.
    #publish(){const zone=this.#zone();for(const token of this.#tokens.values())this.#send(token,CMD.Roster,zone);}
    // 자기 광고 값·최초 host 포트·원격 주소의 마지막 광고 포트로 독립 불변 경로를 고정한다.
    #freezeRoutes(){const entries=[];for(const participant of this.#participants){let port=this.#gamePort;if(participant.subscriber!==this.#subscriber){if(participant.slot===0){if(this.#hostGamePort===null)throw new TypeError('Missing LAN host advertised port');port=this.#hostGamePort;}else port=lobbyAdvertisedPort(participant.address);}entries.push([participant.subscriber,port]);}return new LanBattleRoutes(entries);}
    // 실제 제어 프레임은 현재 역할/단계에서만 소비한다. 잘못된 상대 연결 하나만 닫는다.
    #receive(connection,bytes){
        const token=this.#registry.tokenFor(connection),id=connection.sender|0;if(this.#rejecting.has(token))return;if(bytes.length<HEAD||bytes[4]!==78||bytes[5]!==82||bytes[6]!==76||bytes[7]!==49||!read(bytes,9,2)){this.#tcp.close(id);return;}const command=bytes[8],payload=bytes.subarray(HEAD),advertisedPort=read(bytes,9,2);
        if(this.#host&&command===CMD.Join){
            if(this.#starting||id>=0||payload.length!==36){this.#tcp.close(id);return;}const incoming=read(payload,0),incomingName=text(payload,4,32);nameInput(incomingName);const duplicate=this.#participants.some((participant)=>participant.subscriber===incoming);
            if(!incoming||duplicate||this.#participants.length>=8){const reason=duplicate?'동일한 Fort ID가 이미 참가했습니다.':'대기실이 가득 찼거나 Fort ID가 잘못됐습니다.';this.#send(token,CMD.Reject,new TextEncoder().encode(reason+'\0'));this.#rejecting.add(token);return;}
            let slot=1;while(this.#participants.some((participant)=>participant.slot===slot))slot++; // 원문0~7 중 실제 빈 번호만 선택한다.
            this.#tcp.assignConnection(id,slot+1);this.#participants=roster([...this.#participants,{slot,subscriber:incoming,name:incomingName,address:lobbyPeerText(connection.address,advertisedPort)}]);this.#tokens.set(slot,token);this.#peerGamePorts.set(token,advertisedPort);this.#pendingSince.delete(token);this.#publish();return;
        }
        if(this.#host&&(!this.#peerGamePorts.has(token)||this.#peerGamePorts.get(token)!==advertisedPort)){this.#tcp.close(id);return;}
        if(this.#host&&command===CMD.Acknowledge&&this.#starting&&payload.length===4&&read(payload,0)===this.#zoneId){for(const [slot,current] of this.#tokens)if(current===token){this.#acknowledged.add(slot);return;}return;} // 실제 해당 연결의 고정 슬롯만 ACK한다.
        if(!this.#host&&id===9){
            if(this.#hostGamePort!==null&&this.#hostGamePort!==advertisedPort)throw new TypeError('LAN host game port changed after roster');this.#hostGamePort=advertisedPort;
            if(command===CMD.Reject){const reason=text(payload,0,payload.length);this.#error=decodeOriginalText(Uint8Array.from(reason,(letter)=>letter.charCodeAt(0)));return;}
            if(command===CMD.Roster&&!this.#starting){this.#readZone(payload);this.#deadline=0;return;}
            if(command===CMD.Start&&!this.#starting){this.#readZone(payload);this.#frozenRoutes=this.#freezeRoutes();this.#starting=true;this.#frozenZone=payload.slice();const ack=new Uint8Array(4);put(ack,0,this.#zoneId);this.#send(token,CMD.Acknowledge,ack);this.#ackSent=true;this.#deadline=this.#now()+20;return;}
        }
        this.#tcp.close(id);
    }
    // 대기 중 이탈은 명단에서 빼고 Start 뒤 ACK 없는 이탈은 현재 실패로 남긴다.
    #retireDisconnected(){let changed=false;for(const [slot,token] of this.#tokens){if(!this.#registry.owns(token)||!this.#tcp.isOpen(slot+1)){if(this.#starting){if(!this.#acknowledged.has(slot))this.#error='시작 확인 전에 참가자 연결이 끊겼습니다.';continue;}this.#peerGamePorts.delete(token);this.#participants=roster(this.#participants.filter((participant)=>participant.slot!==slot));this.#tokens.delete(slot);changed=true;}}if(changed)this.#publish();}
    // 실제 host 자신만 등록한 뒤 별도 listener를 연다. OS 실패 앞의 원문 접두는 유지한다.
    async host(subscriber,name,lobbyPort,gamePort,zoneId){this.#live();nameInput(name);portsInput(lobbyPort,gamePort);if(!Number.isInteger(subscriber)||subscriber<1||subscriber>0xffffffff||!Number.isInteger(zoneId)||zoneId<0||zoneId>0xffffffff)throw new TypeError('LAN host Fort/Zone DWORD 범위');if(this.#tcp||this.#open)throw new Error('LAN host 새 대기실 수명 필요');this.#host=true;this.#subscriber=subscriber;this.#name=name;this.#gamePort=gamePort;this.#zoneId=zoneId;this.#prepare();this.#participants=roster([{slot:0,subscriber,name,address:''}]);await this.#openDevice(this.#tcp.listen(lobbyPort));}
    // 실제 비동기 접속/MOD 합의 전에는 Join을 보내지 않는다. 로컬 게임 포트와 host 대상 포트를 분리한다.
    async join(subscriber,name,address,lobbyPort,gamePort){this.#live();nameInput(name);portsInput(lobbyPort,gamePort);if(!Number.isInteger(subscriber)||subscriber<1||subscriber>0xffffffff)throw new TypeError('LAN client Fort ID DWORD 범위');if(this.#tcp||this.#open)throw new Error('LAN client 새 대기실 수명 필요');this.#subscriber=subscriber;this.#name=name;this.#gamePort=gamePort;this.#prepare();this.#deadline=this.#now()+30;await this.#openDevice(this.#tcp.connect(address,lobbyPort,9));}
    // 현재 합의 명단/경로를 먼저 고정하고 실제 각 원격 ACK를 기다린다.
    start(){this.#live();if(this.#polling)throw new Error('LAN Start의 실제 Poll 완료 필요');if(!this.#open||!this.#host||this.#starting||this.#error)throw new Error('LAN 시작의 정상 host 대기실 필요');this.#frozenZone=this.#zone();this.#frozenRoutes=this.#freezeRoutes();this.#starting=true;this.#deadline=this.#now()+20;for(const token of this.#tokens.values())this.#send(token,CMD.Start,this.#frozenZone);}
    // 실제 수신 callback 바깥에서만 ready/timeout을 확정한다. World/Native State는 예약하지 않는다.
    poll(){
        this.#live();if(!this.#open||this.#error||this.#taken)return;if(this.#polling||this.#opening)throw new Error('LAN Poll 재진입/OS 준비 중');this.#polling=true;
        try{this.#tcp.flush();this.#tcp.poll();if(this.#host){this.#retireDisconnected();const pending=this.#registry.cleanup().pending,now=this.#now();for(let index=1;index<pending.length;index++){const token=pending[index];if(!token)continue;if(!this.#pendingSince.has(token))this.#pendingSince.set(token,now);if(this.#pendingSince.get(token)+30<=now)this.#tcp.close(-index);}for(const token of this.#pendingSince.keys())if(!this.#registry.owns(token))this.#pendingSince.delete(token);} // 실제 최초 관측 시각과 현재 token만 사용한다.
            else if(this.#tcp.status(9)<0||!this.#tcp.isOpen(9)){if(!this.#ackSent&&!this.#error)this.#error='LAN 대기실 서버 연결이 끊겼습니다.';}
            else if(!this.#joinSent&&this.#tcp.status(9)===1&&(!this.#mods||this.#tcp.modAdmissionReady(9))){this.#serverAddress=this.#tcp.address(9);const payload=new Uint8Array(36);put(payload,0,this.#subscriber);copy(payload,4,32,this.#name);this.#send(this.#registry.tokenFor(this.#tcp.connection(9)),CMD.Join,payload);this.#joinSent=true;}
            this.#tcp.flush();if(this.#tcp.queuedBytes()===0){for(const token of this.#rejecting)if(this.#registry.owns(token))this.#tcp.close(this.#registry.node(token).sender|0);this.#rejecting.clear();if(this.#starting&&!this.#error&&(this.#host?this.#acknowledged.size===this.#tokens.size:this.#ackSent))this.#ready=true;} // 거부 사유/ACK가 실제 송신 큐로 넘어간 뒤에만 완료한다.
            if(!this.#ready&&this.#deadline!==0&&this.#deadline<=this.#now())this.#error='LAN 대기실 연결 또는 시작 확인 시간이 초과됐습니다.';
        }finally{this.#polling=false;}
    }
    // 실제 IO 응답과 Raw Run을 같은 순회에서 기다린다. 준비0/ACK/drain·다음 전투 예약은 합성하지 않는다.
    pollIoAsync(pendingState,assertCurrent){
        this.#live();if(this.#ioPoll)return this.#ioPoll;if(!this.#open||this.#error||this.#taken)return null;if(this.#polling||this.#opening)throw new Error('LAN 실제 IO Poll 재진입/OS 준비 중');
        if(typeof pendingState!=='function')throw new TypeError('LAN 실제 Raw Run 대기 조회 필요');assertDeliveryOwner(assertCurrent);this.#polling=true;
        const current=()=>{assertDeliveryOwner(assertCurrent);this.#live();if(!this.#open||this.#taken)throw new Error('닫힌 LAN 실제 IO Poll');}; // 취소/다른 World의 늦은 응답은 상태/명단에 적용하지 않는다.
        const pending=(async()=>{
            try{await this.#tcp.flushIoAsync(current);await this.#tcp.pollIoAsync(pendingState,current);current();
                if(this.#host){this.#retireDisconnected();const waiting=this.#registry.cleanup().pending,now=this.#now();
                    for(let index=1;index<waiting.length;index++){const token=waiting[index];if(!token)continue;if(!this.#pendingSince.has(token))this.#pendingSince.set(token,now);if(this.#pendingSince.get(token)+30<=now)this.#tcp.close(-index);} // 같은 실제 pending의 최초 관측/30초 제한이다.
                    for(const token of this.#pendingSince.keys())if(!this.#registry.owns(token))this.#pendingSince.delete(token); // 반납한 원래 token만 제거한다.
                }else if(await this.#tcp.statusIoAsync(9,current)<0||!this.#tcp.isOpen(9)){if(!this.#ackSent&&!this.#error)this.#error='LAN 대기실 서버 연결이 끊겼습니다.';}
                else if(!this.#joinSent&&await this.#tcp.statusIoAsync(9,current)===1&&(!this.#mods||this.#tcp.modAdmissionReady(9))){this.#serverAddress=this.#tcp.address(9);const payload=new Uint8Array(36);put(payload,0,this.#subscriber);copy(payload,4,32,this.#name);this.#send(this.#registry.tokenFor(this.#tcp.connection(9)),CMD.Join,payload);this.#joinSent=true;}
                current();await this.#tcp.flushIoAsync(current);current();
                if(this.#tcp.queuedBytes()===0){for(const token of this.#rejecting)if(this.#registry.owns(token))this.#tcp.close(this.#registry.node(token).sender|0);this.#rejecting.clear();if(this.#starting&&!this.#error&&(this.#host?this.#acknowledged.size===this.#tokens.size:this.#ackSent))this.#ready=true;} // 실제 ACK/송신 큐가 끝난 뒤만 인계 가능하다.
                if(!this.#ready&&this.#deadline!==0&&this.#deadline<=this.#now())this.#error='LAN 대기실 연결 또는 시작 확인 시간이 초과됐습니다.';
            }catch(error){if(!this.#disposed&&this.#open&&!this.#taken)throw error;}finally{this.#polling=false;}
        })();this.#ioPoll=pending;pending.then(()=>{if(this.#ioPoll===pending)this.#ioPoll=null;},()=>{if(this.#ioPoll===pending)this.#ioPoll=null;});return pending;
    }
    // 조회는 새 IO/프레임을 시작하지 않고 같은 진행 순회만 빌린다. 닫는 caller도 반납을 기다릴 수 있다.
    pendingIo(){return this.#ioPoll;}
    // 자기 제어 소켓만 닫고 Native 게임 연결표/Player/요청은 건드리지 않는다.
    close(){if(this.#tcp)this.#tcp.closeAll();this.#open=false;}
    isHost(){this.#live();return this.#host;} // 실제 제어 역할만 읽는다.
    starting(){this.#live();return this.#starting;} // Start 합의 단계만 읽는다.
    failed(){this.#live();return Boolean(this.#error);} // 개별 경고와 fatal을 구별한다.
    participants(){this.#live();return this.#participants;} // 현재 합의 명단의 불변 값 뷰다.
    error(){this.#live();return this.#error||this.#warning;} // 실제 실패/개별 거부 원인을 숨기지 않는다.
    // 실제 ACK/drain이 끝난 같은 요청만 한 번 인계하고 Node/Player 상태를 합성하지 않는다.
    takeBattle(){this.#live();if(!this.#ready||this.#taken||this.#error)return null;if((!this.#host&&this.#hostGamePort===null)||!this.#frozenRoutes)throw new Error('LAN start has no host game port/routes');const result={host:this.#host,zone:this.#host?this.#frozenZone.slice():new Uint8Array(0),serverAddress:this.#host?new Uint8Array(20):this.#serverAddress.slice(),gamePort:this.#host?this.#gamePort:this.#hostGamePort,mods:this.#mods,battleId:this.#zoneId,routes:this.#frozenRoutes};this.#taken=true;return result;}
    // OS 준비/실제 IO 순회를 취소 후 끝까지 기다리고 자기 TCP부터 반납한다. 동기 callback 안의 최종 종료는 계속 거부한다.
    dispose(){if(this.#disposal)return this.#disposal;if(this.#polling&&!this.#ioPoll)throw new Error('LAN 실제 Poll/callback 반납 전 최종 종료');this.#disposed=true;this.close();const opening=this.#opening,io=this.#ioPoll;this.#disposal=(async()=>{if(opening)try{await opening;}catch{/* 최초 OS 준비 오류는 Host/Join caller에 보존한다. */}if(io)await Promise.allSettled([io]);await this.#tcp?.dispose();this.#lifetime=null;})();return this.#disposal;}
}
