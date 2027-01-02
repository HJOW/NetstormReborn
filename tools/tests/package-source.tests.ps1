# 소스 배포의 포함/제외 계약과 대상 보호를 작은 가상 저장소에서 검사한다. 게임/GUI는 실행하지 않는다.
# 사용법: powershell -NoProfile -ExecutionPolicy Bypass -File tools/tests/package-source.tests.ps1
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop' # 실패한 단언이나 파일 접근 오류는 즉시 검사를 중단한다.
$RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot) # 실제 배포 도구를 읽을 저장소 루트다.
$TestRoot = Join-Path ([IO.Path]::GetTempPath()) ('Netstorm-source-tests-' + [Guid]::NewGuid().ToString('N')) # 이번 검사 전용 임시 디렉토리다.
$FixtureRoot = Join-Path $TestRoot '원천 ! & (한글) [자료]' # 셸 메타문자와 한국어를 포함한 가상 저장소다.
$ExportRoot = Join-Path $TestRoot '배포 ! & (한글) [자료]' # 실제 bat로 복사할 비어 있는 대상이다.
$Utf8 = New-Object Text.UTF8Encoding($false) # 가상 텍스트 파일을 쓸 UTF-8 인코딩이다.
$Checks = 0 # 통과한 계약 단언 수다.

# 참이어야 하는 계약을 검사하고 통과 수를 센다.
function Assert-True {
    param([bool] $Condition, [string] $Message) # 검사 결과와 실패했을 때 출력할 한국어 설명이다.
    if (-not $Condition) { throw $Message }
    $script:Checks++
}

# 가상 저장소에 최소한의 소스/데이터를 만든다. 실제 보호 원본은 읽거나 수정하지 않는다.
function Write-Fixture {
    param([string] $Relative, [string] $Content = '검사용 소스 또는 에셋') # 만들 상대 경로와 파일 내용이다.
    $path = Join-Path $FixtureRoot $Relative # 원천 fixture 내부의 파일 위치다.
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
    [IO.File]::WriteAllText($path, $Content, $Utf8)
}

# 새 창 없이 bat/Windows PowerShell을 실행하고 출력과 종료 코드를 회수한다.
function Invoke-Distribution {
    param(
        [string] $Root = $FixtureRoot, # 재배포 검사는 생성된 배포본 자체를 원천으로 쓴다.
        [string] $Target = '', # 비어 있으면 인자 없는 입력 모드를 실행한다.
        [string] $InputText = '', # Read-Host로 전달할 입력이다.
        [switch] $Batch, # 실제 bat 진입점까지 포함해 검사한다.
        [switch] $Preview # 파일을 생성하지 않는 계획 확인 모드다.
    )
    $start = New-Object Diagnostics.ProcessStartInfo # 셸 보간 없이 인자를 전달하는 자식 프로세스 설정이다.
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.RedirectStandardInput = $true
    $arguments = if ($Preview) { '-DryRun' } elseif ($Target) { '"' + $Target + '"' } else { '' } # 대상 인자는 하나의 경로로 묶는다.
    if ($Batch) {
        $start.FileName = Join-Path $env:SystemRoot 'System32/cmd.exe'
        $start.Arguments = '/d /c ""' + (Join-Path $Root 'package-source.bat') + '" ' + $arguments + '"'
    } else {
        $start.FileName = Join-Path $env:SystemRoot 'System32/WindowsPowerShell/v1.0/powershell.exe'
        $start.Arguments = '-NoLogo -NoProfile -ExecutionPolicy Bypass -File "' + (Join-Path $Root 'tools/package-source.ps1') + '" ' + $arguments
    }
    $process = New-Object Diagnostics.Process # 이 함수가 소유하며 종료 시 자원을 반납할 프로세스다.
    $process.StartInfo = $start
    try {
        [void]$process.Start()
        $stdout = $process.StandardOutput.ReadToEndAsync() # 두 출력 파이프를 함께 비워 교착을 막는다.
        $stderr = $process.StandardError.ReadToEndAsync() # 오류 메시지를 단언 실패에 첨부할 비동기 읽기다.
        $inputBytes = $Utf8.GetBytes($InputText + [Environment]::NewLine) # Windows의 ANSI 기본 StreamWriter 대신 UTF-8 바이트로 입력한다.
        $process.StandardInput.BaseStream.Write($inputBytes, 0, $inputBytes.Length)
        $process.StandardInput.BaseStream.Flush()
        $process.StandardInput.Close()
        if (-not $process.WaitForExit(30000)) { $process.Kill(); throw '배포 검사 제한 시간 30초를 넘었습니다.' }
        return [pscustomobject]@{ Code = $process.ExitCode; Output = $stdout.Result + $stderr.Result }
    } finally { $process.Dispose() }
}

try {
    [void][IO.Directory]::CreateDirectory($FixtureRoot)
    # 제품별 필수 입력과 소스·문서·잠금 파일을 실제 이름/경로로 준비한다.
    foreach ($path in @(
        'AGENTS.md', 'README.md', 'PREPARE.ps1', 'PREPARE.sh',
        'cpppj/CMakeLists.txt', 'cpppj/build-cpppj.ps1', 'cpppj/cmake-tools.ps1', 'cpppj/src/app/Loading-147.bmp',
        'dotnetpj/Netstorm.sln', 'dotnetpj/build-smacker.ps1', 'dotnetpj/find-cmake.ps1', 'analyzeManager/AnalyzeManager.csproj',
        'webpj/package.json', 'webpj/package-lock.json', 'elecpj/package.json', 'elecpj/package-lock.json',
        'assets/Netstorm.ico', 'assets/game-data/netstorm.tarc', 'assets/game-data/d/_shapes.shp',
        'assets/keep-your-island/stages.json', 'assets/keep-your-island/endless.json', 'assets/keep-your-island/english/KeepIsland.english',
        'assets/game-data/d/GIFCLOUD.COL', 'fonts/Galmuri11Bitmap-Regular-2.40.4.ttf',
        'fonts/Galmuri11Bitmap-Bold-2.40.4.ttf', 'fonts/Galmuri11-LICENSE.txt',
        'cpppj/third_party/libsmacker/smacker.c', 'cpppj/third_party/quickjs-ng/quickjs.c',
        'cpppj/third_party/fsr1/ffx_fsr1.h', 'webpj/www/data/manifest.json'
    )) { Write-Fixture $path }
    # 실제 도구와 문서는 fixture에서도 같은 바이트로 실행한다.
    foreach ($path in @('package-source.bat', 'tools/package-source.ps1', 'docs/source-distribution.md')) {
        Write-Fixture $path
        [IO.File]::Copy((Join-Path $RepoRoot $path), (Join-Path $FixtureRoot $path), $true)
    }
    $included = @(
        'cpppj/src/example.cpp', 'dotnetpj/src/example.cs', 'webpj/www/core/example.js',
        'elecpj/main/example.js', 'analyzeManager/own-tool.cs', 'tools/untracked.py',
        'elecpj/tools/build-replay-reader-oracle/oracle.cpp', 'extracted/refined/originals/decompiled.c', 'extracted/temporary-tools/Export.java',
        'docs/분석.md', 'originalPatches/README.md', 'assets/game-data/d/menu.gif',
        'assets/game-data/cursors/cursor.bin', 'webpj/www/data/d/menu.bmp', 'elecpj/app/icon.png',
        'elecpj/tests/fixtures/record.bin', 'dotnetpj/tests/fixtures/state.dat', '.github/workflows/build.yml'
    ) # 경로/확장자를 과하게 제외하여 잃어서는 안 되는 파일들이다.
    # 배포판에 들어가야 할 시험용 파일을 만든다.
    foreach ($path in $included) { Write-Fixture $path }
    $excluded = @(
        'originals/Netstorm.exe', 'originalCD/install.dat', 'originalPatches/patch.exe',
        'screenShots/capture.txt', 'playingVideos/play.mp4', 'docs/evidence/shot.png',
        'webpj/tests/fixtures/capture.png', 'tools/probe.exe', 'tools/disguised.bin', 'tools/elf-without-extension',
        'cpppj/build/Release/game.cpp', 'cpppj/custom-build/cache-output.cpp', 'dotnetpj/src/bin/binary.dat',
        'analyzeManager/obj/generated.cs', 'elecpj/out/game.dat', 'webpj/www/dist/netstorm.bundle.js',
        'elecpj/app/dist/root-host.cjs', 'webpj/node_modules/dependency/index.js',
        'tools/__pycache__/cache.pyc', 'cpppj/Release/probe.exe', 'tools/probe.so.1',
        'bundle.zip', 'debug.pdb', 'tools/trace.log', '.git/config'
    ) # 原本·캡처·생성물·의존성의 혼입을 검출할 금지 파일들이다.
    # 배포판에서 빠져야 할 시험용 파일을 만든다.
    foreach ($path in $excluded) { Write-Fixture $path }
    Write-Fixture 'cpppj/custom-build/CMakeCache.txt'
    [IO.File]::WriteAllBytes((Join-Path $FixtureRoot 'tools/disguised.bin'), [byte[]]@(0x4d, 0x5a, 0, 0))
    [IO.File]::WriteAllBytes((Join-Path $FixtureRoot 'tools/elf-without-extension'), [byte[]]@(0x7f, 0x45, 0x4c, 0x46))
    Write-Fixture 'cpppj/assets/MOVIE/englishintro2x.smk' 'SMK2 영어 영상 에셋'
    Write-Fixture 'cpppj/assets/MOVIE/germanintro2x.smk' 'SMK2 독일어 영상 에셋'
    Write-Fixture 'originalCD/MOVIE/englishintro2x.smk' '배포에 들어가면 안 되는 CD 자료'

    $result = Invoke-Distribution -Preview # 계획 확인만으로 파일을 만들지 않는지 검사한다.
    Assert-True ($result.Code -eq 0) ('미리 보기 실패: ' + $result.Output)
    Assert-True (-not (Test-Path -LiteralPath $ExportRoot)) '미리 보기에서 대상이 생성됐습니다.'
    $result = Invoke-Distribution -Batch -InputText ('"' + $ExportRoot + '"') # 실제 배치의 무인자 경로 입력도 검사한다.
    Assert-True ($result.Code -eq 0) ('실제 bat 복사 실패: ' + $result.Output)
    # 들어가야 할 파일이 배포판에 모두 있는지 확인한다.
    foreach ($path in $included) { Assert-True (Test-Path -LiteralPath (Join-Path $ExportRoot $path)) ('필수 포함 누락: ' + $path + [Environment]::NewLine + $result.Output) }
    # 빠져야 할 파일이 배포판에 없는지 확인한다.
    foreach ($path in $excluded) { Assert-True (-not (Test-Path -LiteralPath (Join-Path $ExportRoot $path))) ('금지 파일 혼입: ' + $path) }
    $manifest = Get-Content -LiteralPath (Join-Path $ExportRoot 'SOURCE_DISTRIBUTION.json') -Raw -Encoding UTF8 | ConvertFrom-Json # 완료 장부의 모든 사본을 검증한다.
    # 장부에 적힌 해시가 실제 사본과 같은지 확인한다.
    foreach ($entry in $manifest.files) {
        Assert-True ((Get-FileHash -LiteralPath (Join-Path $ExportRoot $entry.path) -Algorithm SHA256).Hash -eq $entry.sha256) ('장부 해시 불일치: ' + $entry.path)
    }
    Assert-True (@($manifest.files | Where-Object { $_.source -eq 'cpppj/assets/MOVIE/englishintro2x.smk' -and $_.path -eq 'cpppj/assets/MOVIE/englishintro2x.smk' }).Count -eq 1) '필수 인트로 이관 출처가 잘못됐습니다.'
    Assert-True (@($manifest.files | Where-Object { $_.source -like 'originalCD/*' }).Count -eq 0) 'CD 원본 자료가 배포에 들어갔습니다.'
    $result = Invoke-Distribution -Root $ExportRoot -Target (Join-Path $TestRoot '재배포') # Git/CD 원천 없이 배포본에서 재배포할 수 있어야 한다.
    Assert-True ($result.Code -eq 0) ('원본 없는 재배포 실패: ' + $result.Output)
    $result = Invoke-Distribution -Target $ExportRoot # 기존 파일은 덮어쓰지 않는다.
    Assert-True ($result.Code -eq 1) '비어 있지 않은 대상이 허용됐습니다.'
    $result = Invoke-Distribution -Target (Join-Path $FixtureRoot 'output') # 저장소 안에 재귀 사본을 만들 수 없어야 한다.
    Assert-True ($result.Code -eq 1) '원천 내부 출력이 허용됐습니다.'
    $result = Invoke-Distribution -Target $TestRoot # 원천의 상위도 대상이 될 수 없다.
    Assert-True ($result.Code -eq 1) '원천 상위 출력이 허용됐습니다.'
    $result = Invoke-Distribution -Target ([IO.Path]::GetPathRoot($ExportRoot)) # 드라이브 루트도 출력 대상으로 사용하지 않는다.
    Assert-True ($result.Code -eq 1) '드라이브 루트 출력이 허용됐습니다.'
    $linkTarget = Join-Path $TestRoot '링크 밖 자료' # 링크 탐색 시 유출되지 않아야 하는 별도 디렉토리다.
    [void][IO.Directory]::CreateDirectory($linkTarget)
    [IO.File]::WriteAllText((Join-Path $linkTarget 'must-not-copy.txt'), '외부 자료', $Utf8)
    $junction = Join-Path $FixtureRoot 'linked-sources' # 원천의 junction은 복사하지 않아야 한다.
    [void](New-Item -ItemType Junction -Path $junction -Target $linkTarget)
    $linkExport = Join-Path $TestRoot '링크 제외 배포' # 링크가 빠진 결과를 확인할 대상이다.
    try {
        $result = Invoke-Distribution -Target $linkExport
        Assert-True ($result.Code -eq 0) ('junction 제외 배포 실패: ' + $result.Output)
        Assert-True (-not (Test-Path -LiteralPath (Join-Path $linkExport 'linked-sources'))) '원천 junction을 따라 자료를 복사했습니다.'
        $result = Invoke-Distribution -Target $junction
        Assert-True ($result.Code -eq 1) 'junction을 경유한 출력 대상이 허용됐습니다.'
    } finally {
        # 링크 자체만 삭제한다. 재귀 삭제 전에 원천의 junction을 반드시 제거한다.
        [IO.Directory]::Delete($junction)
    }
    $result = Invoke-Distribution -Batch # 빈 줄은 정상 취소다.
    Assert-True ($result.Code -eq 0) ('빈 입력 취소 실패: ' + $result.Output)
    # 입력 누락은 복사를 시작하기 전에 발견해야 한다.
    Remove-Item -LiteralPath (Join-Path $FixtureRoot 'cpppj/assets/MOVIE/germanintro2x.smk')
    $missingTarget = Join-Path $TestRoot '입력 누락 대상' # 오류로 생성되지 않아야 하는 출력 위치다.
    $result = Invoke-Distribution -Target $missingTarget
    Assert-True ($result.Code -eq 1 -and -not (Test-Path -LiteralPath $missingTarget)) '필수 인트로 누락 시 대상이 생성됐습니다.'
    Write-Host ('소스 배포 집중 검사 통과: {0}개 단언' -f $Checks)
} finally {
    # 이번 실행에서 만든 전용 임시 루트인지 절대 경로/이름을 재확인한 뒤 그 폴더만 정리한다.
    $resolvedTestRoot = [IO.Path]::GetFullPath($TestRoot) # 재귀 삭제 범위를 확인할 정규화 경로다.
    if ((Split-Path -Parent $resolvedTestRoot) -eq ([IO.Path]::GetTempPath().TrimEnd('\')) -and
        (Split-Path -Leaf $resolvedTestRoot) -like 'Netstorm-source-tests-*' -and
        (Test-Path -LiteralPath $resolvedTestRoot)) {
        Remove-Item -LiteralPath $resolvedTestRoot -Recurse -Force
    }
}
