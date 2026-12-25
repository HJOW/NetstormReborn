// 제품 AI의 최종 배치에 현재 예산 검사를 더하고 독립 원문 배치 몸체는 유지한다.
import { RawAiDeployment } from './raw-ai-deployment.js';

// 실제 게임에서는 이 파생형을 사용하며 원문 관측 검사는 기존 RawAiDeployment를 직접 사용한다.
export class AiDeploymentWithBudget extends RawAiDeployment {
    // 현재 유효 비용이 담긴 같은 TYPE 표다.
    #types;

    // 기존 배치 장치를 그대로 빌리고 모든 요청에 자금 관문을 적용한다. 데모도 예외가 없다(cpppj 1577과 같음, 2026-12-26 WB-CP1577).
    constructor(memory, pool, types, create, globals, hooks) {
        super(memory, pool, types, create, globals, hooks);
        this.#types = types;
    }

    // 생산 재고 삭제·대기 예약·차감 전에 현재 본체/비용을 읽는다. 부족하면 false, 나머지는 기존 배치를 실행한다.
    place(token, type, x, y, argument, direction) {
        const affordable = this.canAfford(token, type);
        if (this.#types[type].cost > 0 && !affordable) return false;
        return super.place(token, type, x, y, argument, direction);
    }
}
