// 현재 길드/가입 요청의 조회·변경과 실제 파일 저장 순서를 구현한다. 근거: GuildManagement.cpp.
import {rootSharedCString as cstring} from './shared-files-detail.js';

// 빈 내용과 원문 빈 리터럴 포인터 동일성을 구별한다.87h 복사 문자열은 CopiedString이다.
export const ROOT_GUILD_NAME_SOURCE=Object.freeze({CopiedString:0,OriginalEmptyLiteral:1});
// 현재 실제 vector.at 물리를 요구하며0번을 실패 optional로 해석하지 않는다.
function at(values,index) { if(!Number.isSafeInteger(index)||index<0||index>=values.length)throw new RangeError('R 현재 길드/가입 요청의 실제 vector 범위');return values[index]; }
// 대소문자를 구분한 현재 CString의 BYTE 비교다.
function same(first,second) { first=cstring(first);second=cstring(second);return first.length===second.length&&first.every((byte,index)=>byte===second[index]); }
// 현재 길드 이름의 첫 일치이며 실패만 NULL이다.
export function rootGuildIndex(shared,name) { name=cstring(name);for(let index=0;index<shared._tables.guilds.length;index++)if(same(shared._tables.guilds[index].name,name))return index;return null; }
// 회원→이름→원문 리터럴 관문 뒤 새 현재 행/회원과 저장을 수행한다. 빈 복사 문자열은 허용한다.
export function rootCreateGuild(shared,name,password,subscriber,source=ROOT_GUILD_NAME_SOURCE.CopiedString) {
    subscriber>>>=0;if(shared.guildFor(subscriber)!==null)return 2;if(shared.guildIndex(name)!==null)return 3;if(source===ROOT_GUILD_NAME_SOURCE.OriginalEmptyLiteral)return 4;const guild={name:Uint8Array.from(cstring(name)),recruiting:0,password:Uint8Array.from(cstring(password)),members:[subscriber]};shared._tables.guilds.push(guild);shared._storage.saveGuilds(shared._tables.guilds);return 1;
}
// 현재 길드 한 행만 제거하고 요청 표는 남긴 채 전체 길드를 저장한다.
export function rootRemoveGuild(shared,index) { at(shared._tables.guilds,index);shared._tables.guilds.splice(index,1);shared._storage.saveGuilds(shared._tables.guilds); }
// 중복 검사 없이 현재 회원 끝에 DWORD를 추가한 뒤 저장한다.
export function rootAddGuildMember(shared,index,subscriber) { at(shared._tables.guilds,index).members.push(subscriber>>>0);shared._storage.saveGuilds(shared._tables.guilds); }
// 첫 일치 회원만 지우고 마지막 회원이면 현재 길드 자체를 제거한다. 미일치에는 저장하지 않는다.
export function rootLeaveGuild(shared,index,subscriber) { const members=at(shared._tables.guilds,index).members,found=members.indexOf(subscriber>>>0);if(found<0)return;members.splice(found,1);if(!at(shared._tables.guilds,index).members.length)shared.removeGuild(index);else shared._storage.saveGuilds(shared._tables.guilds); }
// 정확히1→0/그 외→1 모집 상태를 현재 행에 쓰고 저장한다.
export function rootToggleGuildRecruiting(shared,index) { const guild=at(shared._tables.guilds,index);guild.recruiting=guild.recruiting===1?0:1;shared._storage.saveGuilds(shared._tables.guilds); }
// CString을 선택한 뒤 현재 대상에 실제 소유 복사하고 저장한다.
export function rootSetGuildPassword(shared,index,password) { const selected=cstring(password);at(shared._tables.guilds,index).password=Uint8Array.from(selected);shared._storage.saveGuilds(shared._tables.guilds); }
// 어느 길드든 회원이면 지정 이름/비밀번호를 비교한다. 같은 길드 소속 관문을 더하지 않는다.
export function rootGuildLogin(shared,name,password,subscriber) { if(shared.guildFor(subscriber>>>0)===null)return null;const index=shared.guildIndex(name);return index!==null&&same(at(shared._tables.guilds,index).password,password)?index:null; }
// 길드 존재/정확한 모집1/기존 회원/같은 길드·구독자 요청 순서의 반환 코드다.
export function rootRequestGuildJoin(shared,name,playerName,subscriber) {
    name=cstring(name);subscriber>>>=0;const index=shared.guildIndex(name);if(index===null)return 0;if(at(shared._tables.guilds,index).recruiting!==1)return 2;if(shared.guildFor(subscriber)!==null)return 1;
    // 다른 길드 요청/승인 상태는 중복 관문에 추가하지 않는다.
    for(const request of shared._tables.guildRequests)if(same(request.guild,name)&&request.subscriber===subscriber)return 3;shared._tables.guildRequests.push({guild:Uint8Array.from(name),playerName:Uint8Array.from(cstring(playerName)),subscriber,approved:0});shared._storage.saveGuildRequests(shared._tables.guildRequests);return 4;
}
// 첫 현재 요청만 승인1/저장하며 이미1인 경우도 실제 저장한다.
export function rootApproveGuildRequest(shared,name,subscriber) { name=cstring(name);subscriber>>>=0;for(const request of shared._tables.guildRequests)if(same(request.guild,name)&&request.subscriber===subscriber){request.approved=1;shared._storage.saveGuildRequests(shared._tables.guildRequests);return true;}return false; }
// 실제 현재 요청 한 행만 제거하고 전체 요청을 저장한다.
export function rootRemoveGuildRequest(shared,index) { at(shared._tables.guildRequests,index);shared._tables.guildRequests.splice(index,1);shared._storage.saveGuildRequests(shared._tables.guildRequests); }
// 원문의 먼저 감소/양수 관문 때문에0번은 남기며 각 현재 제거마다 파일을 저장한다.
export function rootRemoveGuildRequestsFor(shared,subscriber) { const requests=shared._tables.guildRequests;if(requests.length>0x7fffffff)throw new RangeError('R 가입요청 제거의 signed 개수 범위');let index=requests.length;subscriber>>>=0;while(--index>0)if(at(requests,index).subscriber===subscriber)shared.removeGuildRequest(index); }

// 같은 SharedFiles 생성 시 고정하는 실제 길드 관리 본문 표다.
export const ROOT_SHARED_GUILD_MANAGEMENT_OPERATIONS=Object.freeze({guildIndex:rootGuildIndex,createGuild:rootCreateGuild,removeGuild:rootRemoveGuild,addGuildMember:rootAddGuildMember,leaveGuild:rootLeaveGuild,toggleGuildRecruiting:rootToggleGuildRecruiting,setGuildPassword:rootSetGuildPassword,guildLogin:rootGuildLogin,requestGuildJoin:rootRequestGuildJoin,approveGuildRequest:rootApproveGuildRequest,removeGuildRequest:rootRemoveGuildRequest,removeGuildRequestsFor:rootRemoveGuildRequestsFor});
