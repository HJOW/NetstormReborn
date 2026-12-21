// Windows 시험이 직접 띄운 프로세스의 실제 창만 조회/배치/정상 닫기한다. WM_CLOSE 외 강제 종료는 하지 않는다.
import {spawn,ChildProcess} from 'node:child_process';

// stdin JSON은 데이터로만 해석한다. PID·시작 시각·실행 경로가 같은 창에만 이동 또는 CloseMainWindow를 보낸다.
const SCRIPT=String.raw`
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$request=[Console]::In.ReadToEnd() | ConvertFrom-Json
try { $target=[Diagnostics.Process]::GetProcessById([int]$request.pid) } catch [ArgumentException] { @{running=$false} | ConvertTo-Json -Compress; exit 0 }
$target.Refresh()
$started=$target.StartTime.ToUniversalTime().Ticks.ToString()
$executable=$target.MainModule.FileName
if ($request.command -ne 'inspect') {
    if ($started -ne $request.started -or -not [string]::Equals($executable,$request.executable,[StringComparison]::OrdinalIgnoreCase)) { throw 'TEST_PROCESS_IDENTITY_CHANGED: 시험 프로세스 정체성 변경으로 창 조작을 거부합니다.' }
    if ($request.command -eq 'close') { $accepted=$target.CloseMainWindow() }
    elseif ($request.command -eq 'position') {
        if ($request.left -lt -32768 -or $request.left -gt 32767 -or $request.top -lt -32768 -or $request.top -gt 32767 -or $target.MainWindowHandle -eq [IntPtr]::Zero) { throw '실제 시험 창 위치/핸들 범위 오류' }
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
// 같은 소유 시험 창의 크기/쌓임 순서를 보존하고 OS 위치만 변경한다.
public static class NetstormTestPosition {
    // 현재 창 핸들에 SWP_NOSIZE/NOZORDER/NOACTIVATE를 전달한다.
    [DllImport("user32.dll", SetLastError=true)] public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
}
'@
        $accepted=[NetstormTestPosition]::SetWindowPos($target.MainWindowHandle,[IntPtr]::Zero,[int]$request.left,[int]$request.top,0,0,0x15)
        if (-not $accepted) { throw '실제 시험 창 OS 이동 실패' }
    } else { throw '허용하지 않은 시험 창 명령' }
}
$result=@{running=-not $target.HasExited;pid=$target.Id;started=$started;executable=$executable;handle=$target.MainWindowHandle.ToInt64().ToString();title=$target.MainWindowTitle;responding=$target.Responding;accepted=$accepted}
if ($request.command -eq 'position') { $result.left=$request.left; $result.top=$request.top }
$result | ConvertTo-Json -Compress
`;

// 사용: readNativeTestWindow(직접 spawn한 child). 조회에도 유한 기한을 둔다.
function request(child,command,identity,position={}) {
    if(process.platform!=='win32')throw new Error('Windows 전용 실제 창 검사입니다.');
    if(!(child instanceof ChildProcess)||!Number.isSafeInteger(child.pid)||child.pid<=0||child.exitCode!==null||child.signalCode!==null||child.killed)throw new Error('아직 실행 중인 자기 시험 ChildProcess가 필요합니다.');
    if(command!=='inspect'&&(!identity||identity.pid!==child.pid||!/^\d{15,20}$/u.test(identity.started)||typeof identity.executable!=='string'||!identity.executable))throw new Error('시험 창의 실제 시작 시각/경로 정체성 누락');
    if(command==='position'&&[position.left,position.top].some(value=>!Number.isInteger(value)||value< -32768||value>32767))throw new Error('시험 창의 정수 위치 범위 오류');
    return new Promise((resolve,reject)=>{const helper=spawn('powershell.exe',['-NoProfile','-NonInteractive','-WindowStyle','Hidden','-Command',SCRIPT],{windowsHide:true,stdio:['pipe','pipe','pipe']}),timer=setTimeout(()=>{helper.kill();reject(new Error('시험 창 조회/닫기 기한 초과'));},10000);let output='',errors=''; // 이 함수가 만든 숨김 helper만 기한에 반납한다.
        helper.stdout.setEncoding('utf8');helper.stderr.setEncoding('utf8');helper.stdout.on('data',(text)=>{output+=text;});helper.stderr.on('data',(text)=>{errors+=text;});helper.once('error',(error)=>{clearTimeout(timer);reject(error);});helper.once('exit',(code)=>{clearTimeout(timer);try{if(code!==0)throw new Error(errors.trim()||'시험 창 장치 실패:'+code);resolve(JSON.parse(output));}catch(error){reject(error);}});helper.stdin.on('error',(error)=>{clearTimeout(timer);reject(error);});helper.stdin.end(JSON.stringify({pid:child.pid,command,started:identity?.started,executable:identity?.executable,...position}));
    });
}

// 실제 창 핸들/시작 시각/경로를 읽는다. 읽기 때문에 게임 상태를 바꾸지 않는다.
export function readNativeTestWindow(child) { return request(child,'inspect'); }
// 이미 관측한 같은 프로세스의 정상 창 닫기만 요청한다. 응답 bool은 실제 OS 결과다.
export function closeNativeTestWindow(child,identity) { return request(child,'close',identity); }
// 같은 PID/시작 시각/경로의 시험 창만 이동한다. 크기·표시 옵션·게임 상태는 수정하지 않는다.
export function positionNativeTestWindow(child,identity,left,top) { return request(child,'position',identity,{left,top}); }
