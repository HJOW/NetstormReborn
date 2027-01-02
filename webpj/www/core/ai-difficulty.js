// 11차 다섯 단계 난이도의 순수 계산이다. CPP1493 계약의 기존 저장 번호·600BYTE 설정·정수 경계를 보존한다.
// 난이도 단계이다. 값은 설정 파일(options.cfg)의 difficulty 값과 같고, 없거나 범위 밖이면 보통이다. (2026-11-15 WB04-E554)
export const AiDifficulty = Object.freeze({ Easy: 1, Normal: 2, Hard: 3, VeryEasy: 4, VeryHard: 5 });
// 설정 파일에 저장하는 난이도 키 이름이다(옵션 메뉴와 스커미시 화면이 공유한다). (2026-11-15 WB04-E554)
export const DIFFICULTY_CONFIG_KEY = 'difficulty';
// 쉬움의 느려짐과 어려움의 원본 주기 배율이다.
export const EASY_CYCLE_FACTOR = 2;
export const HARD_CYCLE_FACTOR = 1;
// 양끝 난이도에서 주기에 곱하는 배율이다.
export const VERY_EASY_CYCLE_FACTOR = 4;
export const VERY_HARD_CYCLE_FACTOR = 0.5;
// AI 설정의 float 주기 필드 오프셋(ai%sBridgeDrawRate/StuffRefreshRate/TimeBetweenMoves), 채취 유닛 수(ai%sCollectors)·강제 적(ai%sEnemy) 오프셋과 설정 전체 크기이다. (2026-11-15 WB04-E554)
const CYCLE_OFFSETS = Object.freeze([0x220, 0x224, 0x228]);
const COLLECTORS_OFFSET = 0x234;
// 미션 대본의 signed DWORD 시작 자금 위치다.
const START_MONEY_OFFSET = 0x22c;
const FORCED_ENEMY_OFFSET = 0x240;
const SETTINGS_BYTES = 600;

// 설정이 정확히 600바이트인지 확인하고 호스트 정렬과 무관한 DataView 를 만든다. (2026-11-15 WB04-E554)
function copyOf(settings, message) {
    if (settings.length !== SETTINGS_BYTES) throw new RangeError(message);
    const copy = new Uint8Array(settings);
    return { copy, view: new DataView(copy.buffer) };
}

// 난이도의 행동 주기 배율이다. 설정 세 값과 인공지능별 행동 속도(ai-pace.js)가 같은 값을 쓴다. (2027-01-02 WB04-E3097)
export function aiCycleFactor(level) { return level === AiDifficulty.VeryEasy ? VERY_EASY_CYCLE_FACTOR : level === AiDifficulty.Easy ? EASY_CYCLE_FACTOR : level === AiDifficulty.VeryHard ? VERY_HARD_CYCLE_FACTOR : 1; }

// 저장된 1~5를 읽으며 0·누락·범위 밖은 보통이다. 숨김 해금 검사는 선택 소비자가 별도로 수행한다.
export function aiDifficultyFromValue(value) {
    const normalized = value >>> 0;
    if (normalized === AiDifficulty.Easy) return AiDifficulty.Easy;
    if (normalized === AiDifficulty.Hard) return AiDifficulty.Hard;
    if (normalized === AiDifficulty.VeryEasy) return AiDifficulty.VeryEasy;
    if (normalized === AiDifficulty.VeryHard) return AiDifficulty.VeryHard;
    return AiDifficulty.Normal;
}

// 난이도를 설정 파일에 저장하는 정수로 바꾼다(열거값 그대로, aiDifficultyFromValue 의 역함수). (2026-11-15 WB04-E554)
export function aiDifficultyToValue(level) { return level >>> 0; }

// 600바이트 AI 설정의 사본에 난이도를 적용해 돌려준다. 입력은 바꾸지 않는다. (2026-11-15 WB04-E554)
export function applyAiDifficulty(settings, level) {
    const { copy, view } = copyOf(settings, 'AI 난이도: 설정은 600바이트여야 한다');
    level = aiDifficultyFromValue(level);
    if (level === AiDifficulty.Normal || level === AiDifficulty.Hard) return copy;
    const factor = aiCycleFactor(level);
    // 세 주기 필드를 차례로 곱한다. 0 이하/비유한 값(예: 다리 주기 0)은 배율로 바꿀 수 없어 그대로 둔다.
    for (const offset of CYCLE_OFFSETS) {
        const value = view.getFloat32(offset, true);
        if (Number.isFinite(value) && value > 0) view.setFloat32(offset, Math.fround(value * factor), true);
    }
    // 쉬운 두 단계는 0에서도 최소 한 개를 보장하며 음수 오류값은 보존한다.
    if (level === AiDifficulty.Easy || level === AiDifficulty.VeryEasy) {
        const collectors = view.getInt32(COLLECTORS_OFFSET, true);
        if (collectors >= 0) view.setInt32(COLLECTORS_OFFSET, Math.max(1, Math.trunc(level === AiDifficulty.Easy ? collectors * 2 / 3 : collectors / 2)), true);
    }
    return copy;
}

// 강제 적 번호가 1..8 밖이거나 자기 자신이면 0 으로 정리한 사본을 돌려준다. 0(자동 선택)과 정상 값은 바꿀 것이 없어 null 이다. (2026-11-15 WB04-E554)
export function sanitizeAiForcedEnemy(settings, owner) {
    if (settings.length !== SETTINGS_BYTES) throw new RangeError('AI 설정은 600바이트여야 한다');
    // 일반 배열 입력도 받으므로 바이트 배열로 바꿔 읽는다(복사 없이 Uint8Array 는 그대로 쓴다).
    const bytes = settings instanceof Uint8Array ? settings : Uint8Array.from(settings);
    const forced = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(FORCED_ENEMY_OFFSET, true);
    // 정상이거나 자동 선택이면 바꾸지 않는다.
    if (forced === 0 || (forced <= 8 && forced !== (owner >>> 0))) return null;
    const { copy, view } = copyOf(settings, 'AI 설정은 600바이트여야 한다');
    view.setUint32(FORCED_ENEMY_OFFSET, 0, true);
    return copy;
}

// 기본 간헐천 용량 3000만 미션 난이도로 조정한다. LAN·데모·편집과 명시 옵션은 유지한다.
export function difficultyGeyserCapacity(original, level, mission) {
    if (!mission || original !== 3000) return original;
    if (level === AiDifficulty.VeryEasy) return 4000;
    if (level === AiDifficulty.Hard || level === AiDifficulty.VeryHard) return 2000;
    return original;
}

// 플레이어와 동맹이 더 갖고 시작하는 스톰파워다. 아주 쉬움 2000, 쉬움 1000이고 나머지는 0이다. (2026-12-27 E3038: AGENTS.md 11차 변경)
export function friendlyStartBonus(level) { return level === AiDifficulty.VeryEasy ? 2000 : level === AiDifficulty.Easy ? 1000 : 0; }

// 동맹 AI 설정의 시작 자금에 friendlyStartBonus 를 더한 사본이다. signed DWORD 상한을 넘지 않으며 적 AI에는 호출하지 않는다. (2026-12-27 E3038)
export function addAllyDifficultyMoney(settings, level) {
    const { copy, view } = copyOf(settings, 'AI 동맹 자원: 설정은 600바이트여야 한다');
    const bonus = friendlyStartBonus(level); // 단계별 시작 SP 가산액이다.
    if (bonus) view.setInt32(START_MONEY_OFFSET, Math.min(2147483647, view.getInt32(START_MONEY_OFFSET, true) + bonus), true);
    return copy;
}

// 적 미션 AI의 시작 자금과 채취 목표(어려움 +1, 아주 어려움 +2)를 가산한 사본이다. 일반 동맹에는 호출하지 않는다. (2026-12-27 E3038: 아주 어려움을 +1에서 +2로 바꿈)
// money 를 거짓으로 주면 시작 자금은 두고 채취 유닛만 더한다. 보유 자금 정책에서 빠지는 튜토리얼 1~6이 쓴다. (2026-12-27 E3039)
export function addEnemyDifficultyResources(settings, level, money = true) {
    const { copy, view } = copyOf(settings, 'AI 적 자원: 설정은 600바이트여야 한다');
    const bonus = level === AiDifficulty.Hard ? 1000 : level === AiDifficulty.VeryHard ? 2000 : 0; // 단계별 시작 SP 가산액이다.
    if (!bonus) return copy;
    if (money) view.setInt32(START_MONEY_OFFSET, Math.min(2147483647, view.getInt32(START_MONEY_OFFSET, true) + bonus), true);
    const collectors = view.getInt32(COLLECTORS_OFFSET, true); // 음수 오류값과 signed 상한은 유지한다.
    if (collectors >= 0) view.setInt32(COLLECTORS_OFFSET, Math.min(2147483647, collectors + (level === AiDifficulty.VeryHard ? 2 : 1)), true);
    return copy;
}

// 공식 캠페인의 확정 승패와 플레이 시작 난이도로 두 영구 해금을 누적한다. 중단·다른 미션은 바꾸지 않는다.
export function updateDifficultyUnlocks(current, mission, level, result, campaign) {
    const next = { veryEasy: Boolean(current.veryEasy), veryHard: Boolean(current.veryHard) }; // 기존 해금은 다시 잠기지 않는다.
    if (!campaign) return next;
    const name = String(mission).toLowerCase(); // 공식 ASCII 식별자의 대소문자는 구분하지 않는다.
    if (result === 'victory' && name === 'finalconfrontation' && (level === AiDifficulty.Normal || level === AiDifficulty.Hard)) next.veryHard = true;
    if (result === 'defeat' && ['thewarbegins', 'masterofwhirligigs', 'savetheisland'].includes(name) && (level === AiDifficulty.Easy || level === AiDifficulty.Normal)) next.veryEasy = true;
    return next;
}
