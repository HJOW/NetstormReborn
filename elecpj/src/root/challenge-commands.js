// 실제87h 전체 길드/페이지 명령과 같은 현재 파일·CCh 통지다. 근거: ChallengeCommands.cpp.
import {RootCommandPage,RootCommandPages} from './command-pages.js';
import {navigateRootCommand} from './command-detail.js';
import {parseRootServerInteger as integer} from './server-list.js';
import {rootCommandPlayer} from './challenge-command-admin.js';
import {rootCommandFiles as files,rootCommandPage as page} from './challenge-command-common.js';
import {readRootField as read,putRootField as put,rootTextBytes,rootChallengePacket,writeRootChallengeHeader,supplyRootAllocationInput,needRootChallenge as need} from './challenge-detail.js';

// 현재 vector.at의 실제 범위를 유지한다. optional0도 실제 첫 길드다.
function guild(runtime,index) { const guilds=files(runtime).tables().guilds;if(index<0||index>=guilds.length)throw new RangeError('R 명령의 현재 길드 vector 범위');return guilds[index]; }
// std::string 전체 BYTE를 비교하고 CString과 다른 embeddedNUL tail을 보존한다.
function same(first,second) { return new RootCommandPage(first).raw()===new RootCommandPage(second).raw(); }
// 앞에서 완성한 raw BYTE 문자열을 UTF-8 재인코딩 없이 소유한다.
function rawPage(raw) { return new RootCommandPage(Uint8Array.from(raw,(character)=>character.charCodeAt(0))); }
// 현재 가입 요청은 같은 길드의 순번만 세며 승인/회원 필터나 조기 끝 관문을 넣지 않는다.
export async function rootGuildRequestRows(runtime,source,name,first,last) {
    const pattern=await page(runtime,source,'GuildSingleRequest');let result='',ordinal=0;
    // 각 행에서 같은 현재 표와 요청 값을 다시 읽는다.
    for(let index=0;index<files(runtime).tables().guildRequests.length;index++){const request=files(runtime).tables().guildRequests[index];if(!same(request.guild,name))continue;const row=new RootCommandPage(pattern);ordinal=(ordinal+1)>>>0;if((ordinal|0)<first||last<(ordinal|0))continue;RootCommandPages.replaceInteger(row,'{ID}',ordinal);RootCommandPages.replace(row,'{PLAYERNAME}',request.playerName);RootCommandPages.replaceInteger(row,'{SUBID}',request.subscriber);result+=row.raw();}return rawPage(result);
}
// 모집상태가 정확히1인 현재 길드만 세며 끝 순번을 넘은 첫 행에서 멈춘다.
export async function rootOpenGuildRows(runtime,source,subscriber,first,last) {
    const pattern=await page(runtime,source,'GuildView');let result='',ordinal=0;
    // 현재 행/회원 수와 DWORD 순번은 서로 구별한다.
    for(let index=0;index<files(runtime).tables().guilds.length;index++){const current=guild(runtime,index);if(current.recruiting!==1)continue;const row=new RootCommandPage(pattern);ordinal=(ordinal+1)>>>0;if((ordinal|0)<first||last<(ordinal|0)){if(last<(ordinal|0))break;continue;}RootCommandPages.replaceInteger(row,'{ID}',ordinal);RootCommandPages.replace(row,'{GUILDNAME}',current.name);RootCommandPages.replaceInteger(row,'{MEMBERS}',current.members.length>>>0);RootCommandPages.replaceInteger(row,'{SUBID}',subscriber);result+=row.raw();}return rawPage(result);
}
// 88h의 실제98BYTE 미작성 입력을 받고 이름 첫BYTE만0으로 쓴 뒤 같은 CCh에 방송한다.
export async function rootClearGuildName(runtime,challenge,subscriber) { const packet=rootChallengePacket(0x88,98,98);supplyRootAllocationInput(packet,runtime._hooks.allocate);writeRootChallengeHeader(packet,0x88,98);put(packet,4,subscriber);put(packet,8,0,1);await runtime.broadcast(challenge,packet); }
// 매 요청 템플릿 로드→네 문자열 소유 복사→대소문자 구분 선택 순서의 전체 부모다.
export async function rootCommand(runtime,challenge,participant,packet) {
    const source=new RootCommandPage(await need(runtime._hooks.commandTemplates)()).bytes(),operation=new RootCommandPage(rootTextBytes(packet,0x22)).raw(),first=Uint8Array.from(rootTextBytes(packet,0x72)),second=Uint8Array.from(rootTextBytes(packet,0xc2)),section=Uint8Array.from(rootTextBytes(packet,4));
    // 대부분의 원문 분기는 std::string 전체 길이가 비영일 때만 실제41h 응답을 보낸다.
    const reply=async(value)=>{if(value.raw().length)await runtime.invoke('sendCommandPage',challenge,participant,value.bytes());};
    if(operation==='GET'){await reply(await page(runtime,source,section));return;}
    if(operation==='GUILD'){const output=await page(runtime,source,first),index=files(runtime).guildFor(read(rootCommandPlayer(runtime,challenge,participant),4));if(index!==null){const name=new RootCommandPage(guild(runtime,index).name),status=guild(runtime,index).recruiting===1?'ON':'OFF';RootCommandPages.replace(output,'{GUILDNAME}',name);RootCommandPages.replace(output,'{STATUS}',status);}await reply(output);return;}
    if(operation==='GUILDREQAPROVE'){const index=files(runtime).guildFor(read(rootCommandPlayer(runtime,challenge,participant),4));if(index===null)return;const name=new RootCommandPage(guild(runtime,index).name).bytes();await files(runtime).approveGuildRequest(name,integer(second)>>>0);return;}
    if(operation==='GUILDVIEWREQUEST'){const begin=integer(first),end=integer(second),output=await page(runtime,source,'GuildViewRequest'),index=files(runtime).guildFor(read(rootCommandPlayer(runtime,challenge,participant),4));if(index===null)return;const name=new RootCommandPage(guild(runtime,index).name).bytes(),rows=await rootGuildRequestRows(runtime,source,name,begin,end);let count=0;
        // 같은 현재 길드의 요청 수에는 승인 상태를 사용하지 않는다.
        for(const request of files(runtime).tables().guildRequests)if(same(request.guild,name))count=(count+1)>>>0;navigateRootCommand(output,begin,end,count,rows);await reply(output);return;
    }
    if(operation==='GUILDSETPENDING'){const status=await files(runtime).requestGuildJoin(first,rootTextBytes(rootCommandPlayer(runtime,challenge,participant),0x26),read(rootCommandPlayer(runtime,challenge,participant),4)),name=status===0?'GuildSubmitError3':status===1?'GuildSubmitError1':status===2?'GuildSubmitError4':status===3?'GuildSubmitError2':'GuildRequestOk';await reply(await page(runtime,source,name));return;}
    if(operation==='GUILDSUBMIT'){const output=await page(runtime,source,'GuildSubmitQuestion',false);RootCommandPages.replace(output,'{GUILDNAME}',first);RootCommandPages.replace(output,'{SUBID}',second);await reply(output);return;}
    if(operation==='GUILDJOIN'){const begin=integer(first),end=integer(second),output=await page(runtime,source,'GuildJoin'),rows=await rootOpenGuildRows(runtime,source,read(rootCommandPlayer(runtime,challenge,participant),4),begin,end);let count=0;
        // 현재 모집1 길드만 전체 개수로 세며 다른 상태는 OFF와 별개로 제외한다.
        for(const current of files(runtime).tables().guilds)if(current.recruiting===1)count=(count+1)>>>0;navigateRootCommand(output,begin,end,count,rows);await reply(output);return;
    }
    if(operation==='GUILDTOGGLEREC'){const index=files(runtime).guildFor(read(rootCommandPlayer(runtime,challenge,participant),4));if(index===null)return;await files(runtime).toggleGuildRecruiting(index);const output=await page(runtime,source,'GuildRecruiting');RootCommandPages.replace(output,'{STATUS}',guild(runtime,index).recruiting===1?'ON':'OFF');await reply(output);return;}
    if(operation==='GUILDSETPASS'){const output=await page(runtime,source,'GuildCheckPass',false);RootCommandPages.replace(output,'{PASSWORD}',second);await reply(output);return;}
    if(operation==='GUILDCHANGEIT'){const index=files(runtime).guildFor(read(rootCommandPlayer(runtime,challenge,participant),4));if(index===null)return;await files(runtime).setGuildPassword(index,first);await reply(await page(runtime,source,'GuildPassWorked'));return;}
    if(operation==='GUILDDISBAND'){const index=files(runtime).guildFor(read(rootCommandPlayer(runtime,challenge,participant),4));if(index===null)return;const members=[...guild(runtime,index).members];await files(runtime).removeGuild(index);
        // 제거 전 회원 사본을 사용하고 같은 CCh에서 각 원문88h 방송의 완료를 기다린다.
        for(const subscriber of members)await rootClearGuildName(runtime,challenge,subscriber);return;
    }
    if(operation==='GUILDLOGIN'){const index=await files(runtime).guildLogin(first,second,read(rootCommandPlayer(runtime,challenge,participant),4));await reply(await page(runtime,source,index!==null?'GuildAdmin':'GuildLoginCode1'));return;}
    if(operation==='GUILDQUIT'){const index=files(runtime).guildFor(read(rootCommandPlayer(runtime,challenge,participant),4));if(index===null)return;await files(runtime).leaveGuild(index,read(rootCommandPlayer(runtime,challenge,participant),4));await reply(await page(runtime,source,'QuitComplete'));await rootClearGuildName(runtime,challenge,read(rootCommandPlayer(runtime,challenge,participant),4));return;}
    if(operation==='GUILDNEW'){const status=await files(runtime).createGuild(first,second,read(rootCommandPlayer(runtime,challenge,participant),4)),output=await page(runtime,source,status===2?'GuildErrorCode2':status===3?'GuildErrorCode3':'GuildCode1');RootCommandPages.replace(output,'{GUILDNAME}',first);await reply(output);if(status!==2&&status!==3)await runtime.invoke('sendGuildName',challenge,read(rootCommandPlayer(runtime,challenge,participant),4),0xffffffff);return;}
    if(operation==='ADMIN')await runtime.invoke('adminPageCommand',challenge,participant,source,first,second,section);
}

// 같은 runtime의 최종 고정 함수 표에 전체87h/목록/빈 이름 방송 본문을 공급한다.
export const ROOT_CHALLENGE_COMMAND_OPERATIONS=Object.freeze({command:rootCommand,guildRequestRows:rootGuildRequestRows,openGuildRows:rootOpenGuildRows,clearGuildName:rootClearGuildName});
