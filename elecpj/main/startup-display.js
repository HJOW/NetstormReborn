// 창을 표시한 뒤 저장된 논리 출력 크기를 실제 콘텐츠 영역에 반영한다.
'use strict';
// 창의 콘텐츠 영역 크기를 정확히 맞추는 함수이다.
const { setExactContentSize } = require('./content-size.js');

// 운영체제가 창 생성 때 작업 영역으로 축소할 수 있으므로 창 모드에서 다시 지정한다.
function showWithContentSize(window, display, report) {
    window.show();
    try {
        if (!window.isFullScreen()) setExactContentSize(window, display.width, display.height);
    } catch (error) { report(error); }
}

// Linux는 숨겨진 Wayland 창의 첫 그리기가 지연돼도 문서 적재 후 표시한다. 두 사건 중 먼저 온 것만 처리한다.
function installStartupDisplay(window, display, report, platform = process.platform) {
    let shown = false; // 처음 표시 이후의 문서 재적재나 늦은 첫 그리기가 창을 다시 활성화하지 않게 한다.
    // 기존 콘텐츠 크기 복원과 전체화면 동작을 한 번의 표시에서 보존한다.
    const show = () => {
        if (shown || window.isDestroyed()) return;
        shown = true;
        window.removeListener('ready-to-show', show);
        window.webContents.removeListener('did-finish-load', show);
        showWithContentSize(window, display, report);
    };
    window.once('ready-to-show', show);
    if (platform === 'linux') window.webContents.once('did-finish-load', show);
}

module.exports = { showWithContentSize, installStartupDisplay };
