// LanIpv4Name.cpp의 OS 이름 조회/첫 IPv4/LAN 판정이다. renderer에 DNS/Node 객체를 노출하지 않는다.
'use strict';
const {lookup}=require('node:dns').promises; // hosts 파일 등 OS 이름 조회를 쓰며 별도 DNS 서버를 지정하지 않는다.
const {isIPv4}=require('node:net'); // OS가 돌려준 첫 주소의 실제 IPv4 형식을 확인한다.
// 알려진 OS 조회 실패만 Winsock 이름 조회 코드로 대응한다. 미지원 오류는 원래 예외로 보존한다.
const NAME_ERRORS=Object.freeze({ENOTFOUND:11001,EAI_NONAME:11001,EAI_AGAIN:11002,EAI_FAIL:11003,ENODATA:11004,EAI_NODATA:11004,EINVAL:10022,EAI_BADFLAGS:10022,EAI_FAMILY:11004,EAFNOSUPPORT:11004,ENOMEM:10055,EAI_MEMORY:10055});
// 이미 선택한 첫 IPv4만 검사하며 뒤 사설 주소를 찾아 순서를 바꾸지 않는다.
function lan(address) { const[a,b]=address;return a===127||a===10||(a===172&&b>=16&&b<=31)||(a===192&&b===168)||(a===169&&b===254); }
// 원문79BYTE/NUL 관문 뒤 OS의 첫 IPv4 하나만 반환한다. 실패는 주소 없음과 실제 대응 코드다.
async function resolveLanIpv4Name(name) {
    if(typeof name!=='string'||!name.length||name.length>79||Buffer.byteLength(name,'utf8')>79||name.includes('\0'))return{address:null,error:10022};
    try{const result=await lookup(name,{family:4,all:false,order:'verbatim'});if(result.family!==4||!isIPv4(result.address))return{address:null,error:11004};const address=Uint8Array.from(result.address.split('.'),Number);return lan(address)?{address,error:0}:{address:null,error:10013};}
    catch(error){const code=NAME_ERRORS[error?.code];if(code)return{address:null,error:code};if(Number.isInteger(error?.errno)&&error.errno>=10000)return{address:null,error:error.errno};throw error;}
}
module.exports={resolveLanIpv4Name}; // 현재 문서의 고정 LAN 요청 경계만 이 함수를 호출한다.
