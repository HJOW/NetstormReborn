// 18차 향상된 에셋 묶음의 존재 조회와 검증만 허용하는 IPC 경계다(elecpj 전용). 검증을 통과한 뒤에만 앱 전용 주소의 enhanced/ 가 열린다.
// 사용: const pack = new EnhancedPack({ directory, data, record }); makeEnhancedHandlers 로 두 통로를 등록한다.
//       주소 응답은 pack.directory(검증 전에는 null)를 resolveRequestFile 의 enhanced 폴더로 넘긴다.
// 사용 여부(options.cfg 의 enhancedAssets)는 다른 화면 설정과 함께 display-ipc.js 가 맡는다. (2026-12-25 E3015 EL-14-02·03 에서 추가)
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 향상 에셋 묶음의 manifest를 검증하는 함수이다.
const { verifyEnhancedPack } = require('./enhanced-pack-verify.js');

// 묶음 폴더 하나의 검증 결과를 앱 수명 동안 보유한다. (2026-12-25 E3015)
class EnhancedPack {
    // 묶음·게임 자료 폴더, 실패 기록 함수, 마지막 검증 결과다.
    #directory; #data; #record; #result = null;
    // 묶음 폴더, 게임 자료 폴더, 실패 기록 함수를 보관한다.
    constructor({ directory, data, record = () => {} }) { this.#directory = directory; this.#data = data; this.#record = record; }
    // 검증을 통과했을 때만 폴더를 돌려준다. 주소 응답이 이 값을 매 요청 읽는다.
    get directory() { return this.#result?.usable ? this.#directory : null; }
    // 묶음 목록이 있고 검증에 실패한 적이 없는지다. 옵션 행을 고를 수 있게 할지 정할 때 쓰며 파일을 읽지 않는다.
    available() { return this.#result ? this.#result.usable : fs.existsSync(path.join(this.#directory, 'manifest.json')); }
    // 묶음 전체를 한 번 검증한다. 쓸 수 없으면 원본 그림을 쓰도록 사유를 돌려주고 로그에 남긴다.
    load() {
        if (!this.#result) {
            this.#result = verifyEnhancedPack(this.#directory, this.#data);
            if (!this.#result.usable) this.#record(this.#result.reason);
        }
        const { usable, reason, sources } = this.#result;
        return { usable, reason, sources };
    }
}

// 최상위 문서의 인수 없는 호출만 받는다. 동기 통로는 존재 여부를, 비동기 통로는 검증 결과를 돌려준다. 경로는 주고받지 않는다. (2026-12-25 E3015)
// 사용: const handlers = makeEnhancedHandlers({ pack, isTrustedSender }); ipcMain.on(통로, handlers.available); ipcMain.handle(통로, handlers.load);
function makeEnhancedHandlers({ pack, isTrustedSender }) {
    // 호출자와 인수를 확인한 뒤 한 연산만 실행한다.
    const answer = (event, args, action) => {
        try { if (!isTrustedSender(event) || args.length !== 0) throw new Error('허용하지 않은 향상 묶음 호출입니다.'); return { ok: true, value: action() }; }
        catch (error) { return { ok: false, error: error.message }; }
    };
    return { available: (event, ...args) => { event.returnValue = answer(event, args, () => pack.available()); }, load: (event, ...args) => answer(event, args, () => pack.load()) };
}

module.exports = { EnhancedPack, makeEnhancedHandlers };
