// CPP RawCampaignSession::FinalizeBattleLeave의 Core WORD 포화/반복 조회·저장 순서다.
// 장치는 실제 현재 Core/Template를 매 호출 빌리며 앞선 쓰기 뒤 실패를 되돌리지 않는다.
export function finalizeBattleLeave(reason, hooks) {
    if (!hooks.canLeave() || reason === 9) {
        // 원문의 unsigned WORD를 각 원문 getter 위치에서 다시 읽는다.
        const word = offset => { const bytes = hooks.core(); if (offset + 2 > bytes.length) throw new RangeError('Leave Core WORD 물리 범위'); return bytes[offset] | bytes[offset + 1] << 8; };
        const early = hooks.captureEnd() !== 0; let value = 0, offset = 0; // CanLeave 효과 뒤 timer.isRunning을 읽는다.
        if (!early) {
            let zero = false;
            if (word(0) - 1 < 0x7fbd) { if (word(0) - 1 < 0) zero = true; }
            if (!zero) value = word(0) - 1 < 0x7fbd ? word(0) - 1 : 0x7fbc;
        } else {
            offset = 2; if (word(2) + 1 < 0x7fbd) hooks.core(); // 원문이 버리는 두 번째 Core getter도 실행한다.
            value = word(2) + 1 < 0x7fbd ? word(2) + 1 : 0x7fbc;
        }
        const target = hooks.core(); if (offset + 2 > target.length) throw new RangeError('Leave Core WORD 쓰기 물리 범위');
        target[offset] = value & 255; target[offset + 1] = value >>> 8 & 255;
        hooks.writeCore(hooks.templateOwner()); hooks.changed(hooks.templateOwner());
        if (early) hooks.status(10, hooks.localOwner(), 0);
    }
    hooks.snapshot();
}
