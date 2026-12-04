// 내장 서버의 실제 IPC와 Windows 원문 창 조회를 결합한다. 부재와 장치 오류를 구별한다.
'use strict';
const {findElectronRoot} = require('./root-presence.js'); // 같은 사용자 루트의 모든 내장 worker를 실제 로컬 IPC로 확인한다.
const {findNativeRootWindow} = require('./root-window-query.js'); // 별도 cpppj Root는 원문의 Windows 창 제목으로 확인한다.

// 사용: await findLocalRoot(userRoot). Linux/macOS에는 Windows 전용 cpppj R.exe가 없으므로 내장 IPC만 선택한다.
async function findLocalRoot(userRoot, {platform = process.platform, embedded = findElectronRoot, native = findNativeRootWindow} = {}) {
    if (!['win32', 'linux', 'darwin'].includes(platform)) throw new Error('Root 존재 조회를 지원하지 않는 플랫폼입니다.');
    const found = await embedded(userRoot); // 다른 내장 실행본도 같은 실제 worker 수명을 따른다.
    if (typeof found !== 'boolean') throw new TypeError('내장 Root 존재 조회의 실제 불리언이 필요합니다.');
    if (found || platform !== 'win32') return found;
    const external = await native(); // Windows의 실제 부재가 확정됐을 때만 false를 반환한다.
    if (typeof external !== 'boolean') throw new TypeError('Windows Root 창 조회의 실제 불리언이 필요합니다.');
    return external;
}

module.exports = {findLocalRoot}; // main의 고정 인수 없는 존재 IPC에만 연결한다.
