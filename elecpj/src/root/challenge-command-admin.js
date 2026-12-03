// 87h 관리자 명단/현재 제재·하위 소켓과 실제 페이지 응답이다. 근거: ChallengeCommandAdmin.cpp.
import {RootCommandPage,RootCommandPages} from './command-pages.js';
import {pairRootCommand,addRootCommand as add} from './command-detail.js';
import {readRootField as read,putRootField as put,rootTextBytes,needRootChallenge as need} from './challenge-detail.js';
import {rootCommandFiles,rootCommandPage} from './challenge-command-common.js';

// DWORD 주소 곱/덧셈 뒤 실제 남은 물리만 빌린다. 논리40칸과 개별 필드 경계를 혼동하지 않는다.
export function rootCommandPlayer(runtime,challenge,participant) { const bytes=runtime._store.bytes(challenge),at=(0xd78+Math.imul(participant>>>0,188))>>>0;if(at>=bytes.length)throw new RangeError('R 명령 참가자의 실제 CCh 물리 범위');return bytes.subarray(at); }
// 원문의 bit_cast<unsigned> 존 색인이다. JS 음수 at/존 없는0을 범위 실패와 구별한다.
function currentChallenge(runtime,zone) { const index=zone>>>0;if(index>=runtime._state.challenges.length)throw new RangeError('R 명령의 현재 존 표 범위');return runtime._state.challenges[index]; }
// 현재 필드/부호/치환 순서로 한 행을 만들며 이름/IP는 raw CString BYTE다.
export function rootCommandPlayerRow(runtime,zone,participant,source) {
    const current=currentChallenge(runtime,zone);if(!current)return new RootCommandPage();const player=rootCommandPlayer(runtime,current,participant);if(!(read(player,0x64)&1))return new RootCommandPage();const page=new RootCommandPage(source);
    RootCommandPages.replace(page,'{IP}',rootTextBytes(player,0x76));RootCommandPages.replaceInteger(page,'{ID}',participant);RootCommandPages.replace(page,'{NAME}',rootTextBytes(player,0x26));RootCommandPages.replaceInteger(page,'{MAJOR}',read(player,0xb0,2));RootCommandPages.replaceInteger(page,'{MINOR}',read(player,0xb2,2));RootCommandPages.replaceInteger(page,'{ADMIN}',read(player,0x75,1));RootCommandPages.replaceInteger(page,'{BATTLE}',read(player,0xa4));RootCommandPages.replaceInteger(page,'{SLOT}',read(player,0xa8));RootCommandPages.replaceInteger(page,'{SHUTUP}',read(player,0x74,1));RootCommandPages.replaceInteger(page,'{ZONE}',zone);RootCommandPages.replaceInteger(page,'{SID}',read(player,4));RootCommandPages.replace(page,'{MCOLOR}',read(player,0x74,1)?'~g':'~r');RootCommandPages.replace(page,'{ACOLOR}',read(player,0x75,1)?'~g':'~r');return page;
}
// 관리자 선택만 실제 파일/치환/소켓을 요구한다. 각 비동기 IO 뒤 현재 원문 쓰기를 계속한다.
export async function rootAdminPageCommand(runtime,challenge,participant,source,command,argument,section) {
    if(!read(rootCommandPlayer(runtime,challenge,participant),0x75,1))return;command=new RootCommandPage(command).raw();
    if(command==='GETPLAYER'){
        const pair=pairRootCommand(argument);if(!pair)return;const[zone,first]=pair,page=RootCommandPages.section(source,'PlayerList'),pattern=RootCommandPages.section(source,'Player'),next=RootCommandPages.section(source,'NEXTPLAYER');await need(runtime._hooks.expandCommandPage)(page);await need(runtime._hooks.expandCommandPage)(next);RootCommandPages.replaceInteger(page,'{LOCALZONE}',zone);RootCommandPages.replaceInteger(page,'{VIEWMIN}',first);RootCommandPages.replaceInteger(page,'{VIEWMAX}',add(first,5));let rows='';
        // 원문의 signed 비교/모듈러 증가를 따르며 별도40칸·50칸 관문을 넣지 않는다.
        for(let index=first;index<add(first,6);index=add(index,1))rows+=rootCommandPlayerRow(runtime,zone,index,pattern).raw();
        RootCommandPages.replace(page,'{PLAYERLIST}',new RootCommandPage(Uint8Array.from(rows,(character)=>character.charCodeAt(0))));RootCommandPages.replaceInteger(next,'{START}',add(first,6));RootCommandPages.replaceInteger(next,'{ZONE}',zone);RootCommandPages.replaceInteger(next,'{MAXPLAYERS}',50);RootCommandPages.replaceInteger(next,'{BACK}',add(first,-6));RootCommandPages.replace(page,'{NAVMENU}',next);await runtime.invoke('sendCommandPage',challenge,participant,page.bytes());return;
    }
    if(['SHUTUP','ADMIN','KICK','FORTBAN','IPBAN'].includes(command)){
        const pair=pairRootCommand(argument);if(!pair)return;const[zone,member]=pair,current=currentChallenge(runtime,zone);
        if(current){const target=rootCommandPlayer(runtime,current,member);if(read(target,0x64)&1){
            if(command==='SHUTUP'){const marked=read(target,0x74,1)===0;rootCommandFiles(runtime).markSubscriber(read(target,4),marked);put(target,0x74,Number(marked),1);await rootCommandFiles(runtime).saveMarkedSubscribers();}
            else if(command==='ADMIN')put(target,0x75,read(target,0x75,1)?0:1,1);
            else{if(command==='FORTBAN')await rootCommandFiles(runtime).banAndSave(read(target,4));else if(command==='IPBAN')await rootCommandFiles(runtime).banAddressAndSave(rootTextBytes(target,0x76));const connection=read(runtime._store.bytes(current),(0x2ad8+Math.imul(member>>>0,4))>>>0);await runtime._transport.closeSocket(connection);}
        }}await runtime.invoke('sendCommandPage',challenge,participant,'<$Tell,ZSEND(ADMIN,GETPLAYER,1X1)>');return;
    }
    const page=await rootCommandPage(runtime,source,section);if(page.raw().length)await runtime.invoke('sendCommandPage',challenge,participant,page.bytes());
}

// 같은 runtime/state/store/scratch의 고정 함수 표에 실제 세 본문만 공급한다.
export const ROOT_CHALLENGE_COMMAND_ADMIN_OPERATIONS=Object.freeze({commandPlayer:rootCommandPlayer,commandPlayerRow:rootCommandPlayerRow,adminPageCommand:rootAdminPageCommand});
