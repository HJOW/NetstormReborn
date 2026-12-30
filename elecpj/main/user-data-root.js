// 사용자 루트의 OS 조회를 게임/설치 경로에서 분리한다. Windows는 cpppj UserDataRoot의 후보 순서를 따른다.
// 사용: resolveUserDataRoot(). 알려진 폴더 조회와 환경은 검사에서 주입할 수 있으며 이 모듈은 디렉터리를 만들지 않는다.
'use strict';

// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 홈 디렉터리 등 운영체제 정보를 읽는 모듈이다.
const os = require('node:os');
// 사용자 폴더 위치를 OS에 물을 때 쓰는 동기 프로세스 실행 함수이다.
const { execFileSync } = require('node:child_process');

// Windows 표준 Shell Known Folder를 조회하는 고정 프로그램이다. 사용자 문자열/경로를 코드에 삽입하지 않는다.
const SAVED_GAMES_QUERY = [
    '[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)',
    "$saved = ''",
    '$app = $null',
    '$folder = $null',
    'try {',
    '    $app = New-Object -ComObject Shell.Application',
    "    $folder = $app.NameSpace('shell:SavedGames')",
    '    if ($null -ne $folder) { $saved = $folder.Self.Path }',
    '} catch {',
    '    # Shell namespace 조회 실패는 같은 알려진 폴더의 등록 위치로 진행한다.',
    '} finally {',
    '    if ($null -ne $folder) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($folder) }',
    '    if ($null -ne $app) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($app) }',
    '}',
    // 이동한 폴더가 아직 생성되지 않아 Shell namespace가 비어도 사용자 Known Folder 등록 위치를 보존한다.
    'if (-not $saved) {',
    "    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\User Shell Folders')",
    '    if ($null -ne $key) {',
    "        try { $saved = [Environment]::ExpandEnvironmentVariables([string]$key.GetValue('{4C5C32FF-BB9D-43b0-B5B4-2D72E54EAAA4}', '', [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)) } finally { $key.Dispose() }",
    '    }',
    '}',
    '[Console]::Write($saved)',
].join('\n');

// Native FFI/추가 실행 파일 없이 Windows 기본 Shell의 Saved Games를 읽는다. PowerShell 창은 숨기며 프로필/대화 입력은 사용하지 않는다.
function readKnownSavedGames({ env = process.env, execute = execFileSync } = {}) {
    const executable = path.win32.join(env.SystemRoot || 'C:\\Windows', 'System32', 'WindowsPowerShell', 'v1.0', 'powershell.exe');
    return execute(executable, ['-NoProfile', '-NonInteractive', '-Command', SAVED_GAMES_QUERY], { encoding: 'utf8', windowsHide: true, timeout: 10000, stdio: ['ignore', 'pipe', 'pipe'] }).trim();
}

// 환경 변수의 없음/빈 문자열과 잘못된 값/NUL을 구분한다. OS 환경의 정상 문자열은 손실 없이 사용한다.
function environmentText(env, name) {
    const value = env[name];
    if (value === undefined || value === '') return '';
    if (typeof value !== 'string' || value.includes('\0')) throw new TypeError('사용자 경로 환경 값이 올바르지 않습니다: ' + name);
    return value;
}

// 명시 재정의 → Windows 알려진 폴더 → USERPROFILE → LOCALAPPDATA 순서다. Linux/macOS는 홈/.netstorm이다.
// cwd는 상대 재정의를 절대 경로로 만드는 기준이며 기본은 현재 작업 폴더다(같은 cpppj 동작).
function resolveUserDataRoot({ platform = process.platform, env = process.env, homedir = null, cwd = process.cwd(), readSavedGames = () => readKnownSavedGames({ env }) } = {}) {
    const paths = platform === 'win32' ? path.win32 : path.posix;
    const override = environmentText(env, 'NETSTORM_USER_DATA');
    if (override) return paths.resolve(cwd, override);
    if (platform === 'win32') {
        let saved = '';
        try { saved = readSavedGames(); } catch { /* 조회 실패는 cpppj와 같은 다음 사용자 후보로 진행한다. */ }
        if (typeof saved === 'string' && paths.isAbsolute(saved)) return paths.join(saved, 'Netstorm');
        const profile = environmentText(env, 'USERPROFILE');
        if (profile) return paths.resolve(cwd, profile, 'Saved Games', 'Netstorm');
        const local = environmentText(env, 'LOCALAPPDATA');
        if (local) return paths.resolve(cwd, local, 'Netstorm');
        throw new Error('사용자 데이터 폴더(Saved Games\\Netstorm)를 결정할 수 없습니다.');
    }
    const userHome = homedir ?? os.homedir();
    if (!userHome || !paths.isAbsolute(userHome)) throw new Error('사용자 홈 디렉터리를 결정할 수 없습니다.');
    return paths.join(userHome, '.netstorm');
}

module.exports = { readKnownSavedGames, resolveUserDataRoot };
