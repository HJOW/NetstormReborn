// Windows의 원문 Root 창 제목 부분 일치를 실제 OS에서 조회한다. 임의 명령이나 창 제어는 제공하지 않는다.
'use strict';
const path = require('node:path'); // Windows 시스템 실행 파일의 고정 경로를 만든다.
const { execFile } = require('node:child_process'); // 렌더러 입력 없이 숨긴 조회 프로세스만 실행한다.

// 원문처럼 모든 최상위 창의 ANSI 제목 최대 255바이트에서 고정 문자열을 찾는다.
const SCRIPT = String.raw`
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
// 원문과 같은 제목 검사만 제공하는 Windows 장치다.
public static class NetstormRootWindowQuery {
    // Windows가 각 최상위 창에 호출하는 열거 함수다.
    private delegate bool EnumProc(IntPtr window, IntPtr parameter);
    // 모든 최상위 창을 열거한다.
    [DllImport("user32.dll", SetLastError=true)] private static extern bool EnumWindows(EnumProc callback, IntPtr parameter);
    // 창의 ANSI 제목을 정해진 버퍼에 읽는다.
    [DllImport("user32.dll", CharSet=CharSet.Ansi, EntryPoint="GetWindowTextA")] private static extern int GetWindowText(IntPtr window, StringBuilder title, int capacity);
    // 고정 부분 문자열을 찾되 첫 일치 뒤에도 전체 열거를 계속한다.
    public static bool Find() {
        bool found = false;
        // 현재 창의 제목만 검사하고 계속 열거한다.
        EnumProc callback = (window, parameter) => { var title = new StringBuilder(256); GetWindowText(window, title, 256); if (title.ToString().Contains("Netstorm Root Server")) found = true; return true; };
        if (!EnumWindows(callback, IntPtr.Zero)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        GC.KeepAlive(callback);
        return found;
    }
}
'@
if ([NetstormRootWindowQuery]::Find()) { [Console]::Write('true') } else { [Console]::Write('false') }
`;

// 사용: await findNativeRootWindow(). 플랫폼·프로세스·출력 오류를 부재로 바꾸지 않는다.
function findNativeRootWindow({ platform = process.platform, systemRoot = process.env.SystemRoot, execute = execFile } = {}) {
    if (platform !== 'win32') return Promise.reject(new Error('Windows Root 창 조회를 지원하지 않는 플랫폼입니다.'));
    if (typeof systemRoot !== 'string' || !path.win32.isAbsolute(systemRoot)) return Promise.reject(new Error('Windows 시스템 경로가 없습니다.'));
    const executable = path.win32.join(systemRoot, 'System32', 'WindowsPowerShell', 'v1.0', 'powershell.exe'); // 검색 경로가 아닌 OS 고정 실행 파일이다.
    const encoded = Buffer.from(SCRIPT, 'utf16le').toString('base64'); // 외부 입력을 받지 않는 고정 스크립트다.
    return new Promise((resolve, reject) => {
        execute(executable, ['-NoLogo', '-NoProfile', '-NonInteractive', '-EncodedCommand', encoded], { encoding: 'utf8', windowsHide: true, timeout: 15000, maxBuffer: 65536 }, (error, stdout) => {
            if (error) { reject(error); return; }
            const result = String(stdout).replace(/^\uFEFF/u, '').trim(); // 인코딩 표식만 제거하고 예상 밖 응답은 거부한다.
            if (result === 'true') resolve(true); else if (result === 'false') resolve(false); else reject(new Error('Root 창 조회 응답 형식이 올바르지 않습니다.'));
        });
    });
}
module.exports = { findNativeRootWindow }; // main 보호 경계에서만 사용한다.
