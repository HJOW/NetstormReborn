# 비정상 종료마다 로그가 남는지 보는 검사다(7차, 2026-12-25 DN 2.463).
# 사용: powershell -File dotnetpj/tools/smoke-crash-log.ps1 -Exe <Netstorm.exe> -Output <새 폴더>
# 게임 창은 띄우지 않는다. 종류마다 새 사용자 폴더에서 일부러 종료시킨 뒤, 자료 없이 끝나는 자체 검사를 한 번 더 실행해 기록을 옮긴다.
param([Parameter(Mandatory)][string]$Exe, [Parameter(Mandatory)][string]$Output)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Path $Output | Out-Null
$Output = (Resolve-Path $Output).Path; $Exe = (Resolve-Path $Exe).Path
$saved = $env:NETSTORM_USER_DATA; $failed = 0
try {
    # 종류마다 로그에 있어야 할 글자다. native·stack·terminate는 .NET이 적는 원인과 호출 사슬까지 본다.
    $kinds = [ordered]@{ throw = 'CrashForTest'; access = 'CrashForTest'; divzero = 'CrashForTest'; abort = '[FATAL] [crash]'; native = 'NativeFill'; stack = 'CauseStackOverflow'; terminate = 'CrashForTest' }
    # 비정상 종료의 종류마다 시험 실행을 띄워 로그가 남는지 확인한다.
    foreach ($kind in $kinds.Keys) {
        $env:NETSTORM_USER_DATA = Join-Path $Output $kind
        # 표준 오류가 없는 탐색기 실행과 같게 셸로 연다.
        $process = Start-Process -FilePath $Exe -ArgumentList '--log-crash-test', $kind -PassThru -WindowStyle Hidden
        if (-not $process.WaitForExit(60000)) { $process.Kill(); throw "$kind 검사가 끝나지 않음" }
        $next = Start-Process -FilePath $Exe -ArgumentList '--quickjs-selftest' -PassThru -WindowStyle Hidden
        if (-not $next.WaitForExit(60000)) { $next.Kill(); throw "$kind 다음 실행이 끝나지 않음" }
        $logs = @(Get-ChildItem (Join-Path $env:NETSTORM_USER_DATA 'logs') -Filter *.log -ErrorAction SilentlyContinue)
        $text = if ($logs.Count) { [IO.File]::ReadAllText($logs[0].FullName) } else { '' }
        $left = @(Get-ChildItem (Join-Path $env:NETSTORM_USER_DATA 'Cache') -Filter 'dotnet-session-*.tmp' -ErrorAction SilentlyContinue).Count
        $ok = $logs.Count -eq 1 -and $left -eq 0 -and $text.Contains($kinds[$kind]) -and $text.Contains('[FATAL]') -and $text.Contains('==== NetStorm')
        if (-not $ok) { $failed++ }
        "{0,-10} {1}  종료 0x{2:x8}  로그 {3}개  남은 임시 {4}개" -f $kind, $(if ($ok) { '통과' } else { '실패' }), $process.ExitCode, $logs.Count, $left
    }
}
finally { $env:NETSTORM_USER_DATA = $saved }
if ($failed) { exit 1 }
