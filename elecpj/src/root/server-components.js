// 최종 서버 owner가 사용하는 실제 CCh/공유 파일 함수 표를 생성 시 한 번 조립한다.
import {RootChallengeRuntime} from './challenge-runtime.js';
import {RootSharedFiles} from './shared-files.js';
import {ROOT_SHARED_GUILD_MANAGEMENT_OPERATIONS} from './guild-management.js';
import {ROOT_CHALLENGE_SEND_OPERATIONS} from './challenge-send.js';
import {ROOT_CHALLENGE_PARTICIPANT_OPERATIONS} from './challenge-participants.js';
import {ROOT_CHALLENGE_PERIODIC_OPERATIONS} from './challenge-periodic.js';
import {ROOT_CHALLENGE_CONTROL_OPERATIONS} from './challenge-battle-control.js';
import {ROOT_CHALLENGE_MOVE_OPERATIONS} from './challenge-move.js';
import {ROOT_CHALLENGE_READY_OPERATIONS} from './challenge-ready.js';
import {ROOT_CHALLENGE_LAUNCH_OPERATIONS} from './challenge-battle-launch.js';
import {ROOT_CHALLENGE_LOGIN_OPERATIONS} from './challenge-login.js';
import {ROOT_CHALLENGE_ADMIN_OPERATIONS} from './challenge-admin.js';
import {ROOT_CHALLENGE_CHAT_OPERATIONS} from './challenge-chat.js';
import {ROOT_CHALLENGE_COMMAND_ADMIN_OPERATIONS} from './challenge-command-admin.js';
import {ROOT_CHALLENGE_COMMAND_OPERATIONS} from './challenge-commands.js';

// 모든 항목은 이식한 실제 본문이며 생성 뒤 대체 표/빈 성공 handler를 받지 않는다.
export const ROOT_CHALLENGE_OPERATIONS=Object.freeze({...ROOT_CHALLENGE_SEND_OPERATIONS,...ROOT_CHALLENGE_PARTICIPANT_OPERATIONS,...ROOT_CHALLENGE_PERIODIC_OPERATIONS,...ROOT_CHALLENGE_CONTROL_OPERATIONS,...ROOT_CHALLENGE_MOVE_OPERATIONS,...ROOT_CHALLENGE_READY_OPERATIONS,...ROOT_CHALLENGE_LAUNCH_OPERATIONS,...ROOT_CHALLENGE_LOGIN_OPERATIONS,...ROOT_CHALLENGE_ADMIN_OPERATIONS,...ROOT_CHALLENGE_CHAT_OPERATIONS,...ROOT_CHALLENGE_COMMAND_ADMIN_OPERATIONS,...ROOT_CHALLENGE_COMMAND_OPERATIONS});
// 같은 현재 전역/실제 장치만 빌리고 생성 중 IO/관찰기 등록/가짜 참가자를 만들지 않는다.
export function createRootChallengeRuntime(state,transport,store,options,messages,clock,random,hooks) { return new RootChallengeRuntime(state,transport,store,options,messages,clock,random,hooks,ROOT_CHALLENGE_OPERATIONS); }
// 실제 GuildManagement를 조회/입력 본문과 같은 SharedFiles owner에 고정한다. 장치는 상위가 공급한다.
export function createRootSharedFiles(tables,messages,storage,log,devices) { return new RootSharedFiles(tables,messages,storage,log,devices,ROOT_SHARED_GUILD_MANAGEMENT_OPERATIONS); }
