// 41h 채팅의 제자리 수정·현재 제한/수신자/감시자 송신을 보존한다. 근거: ChallengeChat.cpp.
import {RootChallengeDirectoryView} from './root-directory.js';
import {readRootField as read,putRootField as put,rootTextBytes,copyRootBytes,rootChallengePacket as packet,needRootChallenge as need} from './challenge-detail.js';

// CP1252의92h를 포함한 원문 wire를 UTF-8 재인코딩 없이 만든다.
const latinBytes=(value)=>Uint8Array.from(value,(character)=>character.charCodeAt(0));
// 원문 줄 제한/빈도 경고의 정확한 BYTE와 마지막 개행이다.
const LINE_WARNING=latinBytes('~3~E~rChat Blocked!<br>~.~E~wYour message has exceeded this server\x92s multiple line regulation and was blocked. This regulation was added to prevent Spamming and should you have any questions concerning it talk to a local administrator.'),RATE_WARNING=latinBytes('~3~E~rChat Blocked!<br>~.~E~wYou have sent to many lines of chat and must wait a few seconds before you can send another message!\n');
// raw std::string의 BYTE 오프셋을 유지하며 다국어 디코딩으로 ~4 위치를 옮기지 않는다.
const rawText=(bytes)=>Array.from(bytes,(value)=>String.fromCharCode(value)).join('');
// signed nameLen을 실제 본문 시작으로 해석하며 음수/물리 끝을 정상 빈 본문으로 만들지 않는다.
function body(input) { const at=15+(read(input,10,2)<<16>>16);if(at<0||at>=input.length)throw new RangeError('R41h 본문의 실제 시작 범위');return at; }
// 수신자 위치는 signed nameLen과 unsigned bufferLen을 서로 다르게 사용한다.
const recipientsAt=(input)=>body(input)+read(input,12,2);
// 현대 CPP의 UTF-8 로그 문자열만 해석한다. wire/오프셋은 raw BYTE를 사용한다.
const logText=(input,at)=>new TextDecoder().decode(rootTextBytes(input,at));

// 종료/CHAL 진단·signed 존/현재 token 관문 뒤 같은 mutable 물리를 전달한다.
export async function rootReceiveChat(runtime,sender,input) {
    if(runtime._state.exitRequested){need(runtime._transport.lifecycle().exit)(0);throw new Error('R41h _exit 장치가 복귀했습니다');}if(!(runtime._state.modeFlags&4))need(runtime._transport.lifecycle().assertion)('smModeFlags & smCHAL','c:\\ns\\r\\r.cpp',1439);const zone=(sender|0)>>8;if(zone<=0||zone>=runtime._state.challengeStateCount)return;if(zone>=runtime._state.challenges.length)throw new RangeError('R41h 현재 Challenge 표 물리 범위');const current=runtime._state.challenges[zone];if(current)await runtime.invoke('chat',current,sender&255,input);
}
// 대소문자를 구분한 부분 검색 두 개와 원문 특별41h 응답을 보존한다.
export async function rootChatCommand(runtime,challenge,participant,text) {
    // .test가 .test1보다 먼저 일치하는 원문 순서다.
    for(const command of ['.test','.test1']){if(!text.includes(command))continue;const reply=latinBytes('A COMMAND WAS FOUND WOOO\n\r'),output=packet(0x41,reply.length+20);put(output,0,3,1);put(output,5,1,1);put(output,6,0);put(output,10,1,2);put(output,12,reply.length,2);put(output,14,1,1);put(output,15,0,1);copyRootBytes(output,16,reply);put(output,16+reply.length,0);await runtime.send(challenge,participant,output);return true;}
    return false;
}
// 실제 CRT 시계·signed 정수초/float32 제한과 현재 첫 수신자 덮어쓰기를 수행한다.
export async function rootChat(runtime,challenge,participant,input) {
    const player=runtime.player(challenge,participant),original=rawText(rootTextBytes(input,body(input)));if(await runtime.invoke('chatCommand',challenge,participant,original))return;let lines=0;
    // 본문 원문의 실제 LF BYTE 개수를 센다.
    for(let index=0;index<original.length;index++)if(original.charCodeAt(index)===10)lines++;
    const emptyName=new Uint8Array(1);if(runtime._options.multiLineLimit<lines&&player[0x75]!==1){await runtime.invoke('message',challenge,participant,LINE_WARNING,emptyName,true);return;}
    let cursor=0;
    // 원문 사본에서 찾은 모든 ~4를 같은 현재 입력 본문의 두 공백으로 바꾼다.
    while((cursor=original.indexOf('~4',cursor))!==-1){const at=body(input);put(input,at+cursor,32,1);put(input,at+cursor+1,32,1);cursor++;}
    put(player,0x68,need(runtime._hooks.participantClock)());const elapsed=Math.fround(Math.trunc(((read(player,0x68)-read(player,0x6c))|0)/1000)),penalty=Math.max((read(player,0x70)-3)|0,0),adjusted=elapsed-penalty;
    if(!(runtime._options.spamTime<=adjusted)){put(player,0x70,read(player,0x70)+1);if(runtime._options.spamCount<=(read(player,0x70)|0)&&player[0x75]!==1){await runtime.invoke('message',challenge,participant,RATE_WARNING,emptyName,true);return;}}
    else{put(player,0x6c,need(runtime._hooks.participantClock)());put(player,0x70,0);}
    if(read(input,14,1)===1&&!read(input,recipientsAt(input))){need(runtime._hooks.log)(29,'Broadcasting chat to all\n');put(input,14,0,1);await runtime.broadcast(challenge,input);return;}
    const recipients=read(input,14,1);put(input,14,1,1);const subscriber=read(input,6)|0,nameLength=read(input,10,2)<<16>>16;need(runtime._hooks.log)(29,nameLength<1?'Sending chat from (empty name) ['+subscriber+']\n':'Sending chat from "'+logText(input,15)+'" ['+subscriber+']\n');
    // 원래 수신자 수를 보존하고 매번 현재 첫 DWORD만 덮는다. 별도 목록/패킷 사본은 없다.
    for(let recipient=0;recipient<recipients;recipient++){const target=read(input,recipientsAt(input)+recipient*4);put(input,recipientsAt(input),target);const id=target|0;need(runtime._hooks.log)(29,'Sending to subId '+id+'\n');let found=null;
        // 첫 subscriber 일치는 활성 여부와 무관하며0번도 실제 후보로 포함한다.
        for(let candidate=0;candidate<40;candidate++)if(read(runtime.player(challenge,candidate),4)===target){found=candidate;break;}
        if(found===null){need(runtime._hooks.log)(29,'No player with subId == '+id+'\n');continue;}const destination=runtime.player(challenge,found),destinationId=read(destination,0),current=new RootChallengeDirectoryView(runtime._store.bytes(challenge)).transceiver(destinationId);if(!current){need(runtime._hooks.log)(29,'No transceiver for subId == '+id+'\n');continue;}if(!destination[0x75]&&(!runtime.player(challenge,participant)[0x74]||destinationId===participant))await runtime._transport.send(current,input);
    }
    // 현재 연결/비영 관리자만 보고 마지막 수신자 DWORD와 addrLen1을 그대로 전달한다.
    for(let observer=0;observer<40;observer++){const current=new RootChallengeDirectoryView(runtime._store.bytes(challenge)).transceiver(observer);if(current&&runtime.player(challenge,observer)[0x75])await runtime._transport.send(current,input);}
}

// 생성 시 같은 CCh runtime에 연결하는 실제41h 본문 함수 표다.
export const ROOT_CHALLENGE_CHAT_OPERATIONS=Object.freeze({receiveChat:rootReceiveChat,chatCommand:rootChatCommand,chat:rootChat});
