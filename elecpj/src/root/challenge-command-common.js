// 87h의 현재 파일 owner/실제 페이지 섹션·치환을 공유한다. 근거: ChallengeCommands.cpp.
import {RootCommandPages} from './command-pages.js';
import {needRootChallenge as need} from './challenge-detail.js';

// 별도 표/임시 저장소를 만들지 않고 현재 CCh가 빌리는 실제 관리자를 요구한다.
export function rootCommandFiles(runtime) { const files=runtime._hooks.sharedFiles;if(!files)throw new Error('R 명령의 실제 공유 파일 owner 미연결');return files; }
// 원문 섹션 추출 뒤 선택된 실제 확장의 완료를 기다리고 같은 mutable 페이지를 반환한다.
export async function rootCommandPage(runtime,source,section,expand=true) { const page=RootCommandPages.section(source,section);if(expand)await need(runtime._hooks.expandCommandPage)(page);return page; }
