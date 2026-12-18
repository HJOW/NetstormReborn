// 11.01 승인 최종 캠페인 엔딩의 상태·입력·전체 화면 그림을 DOM 없이 옮긴 모듈이다(cpppj client/FinalCampaignEnding.cpp/.h, CP1476~1478, 원본과의 승인된 차이).
// 순서: Final Confrontation 의 실제 성공 안내 생성(arm) → 그 안내의 `MissionAbort,1` 확인(confirm) → 승리 그림 전체 화면 → 새 누름(input) → 호스트가 메인 메뉴로 이동.
// 계약: docs/final-campaign-ending-1101-contract.md. 그림 읽기·팔레트·음악·일시 정지·화면 전환은 호출자(netstorm.js)가 맡는다.
// 사용: const ending = new FinalCampaignEnding(); ending.arm(문맥, 'BadTeamDead'); if (ending.confirm(1, () => 그림)) {...}; if (ending.input('escape', true)) 닫기().
// (2026-12-18 WB04-E2797: WB-END-01 공유 엔딩 흐름 추가)
import { asciiLower } from '../assets/config.js';

// 엔딩을 부르는 공식 최종 미션의 이름(대소문자 무시)이다.
export const FINAL_ENDING_MISSION = 'finalconfrontation';
// 성공 안내를 만든 대본 구역 이름(대소문자 무시)이다.
export const FINAL_ENDING_SECTION = 'badteamdead';
// 게임 데이터의 승리 그림 경로이다(원본 첫 GIF 프레임 640×480 을 재사용).
export const FINAL_ENDING_IMAGE = 'd/victory.gif';
// 엔딩 동안 요청하는 음악 이름이다.
export const FINAL_ENDING_MUSIC = 'fanfare.mus';
// 엔딩을 끝낼 수 있는 입력 이름이다(왼쪽·오른쪽 클릭, Esc, Enter, Space).
export const FINAL_ENDING_KEYS = Object.freeze(['left', 'right', 'escape', 'enter', 'space']);

// 한 미션 수명의 무장 → 표시 → 종료 상태이다. 미션 교체·재시작·앱 종료 때 reset() 으로 반납한다. (2026-12-18 WB04-E2797)
export class FinalCampaignEnding {
    // 성공 안내 확인을 기다리는지, 그림이 화면을 차지하는지, 이번 미션에서 이미 한 번 불렀는지의 잠금이다.
    #armed = false; #active = false; #shown = false;
    // 현재 눌려 있는 입력 이름이다. 엔딩을 연 확인 입력의 반복/뗌을 소비하려면 비활성 때도 추적해야 한다.
    #down = new Set();
    // 표시 동안만 소유하는 승리 그림 { width, height, indices } 이다.
    #image = null;

    // 확인을 기다리는지 읽는다.
    get armed() { return this.#armed; }
    // 그림이 화면·입력을 독점하는지 읽는다.
    get active() { return this.#active; }
    // 이번 미션에서 이미 불렀는지 읽는다.
    get shown() { return this.#shown; }

    // 실제로 생성한 승패 안내마다 부른다. 공식 최종 미션의 일반 캠페인(데모·시험 전투·편집·LAN 제외) 성공 안내만 무장하고 다른 안내는 해제한다.
    // context = { mission, campaign, demo, testBattle, editor, lan }. 이미 표시했거나 표시 중이면 바꾸지 않는다. (2026-12-18 WB04-E2797)
    arm({ mission, campaign, demo, testBattle, editor, lan }, section) {
        if (this.#active || this.#shown) return;
        this.#armed = asciiLower(String(mission ?? '')) === FINAL_ENDING_MISSION && Boolean(campaign) && !demo && !testBattle && !editor && !lan
            && asciiLower(String(section ?? '')) === FINAL_ENDING_SECTION;
    }

    // MissionAbort 확인 명령의 인자(y)가 1 이고 무장 상태일 때만 그림을 한 번 읽어 표시를 시작하고 true 이다. 그림 읽기/검사 실패는 무장을 보존한 채 던진다. (2026-12-18 WB04-E2797)
    confirm(argument, load) {
        if (!this.#armed || this.#shown || argument !== 1) return false;
        const image = load();
        if (!image?.width || !image.height || image.indices?.length !== image.width * image.height) throw new Error('최종 엔딩 그림 크기 오류');
        this.#image = image; this.#armed = false; this.#active = true; this.#shown = true;
        return true;
    }

    // 모든 누름/뗌을 전달한다. 표시 중의 새 누름(이미 눌려 있지 않던 입력)만 엔딩을 끝내고 true 이다. Alt/Ctrl 조합(modified)은 끝내지 않는다. (2026-12-18 WB04-E2797)
    input(key, pressed, modified = false) {
        if (!FINAL_ENDING_KEYS.includes(key)) return false;
        const fresh = pressed && !this.#down.has(key);
        if (pressed) this.#down.add(key); else this.#down.delete(key);
        if (!this.#active || !fresh || modified) return false;
        this.#active = false; this.#image = null;
        return true;
    }

    // 창 포커스를 잃으면 뗌이 오지 않으므로 눌림 추적만 비운다. 무장/표시 상태는 유지한다. (2026-12-18 WB04-E2797)
    releaseAll() { this.#down.clear(); }

    // 그림 전체를 가로·세로 각각 최근접으로 늘려 width×height 색 번호 배열 target 에 채운다(4:3 은 원래 비율, 와이드는 여백·잘라내기 없이 늘림). (2026-12-18 WB04-E2797)
    fit(width, height, target) {
        const image = this.#image;
        if (!this.#active || !image || width < 1 || height < 1 || target?.length < width * height) throw new Error('최종 엔딩 표시 수명/화면 크기 오류');
        // 열 대응은 한 번만 계산해 모든 행에서 재사용한다.
        const columns = Int32Array.from({ length: width }, (_, x) => Math.floor((x * image.width) / width));
        // 화면의 모든 행을 원본 행에 대응시켜 마지막 행까지 채운다.
        for (let y = 0; y < height; y += 1) {
            const source = Math.floor((y * image.height) / height) * image.width;
            // 한 행의 색 번호를 열 대응으로 옮긴다.
            for (let x = 0; x < width; x += 1) target[y * width + x] = image.indices[source + columns[x]];
        }
        return target;
    }

    // 미션 교체·재시작·앱 종료 때 그림·무장·눌림 추적을 모두 반납한다. (2026-12-18 WB04-E2797)
    reset() { this.#image = null; this.#armed = false; this.#active = false; this.#shown = false; this.#down.clear(); }
}
