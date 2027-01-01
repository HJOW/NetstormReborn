// 21차 캠페인 "Twisted Tide" 의 스테이지 자료를 읽고 시작 자료(대본 머리말·빈 월드 fort·파일 읽기)를 만드는 모듈이다.
// 사용: const data = parseKeepIslandStages(bytes); const stage = findKeepIslandStage(data, 'KeepIsland1');
//       const source = createKeepIslandFileSource({ data, stage, technology: keepIslandTechnology(records, data.rules), difficulty: () => keepIslandDifficultyIndex(옵션 값), emptyWorld: makeKeepIslandWorldFort(baseFort, stage), pathSpec, read });
//       guide.begin(stage.id, 0, 0, source) 로 시작한다. 자료 형식은 assets/keep-your-island/README.md 를 따른다. 이 모듈은 DOM 을 쓰지 않는다.
// (2026-12-29 E3055: AGENTS.md 21차 캠페인 추가)
import { AiDifficulty, aiDifficultyFromValue } from './ai-difficulty.js';
import { makeSkirmishEmptyWorldFort } from './skirmish-setup.js';
import { NO_GROUP } from '../assets/type-flags.js';

// 스테이지 자료의 게임 데이터 경로이다(prepare-assets.js 가 assets/keep-your-island/stages.json 을 그대로 복사한다).
export const KEEP_ISLAND_DATA_PATH = '\\D\\keepIslandStages.json';
// 무한 모드 스테이지 자료의 게임 데이터 경로이다(assets/keep-your-island/endless.json 그대로). 여섯 스테이지와 파일을 나눠, 무한 모드를 모르는 판본은 그대로 동작한다. (2027-01-01 E3093)
export const KEEP_ISLAND_ENDLESS_PATH = '\\D\\keepIslandEndless.json';
// 캠페인 목록 대본의 이름(확장자는 언어)과 이 모듈이 받아들이는 자료 형식 번호이다.
export const KEEP_ISLAND_LIST = 'KeepIsland';
const DATA_FORMAT = 1;
// fort 섹션 중 Territory 의 위치와 한 기록의 크기이다.
const TERRITORY_SECTION = 6;

// 이름을 ASCII 소문자로 바꾼다.
function lower(text) { return String(text).replace(/[A-Z]/gu, (letter) => letter.toLowerCase()); }
// 객체와 그 안의 배열/객체를 모두 얼린다(자료를 여러 모듈이 함께 읽는다).
function freezeDeep(value) {
    if (value && typeof value === 'object') { Object.values(value).forEach(freezeDeep); Object.freeze(value); }
    return value;
}

// 스테이지 자료 바이트(UTF-8 JSON)를 읽어 얼린 객체로 돌려준다. endless 는 무한 모드 자료의 바이트이며 주면 그 스테이지를 목록 끝에 더한다. 형식 번호가 다르거나 스테이지가 없으면 오류이다.
export function parseKeepIslandStages(bytes, endless = null) {
    if (!bytes?.length) throw new Error('Twisted Tide 스테이지 자료가 없습니다');
    const data = JSON.parse(new TextDecoder().decode(bytes));
    if (data.format !== DATA_FORMAT || !Array.isArray(data.stages) || !data.stages.length) throw new Error('Twisted Tide 스테이지 자료 형식 오류');
    if (endless?.length) {
        const extra = JSON.parse(new TextDecoder().decode(endless)), rule = extra.stage?.endless, count = extra.stage?.waves?.length;
        if (extra.format !== DATA_FORMAT || !(rule?.repeatFrom >= 1 && rule.repeatFrom <= count) || !(rule.hpPercent > 0) || !(rule.hpLimit > 0)) throw new Error('Twisted Tide 무한 모드 자료 형식 오류');
        data.stages.push(extra.stage);
    }
    return freezeDeep(data);
}

// 옵션의 난이도 값을 rules.difficultyHp 의 자리(0 아주 쉬움 ~ 4 아주 어려움)로 바꾼다. rules.difficultyMoney 도 같은 자리를 쓴다. 이 캠페인에서 난이도는 적 HP 와 시작 자금에만 쓴다.
export function keepIslandDifficultyIndex(value) {
    return [AiDifficulty.VeryEasy, AiDifficulty.Easy, AiDifficulty.Normal, AiDifficulty.Hard, AiDifficulty.VeryHard].indexOf(aiDifficultyFromValue(value));
}

// 이 이름이 이 캠페인의 스테이지(KeepIsland1~6과 무한 모드 KeepIsland7)인지 판정한다(대소문자 무시).
export function isKeepIslandMissionName(name) { return /^keepisland[1-7]$/u.test(lower(name)); }
// 이름으로 스테이지를 찾는다. 없으면 null 이다.
export function findKeepIslandStage(data, name) { return data.stages.find((stage) => lower(stage.id) === lower(name)) ?? null; }

// 시작 기술 목록(`;` 구분)을 만든다: 원본 "all" 과 같은 종류(group 이 정해진 타입)에서 금지 유닛만 뺀다. records 는 createFortTypes(...).records 이다.
// "all" 을 그대로 쓰면 금지 유닛이 워크샾의 지식 목록에 남아, 골라도 만들 수 없으면서 생산 칸만 차지한다. (2026-12-29 E3057)
export function keepIslandTechnology(records, rules) {
    const forbidden = new Set(rules.forbidden.map(lower));
    return records.filter((record) => record.group !== NO_GROUP && !forbidden.has(lower(record.name))).map((record) => record.name).join(';');
}

// 스테이지 하나에 공통인 [Header] 본문을 만든다. 시작 자금은 난이도 자리(difficulty, keepIslandDifficultyIndex 의 결과)에 맞는 값이고 금지 유닛은 난이도와 관계없이 같다. technology 는 keepIslandTechnology 의 결과이다. (2026-12-30 E3080: 난이도별 시작 자금)
export function buildKeepIslandHeader(rules, technology, difficulty) {
    const money = rules.difficultyMoney[difficulty]; if (!(money > 0)) throw new RangeError('Twisted Tide 시작 자금의 난이도 범위 오류');
    const deny = rules.forbidden.map((type) => `;${type}`).join('');
    return `[Header]\nmissionType="Tutorial"\nmissionNumber=1\nmyStartMoney=${money}\nmyTech="${technology}"\n${deny ? `techAllowed="deny${deny}"\n` : ''}`;
}

// 기준 fort 에서 섬 하나만 있는 월드 fort 를 만든다. 섬 기록은 [패턴|회전, 소유자 1, 행/열, 씨앗, 0, 0] 이다. 기준 fort 가 잘못되었으면 오류이다.
export function makeKeepIslandWorldFort(baseFort, stage) {
    const fort = makeSkirmishEmptyWorldFort(baseFort), island = stage.island;
    if (!fort.length) throw new Error('Twisted Tide 기준 fort 를 읽을 수 없습니다');
    let position = 2;
    // Territory 앞의 섹션을 길이만큼 건너뛴다.
    for (let section = 0; section < TERRITORY_SECTION; section += 1) position += fort[position] | (fort[position + 1] << 8);
    fort.set([(island.pattern | (island.rotation << 6)) & 0xff, 1, ((island.row - 1) << 4) | (island.column - 1), island.seed, 0, 0], position + 2);
    return fort;
}

// 언어 대본 바이트 앞(UTF-8 BOM 이 있으면 그 뒤)에 머리말을 붙인다.
export function joinKeepIslandScript(header, body) {
    const mark = body[0] === 0xef && body[1] === 0xbb && body[2] === 0xbf ? 3 : 0, head = new TextEncoder().encode(header);
    const joined = new Uint8Array(body.length + head.length);
    joined.set(body.subarray(0, mark), 0); joined.set(head, mark); joined.set(body.subarray(mark), mark + head.length);
    return joined;
}

// 이 스테이지의 대본과 월드 fort 만 서비스하는 파일 읽기 함수를 만든다: (경로) => 바이트 | null.
// 대본은 요청한 언어 파일에 머리말을 붙인 것이고, 그 언어 파일이 없으면 null 이다. pathSpec(이름, 값)·read(경로) 는 게임 데이터의 현재 함수이다.
// difficulty() 는 대본을 읽을 때의 난이도 자리이다. 다시 시작하면 같은 함수로 다시 읽으므로 바뀐 난이도의 시작 자금이 들어간다. (2026-12-30 E3080)
// 미션 중에 언어를 바꾸면 새 언어의 대본 경로로 다시 물으므로 매번 게임 데이터에서 읽는다.
export function createKeepIslandFileSource({ data, stage, technology, difficulty, emptyWorld, pathSpec, read }) {
    const key = (path) => lower(String(path).replace(/\\/gu, '/')), header = () => buildKeepIslandHeader(data.rules, technology, difficulty());
    const fortKey = key(pathSpec('fortSpec', stage.id)), scriptStem = `/${lower(stage.id)}.`;
    return (path) => {
        const wanted = key(path);
        if (wanted === fortKey) return emptyWorld;
        if (!wanted.includes(scriptStem) || wanted.endsWith('.fort')) return null;
        const body = read(path);
        return body?.length ? joinKeepIslandScript(header(), body) : null;
    };
}
