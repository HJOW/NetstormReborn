// 창을 표시한 뒤 저장된 논리 출력 크기를 실제 콘텐츠 영역에 반영한다.
'use strict';
const { setExactContentSize } = require('./content-size.js');

// 운영체제가 창 생성 때 작업 영역으로 축소할 수 있으므로 창 모드에서 다시 지정한다.
function showWithContentSize(window, display, report) {
    window.show();
    try {
        if (!window.isFullScreen()) setExactContentSize(window, display.width, display.height);
    } catch (error) { report(error); }
}

module.exports = { showWithContentSize };
