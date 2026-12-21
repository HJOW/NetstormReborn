// Edit 전용8문구가 공통 번역과 같은 값으로 실제 공개 자산에 들어가는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { XlatTable } from '../../webpj/www/assets/xlat.js';

// 실제 편집 메뉴·테스트 전투·사람 Player 이름이 요구하는 원문 키다.
const KEYS = ['Test Battle', 'Main Menu', 'Save as...', 'Add Island', 'Scenario...', 'Cracked', 'Return to Editing', 'Human Player'];
// 저장소 상대 파일을 UTF-8로 읽어 원문 번역 구분자를 그대로 해석한다.
function table(relative) { return new XlatTable(fs.readFileSync(new URL(relative, import.meta.url), 'utf8').replace(/^\uFEFF/u, '')); }
// 공통 표는 읽기만 하며 표의 존재/값·한글을 모두 확인해 원문 대체를 통과시키지 않는다.
test('Edit 한국어8문구가 공통표와 같고 영어로 대체되지 않는다', () => {
    const common = table('../../assets/lang/korean/xlat.korean'), shared = table('../../webpj/translations/xlat.korean');
    // 각 키의 실제 번역값을 독립 공통표와 대조한다.
    for (const key of KEYS) {
        assert.ok(common.has(key) && shared.has(key), key);
        assert.match(shared.translate(key), /[가-힣]/u, key);
        assert.equal(shared.translate(key), common.translate(key), key);
    }
});

test('Edit 한국어8문구의 공개 자산은 공유 번역 원본과 같다', () => {
    const shared = table('../../webpj/translations/xlat.korean'), published = table('../../webpj/www/data/d/xlat.korean');
    // 공개 번역이 빠졌거나 이전 값이면 실패한다.
    for (const key of KEYS) { assert.ok(published.has(key), key); assert.equal(published.translate(key), shared.translate(key), key); }
});

// 실제 화면에서 추가 발견한 다리 수준 하위 메뉴도 영어로 남기지 않는다.
test('전체 다리 설정의 한국어가 공유·공개 표에 있다', () => {
    for (const file of ['../../webpj/translations/xlat.korean', '../../webpj/www/data/d/xlat.korean']) assert.equal(table(file).translate('Set All Bridge'), '모든 다리 설정'); // 두 배포 입력을 같은 기대값으로 확인한다.
});

