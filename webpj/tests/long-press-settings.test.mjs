// 길게 누르기 설정의 저장·옛 백업 이행·초기화를 실제 Settings 저장 계약으로 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Settings, SETTINGS_STORAGE_KEY, SETTINGS_VERSION, normalizeSetting } from '../www/platform/settings.js';
import { Progress } from '../www/platform/progress.js';
import { parseSettingsTransfer, serializeSettingsTransfer, storeSettingsTransfer } from '../www/platform/settings-transfer.js';
import { resetGameStorage } from '../www/platform/reset-storage.js';

// 쓰기 횟수와 저장 원문을 함께 관찰하는 로컬 저장소 대역이다.
function storageFor(values = null) {
    const data = new Map(values === null ? [] : [[SETTINGS_STORAGE_KEY, JSON.stringify({ version: SETTINGS_VERSION, values })]]); // 시작 시점에 존재하던 저장값이다.
    return { data, writes: 0, getItem: key => data.get(key) ?? null, removeItem: key => data.delete(key), setItem(key, text) { this.writes++; data.set(key, text); } };
}

// 첫 방문·옛 저장·손상 값을 실제 생성자에 넣어 기본값과 무쓰기를 확인한다.
test('길게 누르기: 누락·손상 설정은 켜짐/1500이며 시작만으로 저장하지 않는다', () => {
    for (const values of [null, {}, { longPressRightClick: '0bad', longPressRightClickMs: 1250 }]) { // 부재·옛 저장·손상을 같은 진입 경로로 읽는다.
        const storage = storageFor(values), settings = new Settings({ storage }); // 실제 저장 해석과 기본값 소유자다.
        assert.equal(settings.get('longPressRightClick'), 1);
        assert.equal(settings.get('longPressRightClickMs'), 1500);
        assert.equal(storage.writes, 0);
    }
});

// Config에서 허용하지 않는 문자열/숫자와 정수 경계를 독립 입력으로 검사한다.
test('길게 누르기: CPP 부호 없는 정수 문법과 32비트 경계를 보존한다', () => {
    for (const value of ['', ' 0', '0 ', '+0', '-0', '0bad', '1.0', '2147483648', 2147483648, -1, null, true, NaN, Infinity]) { // 앞부분만 숫자인 문자열·부호·넘침을 거부한다.
        assert.equal(normalizeSetting('longPressRightClick', value), null, String(value));
        assert.equal(normalizeSetting('longPressRightClickMs', value), null, String(value));
    }
    assert.equal(normalizeSetting('longPressRightClick', '000'), 0);
    assert.equal(normalizeSetting('longPressRightClick', 2147483647), 1);
    assert.equal(normalizeSetting('longPressRightClick', '2'), 1);
    assert.equal(normalizeSetting('longPressRightClickMs', '01500'), 1500);
});

// 모든 시간 선택을 저장 후 재방문하고 무효 입력의 기존 값 보존을 확인한다.
test('길게 누르기: 다섯 시간 선택과 꺼짐은 재방문에 유지되고 무효 변경은 저장하지 않는다', () => {
    const storage = storageFor(), settings = new Settings({ storage }); // 재방문 전후에 공유하는 저장소다.
    settings.set('longPressRightClick', 0);
    for (const milliseconds of [1000, 1500, 2000, 2500, 3000]) { // 허용된 모든 선택을 실제 저장·재생성으로 왕복한다.
        settings.set('longPressRightClickMs', milliseconds);
        const reopened = new Settings({ storage }); // 새 페이지에서 읽는 설정 객체다.
        assert.equal(reopened.get('longPressRightClick'), 0);
        assert.equal(reopened.get('longPressRightClickMs'), milliseconds);
    }
    const before = storage.writes; // 무효 입력이 기존 값과 원문을 보존하는지 확인한다.
    for (const value of [999, 1001, 1250, 3001, '1500bad']) assert.equal(settings.set('longPressRightClickMs', value), false); // 선택지 밖은 저장하지 않는다.
    assert.equal(storage.writes, before);
    assert.equal(settings.get('longPressRightClickMs'), 3000);
});

// 실제 JSON 복사·불러오기에서 신규 키 왕복과 옛 백업의 기본값 이행을 확인한다.
test('길게 누르기: JSON 복사/불러오기와 옛 백업 기본값을 지원한다', () => {
    const source = new Settings(), storage = storageFor(); // 내보낼 설정과 가져올 저장소다.
    source.set('longPressRightClick', 0); source.set('longPressRightClickMs', 2500);
    const backup = parseSettingsTransfer(serializeSettingsTransfer(source, new Progress())); // 실제 사용자가 복사하는 JSON이다.
    storeSettingsTransfer(storage, backup);
    assert.equal(new Settings({ storage }).get('longPressRightClickMs'), 2500);
    assert.equal(new Settings({ storage }).get('longPressRightClick'), 0);
    delete backup.settings.longPressRightClick; delete backup.settings.longPressRightClickMs;
    storeSettingsTransfer(storage, parseSettingsTransfer(JSON.stringify(backup)));
    assert.equal(new Settings({ storage }).get('longPressRightClick'), 1);
    assert.equal(new Settings({ storage }).get('longPressRightClickMs'), 1500);
});

// 변경된 값을 초기화한 뒤 저장소 부재와 새 Settings의 기본값을 함께 확인한다.
test('길게 누르기: Reset All 뒤 새 설정은 켜짐/1500이다', () => {
    const storage = storageFor(), settings = new Settings({ storage }); // 실제 초기화할 변경 설정이다.
    settings.set('longPressRightClick', 0); settings.set('longPressRightClickMs', 3000);
    resetGameStorage(storage);
    assert.equal(storage.getItem(SETTINGS_STORAGE_KEY), null);
    const reopened = new Settings({ storage }); // 초기화 뒤 재방문한 새 설정이다.
    assert.equal(reopened.get('longPressRightClick'), 1);
    assert.equal(reopened.get('longPressRightClickMs'), 1500);
});
