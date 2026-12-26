import { report } from './lib/report.js';

// 패키지 내부의 보고 함수를 가져와 사건별 상태 사본을 전달한다.
export default function registerMod(ns) {
    // 첫 경고로 로그를 열고 실제 준비 완료 상태를 기록한다.
    ns.on('sessionStart', () => report(ns, 'start', 'warn'));
    // 게임 시계마다 같은 함수로 선택과 별도 난수 표본을 기록한다.
    ns.on('tick', () => report(ns, 'tick', 'info'));
}
