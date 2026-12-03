// 87h의 signed 숫자/모듈러 페이지 이동·대문자X 쌍 입력을 보존한다. 근거: CommandDetail.h.
import {RootCommandPages} from './command-pages.js';
import {parseRootServerInteger} from './server-list.js';

// 같은 DWORD의 signed %d/CMP 표현이다.
export const signedRootCommand=(value)=>value|0;
// x86 덧셈/감산의 하위DWORD이며 signed overflow를 JS 부동소수 실수로 바꾸지 않는다.
export const addRootCommand=(value,amount)=>(value+amount)|0;
// std::string의 전체 BYTE에서 대문자X를 찾는다. 첫NUL 뒤 X도 검색 대상이다.
export function pairRootCommand(input) { const bytes=typeof input==='string'?new TextEncoder().encode(input):input;if(!(bytes instanceof Uint8Array))throw new TypeError('R 명령 쌍의 실제 문자열 BYTE 필요');const split=bytes.indexOf(88);return split<0?null:[parseRootServerInteger(bytes),parseRootServerInteger(bytes.subarray(split+1))]; }
// 현재 mutable 페이지의 원문9개 태그/6개 단위 이동을 지정 순서로 치환한다.
export function navigateRootCommand(page,first,last,count,rows) { RootCommandPages.replaceInteger(page,'{START}',first);RootCommandPages.replaceInteger(page,'{END}',last);RootCommandPages.replaceInteger(page,'{AMOUNT}',6);RootCommandPages.replaceInteger(page,'{MAXGUILDS}',signedRootCommand(count));RootCommandPages.replaceInteger(page,'{BACKSTART}',addRootCommand(first,-6));RootCommandPages.replaceInteger(page,'{BACKEND}',addRootCommand(last,-6));RootCommandPages.replaceInteger(page,'{NEXTSTART}',addRootCommand(first,6));RootCommandPages.replaceInteger(page,'{NEXTEND}',addRootCommand(last,6));RootCommandPages.replace(page,'{CURRENTLYOPEN}',rows); }
