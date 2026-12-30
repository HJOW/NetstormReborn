// 알려진 폴더 리디렉션과 fallback/명시 재정의 순서를 설치 폴더 생성 없이 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
// 저장된 게임 폴더 조회와 사용자 데이터 루트 결정 함수이다.
const { readKnownSavedGames, resolveUserDataRoot } = createRequire(import.meta.url)('../main/user-data-root.js');

test('Windows 재정의·알려진 폴더·프로필·LocalAppData 순서를 보존한다', () => {
    const env = { USERPROFILE: 'C:\\Users\\Player', LOCALAPPDATA: 'C:\\Users\\Player\\AppData\\Local' };
    let calls = 0;
    const readSavedGames = () => { calls += 1; return 'D:\\이동한 저장\\Saved Games'; };
    assert.equal(resolveUserDataRoot({ platform: 'win32', env: { ...env, NETSTORM_USER_DATA: 'E:\\독립 검사' }, readSavedGames }), 'E:\\독립 검사');
    assert.equal(calls, 0);
    assert.equal(resolveUserDataRoot({ platform: 'win32', env, readSavedGames }), 'D:\\이동한 저장\\Saved Games\\Netstorm');
    assert.equal(calls, 1);
    assert.equal(resolveUserDataRoot({ platform: 'win32', env, readSavedGames: () => '' }), 'C:\\Users\\Player\\Saved Games\\Netstorm');
    assert.equal(resolveUserDataRoot({ platform: 'win32', env: { LOCALAPPDATA: env.LOCALAPPDATA }, readSavedGames: () => { throw new Error('known folder'); } }), 'C:\\Users\\Player\\AppData\\Local\\Netstorm');
    assert.throws(() => resolveUserDataRoot({ platform: 'win32', env: {}, readSavedGames: () => '' }), /결정할 수 없습니다/);
});

test('상대 재정의와 다른 OS 홈을 절대 사용자 루트로 해석한다', () => {
    assert.equal(resolveUserDataRoot({ platform: 'win32', env: { NETSTORM_USER_DATA: 'isolated' }, cwd: 'C:\\Tests' }), 'C:\\Tests\\isolated');
    assert.equal(resolveUserDataRoot({ platform: 'linux', env: {}, homedir: '/home/player' }), '/home/player/.netstorm');
    assert.equal(resolveUserDataRoot({ platform: 'darwin', env: {}, homedir: '/Users/player' }), '/Users/player/.netstorm');
    assert.equal(resolveUserDataRoot({ platform: 'linux', env: { NETSTORM_USER_DATA: './isolated' }, cwd: '/tests', homedir: '/home/player' }), '/tests/isolated');
    assert.throws(() => resolveUserDataRoot({ env: { NETSTORM_USER_DATA: 'bad\0path' } }), TypeError);
});

test('Windows 조회는 UTF-8·숨김·제한시간·고정 명령을 사용한다', () => {
    const value = readKnownSavedGames({ env: { SystemRoot: 'D:\\Windows' }, execute: (exe, args, options) => {
        assert.equal(exe, 'D:\\Windows\\System32\\WindowsPowerShell\\v1.0\\powershell.exe');
        assert.deepEqual(args.slice(0, 3), ['-NoProfile', '-NonInteractive', '-Command']);
        assert.ok(args[3].includes("NameSpace('shell:SavedGames')"));
        assert.ok(args[3].includes('{4C5C32FF-BB9D-43b0-B5B4-2D72E54EAAA4}'));
        assert.ok(args[3].includes('ExpandEnvironmentVariables'));
        assert.equal(options.windowsHide, true); assert.equal(options.encoding, 'utf8'); assert.equal(options.timeout, 10000);
        return 'C:\\Users\\한글\\Saved Games\r\n';
    } });
    assert.equal(value, 'C:\\Users\\한글\\Saved Games');
});
