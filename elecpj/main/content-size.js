// Electron 창 콘텐츠 크기를 설정하고 배율 반올림에 의한 작은 오차를 보정한다.
'use strict';

// 실제 콘텐츠 크기의 2픽셀 이내 차이만 최대 두 번 보정하며 실패는 호출자에게 전달한다.
function setExactContentSize(window, width, height) {
    let requestedWidth = width, requestedHeight = height;
    // 한 번의 원래 요청과 두 번의 작은 반올림 보정만 허용한다.
    for (let attempt = 0; attempt < 3; attempt++) {
        window.setContentSize(requestedWidth, requestedHeight);
        const [actualWidth, actualHeight] = window.getContentSize();
        const deltaWidth = width - actualWidth, deltaHeight = height - actualHeight;
        if (deltaWidth === 0 && deltaHeight === 0) return;
        if (Math.abs(deltaWidth) > 2 || Math.abs(deltaHeight) > 2) break;
        requestedWidth += deltaWidth; requestedHeight += deltaHeight;
    }
    throw new Error('요청한 창 콘텐츠 크기를 적용할 수 없습니다.');
}

module.exports = { setExactContentSize };
