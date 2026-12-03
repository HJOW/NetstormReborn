// R 프로세스의 초기1 난수 DWORD를 Client의 두 난수 스트림과 분리한다. 근거: cpppj/src/root/Random.h.
import { CrtRandom } from '../../../webpj/www/core/random.js';

// 같은 MSVC LCG/15비트 계산만 재사용한다. 서버 reset/Challenge 교체 시 이 owner를 재생성하지 않는다.
export class RootRandom {
    // 프로세스 전용 현재004cda10이며 첫 생성의 초기값만1이다.
    #random = new CrtRandom(1);
    // 다음15비트 값을 계산해 같은 서버 상태를 전진한다.
    next() { return this.#random.next(); }
    // 원문 Seed처럼0도 그대로 기록한다.
    seed(value) { this.#random.setState(value); }
    // 소비하지 않고 같은 현재 DWORD를 조회한다.
    state() { return this.#random.state; }
}
