// 옵션 메뉴 Difficulty(난이도) 선택지와 Tell 대상 해석을 맡는 모듈이다(cpppj 11차 난이도의 `DifficultyMenuChoices`·`Patch1101.SetDifficulty(1|2|3|4|5)`에 대응). 계산 자체는 `ai-difficulty.js` 가 맡는다.
// 사용:
//   difficultyChoices(configured, unlocks, language) → 해금된 단계만 표시 순서로 제공한다. 기본은 Easy(1)·Normal(2)·Hard(3)이며 양끝은4·5다.
//   parseDifficultyTarget(target) → Tell 대상 `Patch1101.SetDifficulty(n)`(n 은 1~5, 대소문자 무시)에서 난이도 번호, 아니면 null.
// 선택은 설정 `difficulty` 에 저장되고 새 미션의 적 AI 생성 때 읽힌다(core/campaign-client-services.js). 이 모듈은 DOM 을 쓰지 않는다. (2026-11-20 WB04-E1096: 11차 난이도 옵션 메뉴 추가)
import { AiDifficulty, aiDifficultyFromValue, updateDifficultyUnlocks } from './ai-difficulty.js';

// 선택지 표(번역 키와 번호)이다. (2026-11-20 WB04-E1096)
const CHOICES = Object.freeze([
    Object.freeze({ label: 'Very Easy', number: AiDifficulty.VeryEasy }),
    Object.freeze({ label: 'Easy', number: AiDifficulty.Easy }),
    Object.freeze({ label: 'Normal', number: AiDifficulty.Normal }),
    Object.freeze({ label: 'Hard', number: AiDifficulty.Hard }),
    Object.freeze({ label: 'Very Hard', number: AiDifficulty.VeryHard }),
]);
// Tell 대상의 접두(소문자)이다. (2026-11-20 WB04-E1096)
const TARGET_PREFIX = 'patch1101.setdifficulty(';

// 현재 설정 값으로 체크한 선택지 목록을 만든다. (2026-11-20 WB04-E1096)
export function difficultyChoices(configured, unlocks = {}, language = 'english') {
    const current = availableDifficulty(configured, unlocks); // 숨긴 저장 선택은 보통에 체크한다.
    return CHOICES.filter((choice) => difficultyAvailable(choice.number, unlocks)).map((choice) => ({ label: extremeDifficultyLabel(choice.number, language) ?? choice.label, number: choice.number, checked: choice.number === current }));
}

// Tell 대상에서 난이도 번호만 읽는다. 1~5 숫자 하나만 받고 해금은 소비자가 검사한다. (2026-11-20 WB04-E1096)
export function parseDifficultyTarget(target) {
    const lower = String(target ?? '').toLowerCase();
    if (!lower.startsWith(TARGET_PREFIX) || !lower.endsWith(')')) return null;
    const digits = lower.slice(TARGET_PREFIX.length, -1);
    if (!/^[1-5]$/u.test(digits)) return null;
    const number = Number(digits);
    return CHOICES.some((choice) => choice.number === number) ? number : null;
}

// 같은 설정 getter에서 영구 해금 키를 읽는다. CPP와 같이 비영 정수가 해금이다.
export function readDifficultyUnlocks(get) {
    const enabled = (key) => { const value = Number(get(key) ?? 0); return Number.isInteger(value) && value !== 0; }; // 손상 문자열을 해금으로 취급하지 않는다.
    return { veryEasy: enabled('difficultyVeryEasyUnlocked'), veryHard: enabled('difficultyVeryHardUnlocked') };
}

// 정상 세 단계는 항상 허용하고 양끝은 해금 상태를 요구한다.
export function difficultyAvailable(level, unlocks = {}) {
    return level === AiDifficulty.VeryEasy ? Boolean(unlocks.veryEasy) : level === AiDifficulty.VeryHard ? Boolean(unlocks.veryHard) : [1, 2, 3].includes(level);
}

// 저장·직접 명령·AI 소비에서 잠긴 선택과 미지 값을 보통으로 해석한다.
export function availableDifficulty(value, unlocks = {}) {
    const level = aiDifficultyFromValue(value); // 기존 번호의 의미를 먼저 보존한다.
    return difficultyAvailable(level, unlocks) ? level : AiDifficulty.Normal;
}

// CPP의 여섯 언어 양끝 문구를 직접 공급한다. 기존 세 단계는 번역표를 계속 사용한다.
export function extremeDifficultyLabel(level, language) {
    if (level !== 4 && level !== 5) return null;
    const labels = { 2: ['Très facile', 'Très difficile'], french: ['Très facile', 'Très difficile'], 3: ['Sehr leicht', 'Sehr schwer'], german: ['Sehr leicht', 'Sehr schwer'], 4: ['Muy fácil', 'Muy difícil'], spanish: ['Muy fácil', 'Muy difícil'], 5: ['とても易しい', 'とても難しい'], japanese: ['とても易しい', 'とても難しい'], 7: ['아주 쉬움', '아주 어려움'], korean: ['아주 쉬움', '아주 어려움'] }; // 원문 언어 번호와 웹 언어 이름을 함께 받는다.
    return (labels[language] ?? ['Very Easy', 'Very Hard'])[level === 4 ? 0 : 1];
}

// 실제로 생성한 공식 결과 창만 영구 설정에 기록한다. 시작 난이도는 호출자가 캡처한 값을 쓴다.
export function recordDifficultyMissionResult(settings, context, section, shown) {
    if (!shown || !context?.officialCampaign || !settings) return false;
    const name = String(section).toLowerCase(); // 원문 팀 전멸 안내가 개인 실패 안내보다 먼저 열릴 수 있다.
    const result = name === 'badteamdead' ? 'victory' : ['failed', 'goodteamdead'].includes(name) ? 'defeat' : 'other'; // 미확정·중단 안내는 해금하지 않는다.
    const before = readDifficultyUnlocks((key) => settings.get(key)), after = updateDifficultyUnlocks(before, context.mission, aiDifficultyFromValue(context.startingDifficulty), result, true); // 현재 선택 대신 실제 시작 값을 사용한다.
    if (!before.veryEasy && after.veryEasy) settings.set('difficultyVeryEasyUnlocked', 1);
    if (!before.veryHard && after.veryHard) settings.set('difficultyVeryHardUnlocked', 1);
    return before.veryEasy !== after.veryEasy || before.veryHard !== after.veryHard;
}
