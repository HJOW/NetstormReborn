// 현재 설치 owner의 원문 객체 취득을 같은 World/Contained/Form/커서에 연결한다. 선택이나 새 게임 저장소를 만들지 않는다.
import { pickupObjectForCursor } from '../../../webpj/www/core/client-input-commands.js';

// loaded 전에는 아무 효과도 실행하지 않는다. 각 가상 효과는 도달할 때 현재 owner의 하위를 다시 조회한다.
export function takeSessionEditorObject(owner, source, flags = 0) {
    if (!owner?.loaded) throw new Error('설치 전 편집 객체 취득 Session');
    pickupObjectForCursor(owner.core.pool, source, flags, {
        unpop: (sid, value) => owner.world.unpop(sid, value), // 같은 실제 공간/화면 목록에서 원래 객체를 먼저 뺀다.
        create: (...args) => owner.contained.create(...args), // 원문 부모 SID/TYPE/WORD/80/10/0을 현재 Form 생성기에 그대로 전달한다.
        take: (form, value) => owner.cursor.take(form, value), // 같은 실제 커서의 비용/위치/미리보기 수명에 flags|100을 전달한다.
    });
}
