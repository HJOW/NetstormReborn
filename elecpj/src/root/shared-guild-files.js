// 현재 길드/회원 조회와 실제 두 파일의 재읽기·요청 필터를 구현한다. 근거: SharedGuildFiles.cpp.
import {readRootSharedInteger,requiredRootSharedInteger,requiredRootSharedChars} from './shared-files-detail.js';

// std::string 전체의 BYTE를 보존한다. 문자열 인자만 현대 CPP UTF-8로 변환한다.
function bytes(input) { const value=typeof input==='string'?new TextEncoder().encode(input):input;if(!(value instanceof Uint8Array))throw new TypeError('R 길드의 실제 문자열 BYTE 필요');return value; }
// 파일의 현재 길드명 비교는 대소문자를 구분한 전체 std::string 일치다.
function same(first,second) { first=bytes(first);second=bytes(second);return first.length===second.length&&first.every((byte,index)=>byte===second[index]); }

// 현재 길드/회원 순서에서 첫 일치를 반환한다.0번 길드도 실제 optional 값이다.
export function rootGuildFor(shared,subscriber) {
    subscriber>>>=0;
    // 현재 각 회원 DWORD만 비교하며 회원0/중복을 따로 거르지 않는다.
    for(let index=0;index<shared._tables.guilds.length;index++){const members=shared._tables.guilds[index].members;for(let member=0;member<members.length;member++)if((members[member]>>>0)===subscriber)return index;}
    return null;
}
// optional string은 같은 현재 이름의 소유 사본이며 C문자열 절삭은 실제 wire 소비자가 수행한다.
export function rootGuildName(shared,subscriber) { const index=rootGuildFor(shared,subscriber);return index===null?null:Uint8Array.from(bytes(shared._tables.guilds[index].name)); }
// 현재 길드 목록을 먼저 비우고 실제 파일의 signed 행/필수 필드를 원문 순서로 읽는다.
export function rootLoadGuilds(shared) {
    shared._tables.guilds.length=0;const input=shared._storage.openWorking('guild.txt');try{if(!input.isOpen())return;const count=requiredRootSharedInteger(input);
        // 실패 전 끝난 행만 남기며 음수 행 수에는 진입하지 않는다.
        for(let row=0;row<count;row++){const guild={recruiting:requiredRootSharedInteger(input)>>>0,name:requiredRootSharedChars(input,32),password:requiredRootSharedChars(input,32),members:[]},members=requiredRootSharedInteger(input);
            // 각 회원 지역은0이며 추출 실패도 현재0을 삽입하는 원문 동작이다.
            for(let member=0;member<members;member++){const value={value:0};readRootSharedInteger(input,value);guild.members.push(value.value>>>0);}shared._tables.guilds.push(guild);}
    }finally{if(input.isOpen())input.close();}
}
// 요청 전체 필드를 읽은 뒤 현재 이름의 길드 존재/전체 길드 회원 여부를 검사한다.
export function rootLoadGuildRequests(shared) {
    shared._tables.guildRequests.length=0;const input=shared._storage.openWorking('guildreq.txt');try{if(!input.isOpen())return;const count=requiredRootSharedInteger(input);
        // 중복 요청/승인값으로 거르지 않고 같은 현재 길드/회원 표를 매 행 다시 조회한다.
        for(let row=0;row<count;row++){const request={guild:requiredRootSharedChars(input,40),playerName:requiredRootSharedChars(input,40),subscriber:requiredRootSharedInteger(input)>>>0,approved:requiredRootSharedInteger(input)>>>0};if(shared._tables.guilds.some((guild)=>same(guild.name,request.guild))&&rootGuildFor(shared,request.subscriber)===null)shared._tables.guildRequests.push(request);}
    }finally{if(input.isOpen())input.close();}
}

// 같은 SharedFiles owner가 연결하는 실제 길드 입력/조회 본문 표다.
export const ROOT_SHARED_GUILD_FILE_OPERATIONS=Object.freeze({guildFor:rootGuildFor,guildName:rootGuildName,loadGuilds:rootLoadGuilds,loadGuildRequests:rootLoadGuildRequests});
