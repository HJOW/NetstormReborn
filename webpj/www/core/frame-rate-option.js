// 출력 프레임의 기본/향상 계약이다. 웹은 원본 기준 기본만 실행하며 향상은 잠금 표시한다.
// 원본의 내부75 상한은 표시 일정에만 사용하고 저장값/일반 명령으로 조절하지 않는다.

// 원본 10.78의 내부 화면 루프 상한이다. 대상별 애니메이션 타이머와 구별한다.
export const ORIGINAL_FRAME_RATE = 75;
// 공통 저장 번호다. 웹의 유효 모드는 기본0뿐이며 향상1은 잠금 행을 표시할 때만 쓴다.
export const FRAME_QUALITY_CHOICES = Object.freeze([0, 1]);
// 모드 선택 Tell의 정확한 접두와 rAF 시각 흔들림 허용 밀리초다.
const TARGET_PREFIX = 'patch1101.setframequality(';
const JITTER_MS = 1.5;

// 웹에서 받은 어떤 저장/직접 입력도 기본으로 정규화하여 잠금을 우회하지 못하게 한다.
export function normalizeFrameQuality() { return 0; }

// 공통 모드 명령의0/1 한 자리만 읽는다. 실제 웹 적용 가능 여부는 정규화에서 결정한다.
export function parseFrameQualityTarget(target) {
    const lower = String(target ?? '').toLowerCase(); // 원본 명령과 같은 대소문자 무시 비교다.
    if (!lower.startsWith(TARGET_PREFIX) || !lower.endsWith(')')) return null;
    const digits = lower.slice(TARGET_PREFIX.length, -1); // 부호·공백·선행0을 받지 않는 저장 번호다.
    return digits === '0' || digits === '1' ? Number(digits) : null;
}

// 옛 FPS 선택은 아무 상태도 바꾸지 않고 소비하여 파일/대화창 요청으로도 이어지지 않게 한다.
export function isLegacyFrameRateTarget(target) { return String(target ?? '').toLowerCase().startsWith('patch1101.setframerate('); }

// 기본에는 체크·사용 가능, 향상에는 잠금 문구·사용 불가를 명시하여 마우스/키 입력을 모두 막는다.
export function frameQualityChoices() {
    return [{ label: 'Basic', number: 0, checked: true, enabled: true }, { label: 'Enhanced (Locked)', number: 1, checked: false, enabled: false }];
}

// 이번 rAF가 원본 기준의 다음 표시 기회인지 확인한다. 사용자가 넘긴 FPS 인자는 사용하지 않는다.
export function frameDue(now, last) {
    if (last === null || last === undefined) return true;
    return now - last >= 1000 / ORIGINAL_FRAME_RATE - JITTER_MS;
}