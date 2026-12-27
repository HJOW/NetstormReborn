// CCh 로그인 본문의 현재 참가자 게시·응답/명단·주소·뉴스와 실패 소유권을 보존한다. 근거: ChallengeLogin.cpp.
import {RootChallengeDirectoryView} from './root-directory.js';
import {readRootField as read,putRootField as put,rootTextBytes,putRootText,rootChallengePacket as packet,supplyRootAllocationInput,needRootChallenge as need,rootReachableAddress,rootNeedsReachableAddress} from './challenge-detail.js';

// 현대 CPP의 UTF-8 로그 문자열이다. wire 이름 자체는 raw BYTE로 보존한다.
const text=(bytes,at)=>new TextDecoder().decode(rootTextBytes(bytes,at));
// 같은 현재 CCh의 실제 연결 token을 읽고 복사 표를 만들지 않는다.
const connection=(runtime,challenge,participant)=>new RootChallengeDirectoryView(runtime._store.bytes(challenge)).transceiver(participant);
// 옵션 문자열의 첫NUL만 선택하며 길이는 UTF-8 BYTE 기준으로 작성한다.
function modBytes(input) { const bytes=typeof input==='string'?new TextEncoder().encode(input):input;if(!(bytes instanceof Uint8Array))throw new TypeError('R CCh MOD 실제 문자열 BYTE 필요');const end=bytes.indexOf(0);return bytes.subarray(0,end<0?bytes.length:end); }

// 이전 socket은 한 번만 소비하고 게시 이후 실패의 현재 참가자 상태를 되돌리지 않는다.
export async function rootChallengeLogin(runtime,challenge,source,request) {
    const name=rootTextBytes(request,46);
    // 최초 이름의 실제 길이만 순회하며 원문의 제외 문자/상위 BYTE를 요청 자체에서 X로 바꾼다.
    for(let offset=0;offset<name.length;offset++){const value=request[46+offset];if((value>=1&&value<0x30)||(value>=0x3a&&value<0x41)||(value>=0x5b&&value<0x61&&value!==0x5f)||value>=0x7b)request[46+offset]=0x58;}
    const socket=read(runtime._store.bytes(challenge),4)&2?await need(runtime._hooks.claimSocket)(read(request,41)):await need(runtime._hooks.createSocket)(),token=await runtime._transport.adoptTransferredStream(socket),peer=runtime._transport.socketPeerAddress(token);let status=0,published=false;
    try{
        // 실패 코드는 실제 거부 응답/flush/close 공통 꼬리에서만 전송한다.
        const attempt=async()=>{
            if(read(runtime._store.bytes(challenge),0x2b78)){status=6;return false;}
            const length=read(request,45,1);if(!length||rootTextBytes(request,46).includes(0xa0)||length>=23){status=4;return false;}
            // 현재 활성1..39 subscriber만 중복 검사한다. 비활성/0번은 거부 근거가 아니다.
            for(let participant=1;participant<40;participant++)if((read(runtime.player(challenge,participant),0x64)&1)&&read(runtime.player(challenge,participant),4)===read(request,11)){status=3;return false;}
            if(runtime._options.autoBanCheaters&&read(request,30,1)>140)await need(runtime._hooks.banAndSave)(read(request,11));if(await need(runtime._hooks.blockedSubscriber)(read(request,11)))return false;
            if(await need(runtime._hooks.blockedAddress)(need(runtime._hooks.addressText)(peer,false)))return false;
            if(runtime._options.killLowVersions&&(runtime._options.badMajorVersion|0)>=read(request,4,2)&&(runtime._options.badMinorVersion|0)>=read(request,6,2))return false;
            let joined=1;
            // 첫 빈칸을 게시한 뒤 실제 sender/버퍼·188BYTE 참가자를 원문 순서대로 초기화한다.
            for(;joined<40;joined++){if(read(runtime.player(challenge,joined),0x64)&1)continue;const bytes=runtime._store.bytes(challenge);if(read(bytes,0x2ad8+joined*4))runtime.assertion('!chTransceivers[i]',2585);put(bytes,0x2ad8+joined*4,token);published=true;runtime._transport.connection(token).sender=((read(bytes,0)&255)<<8)|joined;await runtime._transport.setBuffered(token,true);await runtime.invoke('initializePlayer',challenge,joined,request);break;}
            if(joined>=40){status=5;return false;}
            await runtime.invoke('notifyRoot',challenge,joined,true,read(request,36,1));await runtime.invoke('loginReply',token,1,read(request,11));
            const info=packet(0x26,0x505),mod=modBytes(runtime._options.mod??''),geometry=runtime._store.geometry();put(info,4,mod.length+1,2);put(info,6,16,1);put(info,7,geometry.width,1);put(info,8,geometry.height,1);putRootText(info,9,mod);const at=9+read(info,4,2),view=new DataView(info.buffer);view.setFloat32(at,geometry.origin[0],true);view.setFloat32(at+4,geometry.origin[1],true);
            // 현재 두 float32 반경만 뒤에 쓴다. 선언 길이/실제 송신 길이는 기존 observer가 결정한다.
            for(let radius=0;radius<2;radius++)view.setFloat32(at+8+radius*4,geometry.radii[radius],true);
            await runtime.send(challenge,joined,info);
            if(read(request,4,2)<=(runtime._options.badMajorVersion|0)&&read(request,6,2)<=(runtime._options.badMinorVersion|0)){const player=runtime.player(challenge,joined);put(player,0x64,read(player,0x64)|0x400);const extended=!(read(player,0xb0,2)<7&&read(player,0xb2,2)<2);await runtime.invoke('message',challenge,joined,runtime._options.badVersionMessage??'~w~3~EYour client is obsolete.\r\nInstall the current Netstorm 11.01 build.\r\n',new Uint8Array(1),extended);}
            // 현재 유효 전투0..9의 생성/설명을 각각 실제 송신 완료 뒤 다시 조회한다.
            for(let battle=0;battle<10;battle++)if(read(runtime.battle(challenge,battle),0)&1){await runtime.send(challenge,joined,runtime.invoke('battlePacket',challenge,battle,true));await runtime.send(challenge,joined,runtime.invoke('battleDescription',challenge,battle));}
            // IP 치환이 꺼져 있어도 parseAddress를 먼저 호출하는 원문 순서를 보존한다.
            for(let participant=0;participant<40;participant++){if(participant===joined||!(read(runtime.player(challenge,participant),0x64)&1))continue;await runtime.send(challenge,joined,runtime.invoke('playerPacket',challenge,participant,true));const find=await need(runtime._hooks.parseAddress)(runtime._options.ipFind),current=connection(runtime,challenge,participant);let address;if(runtime._options.useIPReplace&&read(find,4)===read(runtime._transport.connection(current).address,4)){if(runtime._options.ipReplace===null||runtime._options.ipReplace===undefined)throw new RangeError('R IP 대체 문자열의 원문 NULL 읽기 거부');address=runtime._options.ipReplace;}else address=rootReachableAddress(runtime,current,connection(runtime,challenge,joined));await runtime.invoke('addressPacket',challenge,participant,address,joined);}
            await runtime.broadcast(challenge,runtime.invoke('playerPacket',challenge,joined,false));const current=connection(runtime,challenge,joined),announced=need(runtime._hooks.addressText)(runtime._transport.connection(current).address,false);await runtime.invoke('addressPacket',challenge,joined,announced,0xffffffff);
            // 방송은 모두에게 같은 문자열을 보내므로, 서버 PC의 참가자가 뒤늦게 들어온 경우 이미 있던 다른 PC의 참가자에게는 닿는 주소를 한 번 더 보낸다. (2026-12-28 E3043)
            for(let participant=1;participant<40;participant++){if(participant===joined||!(read(runtime.player(challenge,participant),0x64)&1))continue;const recipient=connection(runtime,challenge,participant);if(recipient&&rootNeedsReachableAddress(runtime,current,recipient))await runtime.invoke('addressPacket',challenge,joined,rootReachableAddress(runtime,current,recipient),participant);}
            let flags='';
            // 현재 요청 flags를 매 항목마다 다시 읽고 원문 진단 문자열 순서/255BYTE 관문을 지킨다.
            for(const[mask,label]of [[0x100,'DEMO'],[0x200,'PIRATE'],[0x400,'BADVER'],[0x800,'BADDIAG'],[0x1000,'BETA']])if(read(request,37)&mask){if(255<=flags.length+2+label.length)break;flags+=label+'.';}
            need(runtime._hooks.log)(39,'Login by "'+text(runtime.player(challenge,joined),0x26)+'"['+read(runtime.player(challenge,joined),4)+']('+need(runtime._hooks.addressText)(peer,true)+')<'+joined+'>,'+read(request,4,2)+'.'+read(request,6,2)+','+flags+',\n');
            const player=runtime.player(challenge,joined);if(((read(player,0xb0,2)===6&&read(player,0xb2,2)>1)||read(player,0xb0,2)>6)&&runtime._messages.news!==null&&runtime._messages.news!==undefined){const object=new Uint8Array(8);supplyRootAllocationInput(object,runtime._hooks.allocate);put(object,0,1,1);put(object,4,runtime._messages.newsChecksum);await runtime.invoke('message',challenge,joined,runtime._messages.news,object,true);}
            await runtime.invoke('sendGuildName',challenge,read(runtime.player(challenge,joined),4),0xffffffff);
            // 원문은 순회자의 subscriber 대신 매번0번 subscriber를 원래 source에 보낸다.
            for(let participant=0;participant<40;participant++)if(read(runtime.player(challenge,participant),0x64)&1)await runtime.invoke('sendGuildName',challenge,read(runtime.player(challenge,0),4),source);
            return true;
        };
        if(await attempt())return;await runtime.invoke('loginReply',token,status,0);await runtime._transport.flush(token);await runtime._transport.close(token);
    }catch(error){if(!published){try{await runtime._transport.close(token);}catch{/* 최초 오류를 보존하고 미공개 소유권의 최선 반납 실패만 넘긴다. */}}throw error;}
}

// 같은 실제 CCh runtime 생성 시 공급하는 로그인 본문 함수 표다.
export const ROOT_CHALLENGE_LOGIN_OPERATIONS=Object.freeze({login:rootChallengeLogin});
