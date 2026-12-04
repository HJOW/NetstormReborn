// 저장 프로필과 별개로 같은 OS 사용자의 Root 존재 IPC 위치를 결정한다. 생성/파일 쓰기는 하지 않는다.
'use strict';
const {resolveUserDataRoot} = require('./user-data-root.js'); // 기존 Saved Games·홈과 명시 경로의 해석 규칙을 공유한다.

// 사용: rootPresenceRoot(). 게임의 NETSTORM_USER_DATA는 제외하고, 검사 시 NETSTORM_ROOT_PRESENCE_DATA로 공통 IPC만 격리한다.
function rootPresenceRoot({env = process.env, ...options} = {}) {
    const override = env.NETSTORM_ROOT_PRESENCE_DATA; // renderer가 지정할 수 없는 main 시작 환경의 경로다.
    if (override !== undefined && (typeof override !== 'string' || override.includes('\0'))) throw new TypeError('NETSTORM_ROOT_PRESENCE_DATA 환경 값이 올바르지 않습니다.');
    return resolveUserDataRoot({...options, env:{...env, NETSTORM_USER_DATA:override}});
}

module.exports = {rootPresenceRoot}; // 같은 PC 사용자의 내장 서버만 찾는 main 경계에서 사용한다.
