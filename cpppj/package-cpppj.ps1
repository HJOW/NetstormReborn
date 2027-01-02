<#
.SYNOPSIS
    cpppj(C++ 클론) 배포판 압축파일(zip)을 만든다.

.DESCRIPTION
    클론 실행 파일(Netstorm.exe), 재빌드 로컬 서버(R.exe), 두 실행 파일의 Visual C++ 런타임 DLL, 게임 데이터(원본 10.78),
    원본 CD 인트로 SMK(원천이 있을 때), 실행용 배치 파일(Netstorm.bat), 안내문을 하나의 zip 으로 묶는다.
    받은 사람이 압축을 풀고 Netstorm.bat 를 실행하면 별도 설치 없이 클론이 시작되도록 구성한다.
    (2026-10-23 신규. AGENTS.md 의 "배포판 압축파일 생성용 스크립트" 요구사항을 따른다.)

    - 저장 위치(파일명 포함)를 첫 번째 매개변수로 주면 그 위치를 쓴다.
    - 매개변수를 생략하면 실행 중에 입력을 받는다. 빈 값을 입력하면 취소로 보고 종료한다(종료 코드 0).
    - 폴더만 입력하면 그 폴더 안에 기본 파일명으로 만든다. 확장자를 생략하면 .zip 을 붙인다.
    - 기본 실행은 NetstormCpp 대상만 Release 증분 빌드해 모든 CMake 입력을 확인한다(-NoBuild 로 끈다).
    - 게임 데이터는 기본적으로 저장소의 originals 폴더에서 읽기만 한다(없으면 assets\game-data). 원본 파일은 수정하지 않는다.
    - 사용자별 상태 파일(d\options.cfg, d\MyOnlineGame.fort, fullscreenStateFile.dat)은 넣지 않는다. 받은 사람의 첫 실행에서 새로 만들어진다.

.PARAMETER OutputPath
    배포판 압축파일을 저장할 위치(파일명 포함). 생략하면 실행 중에 입력받는다.

.PARAMETER GameSource
    게임 데이터를 가져올 폴더. 기본값은 저장소의 originals 이고, 없으면 assets\game-data 이다.
    netstorm.tarc, d, sound, music 이 들어 있어야 한다. 원본 Netstorm.exe 는 있으면 함께 넣는다.

.PARAMETER ExePath
    묶을 클론 실행 파일. 기본값은 cpppj\build\bin\Release\Netstorm.exe 이다.
    직접 지정하면 빌드와 오래됨 검사를 하지 않는다. 같은 폴더의 새11.01 R.exe도 필요하며 원본 R.exe로 대신하지 않는다.

.PARAMETER MovieSource
    인트로 SMK 원천 폴더다. 생략하면 게임 데이터의 MOVIE, 저장소 cpppj\assets\MOVIE 순으로 찾는다.
    원본은 CD 삽입 때만 읽었지만 배포본은 같은 영상을 game\MOVIE에 넣어 CD 없이 재생한다.

.PARAMETER NoBuild
    실행 파일이 오래됐어도 빌드하지 않고 그대로 묶는다(경고만 표시). 파일이 없으면 오류로 멈춘다.

.PARAMETER NoRuntime
    Visual C++ 런타임 DLL 을 넣지 않는다. 받는 쪽에 런타임이 설치돼 있을 때만 쓴다.

.PARAMETER DryRun
    압축하지 않고 들어갈 항목과 제외 항목, 빌드 필요 여부만 보여 준다.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File cpppj\package-cpppj.ps1 D:\dist\NetstormReborn-cpppj.zip

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File cpppj\package-cpppj.ps1 -DryRun D:\dist
#>
[CmdletBinding()]
param(
    # 배포판 압축파일 저장 위치(파일명 포함)다. 비어 있으면 실행 중에 입력받는다. (2026-10-23 AGENTS.md 요구사항으로 추가)
    [Parameter(Position = 0)]
    [string] $OutputPath,

    # 게임 데이터 원천 폴더다. 비어 있으면 저장소의 originals 를 쓴다. (2026-10-23 다른 위치의 데이터로 묶을 수 있게 추가)
    [string] $GameSource,

    # 묶을 실행 파일 경로다. 비어 있으면 Release 빌드 산출물을 쓴다. (2026-10-23 미리 만든 실행 파일을 쓰게 하려고 추가)
    [string] $ExePath,

    # 원본 CD 영상은 읽기만 하고 배포본의 MOVIE 경로에 넣는다. 명시한 경로가 잘못됐으면 오류로 멈춘다.
    [string] $MovieSource,

    # 켜면 오래된 실행 파일도 다시 빌드하지 않는다. (2026-10-23 긴 빌드를 건너뛰는 용도로 추가)
    [switch] $NoBuild,

    # 켜면 Visual C++ 런타임 DLL 을 동봉하지 않는다. (2026-10-23 런타임이 이미 있는 환경용으로 추가)
    [switch] $NoRuntime,

    # 켜면 압축 없이 계획만 출력한다. (2026-10-23 실행 전 점검용으로 추가)
    [switch] $DryRun
)

# 정의되지 않은 변수 사용을 오류로 잡는다. (2026-10-23 오타로 인한 조용한 실패를 막으려고 추가)
Set-StrictMode -Version 2
# 모든 오류에서 즉시 멈춘다. 불완전한 배포판이 만들어지지 않게 한다. (2026-10-23 신규)
$ErrorActionPreference = 'Stop'

# ----------------------------------------------------------------------------------------------
# 상수
# ----------------------------------------------------------------------------------------------

# 이 스크립트가 있는 cpppj 폴더다. 빌드 폴더와 소스 폴더를 여기서 찾는다. (2026-10-23 신규)
$CppRoot = $PSScriptRoot

# 저장소 최상위 폴더다. originals 와 LICENSE 를 여기서 찾는다. (2026-10-23 신규)
$RepoRoot = Split-Path -Parent $CppRoot

# 런타임 상수 생성·ZIP 검사가 함께 읽는 한국어 글꼴 설정이다. 다음 글꼴 교체는 이 JSON 한 곳에서 한다.
$KoreanFontSettings = Get-Content -LiteralPath (Join-Path $CppRoot 'assets/korean-font.json') -Raw -Encoding UTF8 | ConvertFrom-Json

# 압축파일 안에서 모든 항목을 감싸는 최상위 폴더 이름이다. 풀 때 현재 폴더가 어지러워지지 않게 한다. (2026-10-23 신규)
$PackageRootName = 'NetstormReborn-cpppj'

# 압축파일 최상위의 클론 이름이다. game/Netstorm.exe는 원본 리소스 자료이며 서로 다른 경로다.
$ExeName = 'Netstorm.exe'

# 클론 실행 파일과 같은 폴더에서 빌드된11.01 로컬 서버만 동봉한다. 원본 게임 자료의 R.exe는 사용하지 않는다.
$RootExeName = 'R.exe'

# 압축파일 안의 게임 데이터 폴더 이름이다. 실행 배치 파일이 `--run game` 으로 이 폴더를 가리킨다. (2026-10-23 신규)
$GameFolderName = 'game'

# 기본 실행 파일 위치다. `cmake --build cpppj/build --config Release` 의 산출물 경로이다. (2026-10-23 신규)
$DefaultExePath = Join-Path $CppRoot 'build\bin\Release\Netstorm.exe'

# 폴더만 입력했을 때 쓰는 기본 압축파일 이름이다. 날짜를 붙여 이전 배포판을 덮어쓰지 않게 한다. (2026-10-23 신규)
$DefaultZipName = 'NetstormReborn-cpppj-{0}.zip' -f (Get-Date -Format 'yyyyMMdd')

# 게임 데이터 원천에서 그대로 복사할 파일이다.
# 원본 Netstorm.exe 는 원천에 있을 때만 아이콘·커서·로딩 그림을 읽는 자료로 함께 넣는다. 없으면 제품이 자체 리소스를 쓴다. (2026-12-27 CM-ORIG-4에서 필수에서 뺌)
# netstorm.tarc 는 타입·지도·미션 아카이브이다. (2026-10-23 클라이언트가 읽는 파일을 소스에서 확인해 정함)
$GameFiles = @('netstorm.tarc')
$OptionalGameFiles = @('Netstorm.exe')

# 원본 폴더가 없는 체크아웃에서 쓰는 저장소의 게임 데이터다. 원본과 다른 것은 본문의 줄바꿈과 개발용 TEST02.fort뿐이다.
# 지도·본문·서버 목록은 원본 바이트 그대로인 사본 폴더에 있으면 그쪽을 먼저 넣어, 원본 폴더로 만든 배포판과 같은 바이트가 되게 한다. (2026-12-27 CM-ORIG-4)
$RepositoryGameData = Join-Path $RepoRoot 'assets\game-data'
$OriginalMapCopies = Join-Path $RepoRoot 'assets\original-maps\d'

# 게임 데이터 원천에서 통째로 복사할 폴더다. d 는 셰이프·팔레트·지도·미션·글꼴, sound 는 효과음, music 은 음악이다.
# help/w는 별도이며 실제 인트로 MOVIE는 선택한 영상 원천에서 아래 Get-MovieItems가 추가한다.
$GameDirs = @('d', 'sound', 'music')

# 게임 데이터 폴더 기준으로 제외할 상대 경로다(대소문자 무시, 슬래시 구분).
# 설정과 개인 LAN 요새는 사용자별 상태다. 원천 파일은 보존하고 새 설치에서 각자의 이름/ID를 만들게 한다.
$ExcludedRelativePaths = @('d/options.cfg', 'd/MyOnlineGame.fort')

# 폴더와 상관없이 제외할 파일 이름 패턴이다.
# *.php 는 내려받은 지도 묶음(zip)의 잔재이고, fullscreenStateFile.dat 는 전체화면 시도 표시 파일이며 남아 있으면 창 모드로 강제된다.
# Thumbs.db, desktop.ini 는 탐색기가 만든 파일이다. (2026-10-23 신규)
$ExcludedNamePatterns = @('*.php', 'fullscreenStateFile.dat', 'Thumbs.db', 'desktop.ini')

# 게임 데이터 원천에 반드시 있어야 하는 파일(원천 기준 상대 경로)이다. 하나라도 없으면 불완전한 데이터로 보고 멈춘다. (2026-10-23 신규)
$RequiredGameEntries = @('netstorm.tarc', 'd/setup.cfg', 'd/_shapes.shp', 'd/gifcloud.col')

# 실행 파일이 가져올 수 있는 Visual C++ 런타임 DLL 이름이다.
# 실행 파일 안에서 이름이 발견된 것만 동봉한다. UCRT(api-ms-win-crt-*)는 Windows 10/11 에 기본 포함되어 넣지 않는다. (2026-10-23 신규)
$RuntimeDllCandidates = @(
    'msvcp140.dll', 'msvcp140_1.dll', 'msvcp140_2.dll', 'msvcp140_atomic_wait.dll', 'msvcp140_codecvt_ids.dll',
    'vcruntime140.dll', 'vcruntime140_1.dll', 'vcruntime140_threads.dll', 'concrt140.dll')

# -NoBuild 경고에서 소스 시각을 비교하는 확장자다. Windows10/11용 UTF-8 manifest와 리소스도 누락하지 않는다.
# 실제 기본 빌드의 최신 여부는 CMake 의존성으로 판정한다. 원본10.78과 다른 호환 manifest도 배포에 반영해야 한다.
$SourceExtensions = @('.cpp', '.h', '.hpp', '.cmake', '.txt', '.manifest', '.rc')

# ----------------------------------------------------------------------------------------------
# 함수
# ----------------------------------------------------------------------------------------------

# 바이트 수를 읽기 쉬운 문자열(예: 12.3 MB)로 바꾼다. 요약 출력에 쓴다. (2026-10-23 신규)
function Format-Size {
    param([long] $Bytes)
    return ('{0:N1} MB' -f ($Bytes / 1MB))
}

# 전체 파일의 SHA-256을 스트림으로 계산해 BUILD_INFO의 대문자16진 문자열로 반환한다.
# 경로를 표준입력으로 받은 PowerShell5.1에서 Get-FileHash 함수 자동 적재가 실패한 사례가 있어 .NET 장치를 직접 사용한다.
function Get-PackageFileHash {
    param([string] $FilePath) # 메타데이터를 기록할 실제 실행 파일 경로다.
    $algorithm = [System.Security.Cryptography.SHA256]::Create() # 기본 .NET SHA-256 장치다.
    $stream = $null # 파일 열기에 실패해도 알고리즘 장치는 반드시 반납한다.
    try {
        $stream = [System.IO.File]::OpenRead($FilePath)
        return [System.BitConverter]::ToString($algorithm.ComputeHash($stream)).Replace('-', '')
    } finally {
        if ($stream) { $stream.Dispose() }
        $algorithm.Dispose()
    }
}

# 사용자가 입력한 저장 위치를 완전한 .zip 파일 경로로 바꾼다.
# 따옴표·환경 변수·상대 경로를 처리하고, 폴더만 주어지면 기본 파일명을 붙이며, 확장자가 없으면 .zip 을 붙인다.
# .zip 이 아닌 확장자는 오류로 처리한다. (2026-10-23 신규. 붙여넣은 경로의 따옴표와 폴더 입력을 모두 받으려고 추가)
function Resolve-ZipPath {
    param([string] $Raw)
    # 양끝 공백과 따옴표를 벗긴다. 탐색기에서 "경로 복사"한 값이 따옴표를 포함하기 때문이다.
    $text = $Raw.Trim().Trim('"', "'").Trim()
    $text = [System.Environment]::ExpandEnvironmentVariables($text)
    # 입력이 구분자로 끝나면 폴더를 뜻한다.
    $endsWithSeparator = $text.EndsWith('\') -or $text.EndsWith('/')
    # 상대 경로는 PowerShell 의 현재 위치를 기준으로 한다. .NET 의 현재 폴더와 다를 수 있다.
    if (-not [System.IO.Path]::IsPathRooted($text)) {
        $text = Join-Path (Get-Location).ProviderPath $text
    }
    $text = [System.IO.Path]::GetFullPath($text)
    if ($endsWithSeparator -or (Test-Path -LiteralPath $text -PathType Container)) {
        $text = Join-Path $text $DefaultZipName
    }
    $extension = [System.IO.Path]::GetExtension($text).ToLowerInvariant()
    if ([string]::IsNullOrEmpty($extension)) {
        $text = $text + '.zip'
    } elseif ($extension -ne '.zip') {
        throw "저장 위치의 확장자는 .zip 이어야 합니다: ${text}"
    }
    return $text
}

# 저장 위치를 사용자에게 입력받아 그대로 돌려준다. 빈 문자열이면 호출한 쪽이 취소로 처리한다.
# (2026-10-23 AGENTS.md: 매개변수가 없으면 저장 위치를 입력받고, 빈 값은 취소)
function Read-ZipPathFromUser {
    Write-Host '배포판 압축파일을 저장할 위치를 파일명까지 입력하세요.'
    Write-Host '  예: D:\dist\NetstormReborn-cpppj.zip   (폴더만 입력하면 기본 파일명을 사용합니다)'
    Write-Host ('  정해 둔 배포판 폴더: ' + [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\dist')) + '   (저장소의 clean.bat 이 비우는 곳입니다)')
    Write-Host '  아무것도 입력하지 않고 Enter 를 누르면 취소합니다.'
    return (Read-Host '저장 위치')
}

# 설치된 Visual Studio 2026(18.0) 이상의 설치 폴더 목록을 최신순으로 돌려준다. Insiders 도 들어간다. vswhere 가 없으면 빈 목록이다.
# cmake 와 런타임 DLL 을 VS 설치 안에서 찾는 데 쓴다. (2026-10-23 신규, 2027-01-02 2026 이상으로 제한: 실행 파일보다 오래된 런타임을 넣지 않기 위해, 같은 날 Insiders 추가)
function Get-VisualStudioRoots {
    $roots = New-Object System.Collections.Generic.List[string]
    $programFilesX86 = ${env:ProgramFiles(x86)}
    if ($programFilesX86) {
        $vswhere = Join-Path $programFilesX86 'Microsoft Visual Studio\Installer\vswhere.exe'
        if (Test-Path -LiteralPath $vswhere) {
            # vswhere 는 줄마다 설치 폴더 하나를 출력한다. -sort 로 최신 버전이 먼저 오고, -prerelease 가 있어야 Insiders 채널도 나온다.
            foreach ($line in (& $vswhere -products * -prerelease -version '[18.0,' -sort -property installationPath)) {
                if ($line) { $roots.Add([string]$line) }
            }
        }
    }
    return $roots.ToArray()
}

# 실행 파일을 빌드한 Visual Studio 의 설치 폴더를 돌려준다. 실행 파일 위쪽 폴더의 CMakeCache.txt 에서 읽으며, 알 수 없으면 $null 이다.
# 정식판과 Insiders 가 함께 있을 때 실행 파일과 같은 쪽의 런타임 DLL 을 고르는 데 쓴다. (2027-01-02 신규)
function Get-BuildInstanceRoot {
    param([string] $ExeFile) # 배포할 실행 파일의 경로다.
    $folder = Split-Path -Parent ([System.IO.Path]::GetFullPath($ExeFile))
    # 실행 파일은 보통 빌드 폴더의 bin\Release 에 있으므로 위로 올라가며 캐시를 찾는다.
    while ($folder) {
        $cache = Join-Path $folder 'CMakeCache.txt'
        if (Test-Path -LiteralPath $cache -PathType Leaf) {
            $entry = Select-String -LiteralPath $cache -Pattern '^CMAKE_GENERATOR_INSTANCE:[^=]+=([^,]+)' | Select-Object -First 1
            if ($entry) { return $entry.Matches[0].Groups[1].Value.Replace('/', '\') }
            return $null
        }
        $folder = Split-Path -Parent $folder
    }
    return $null
}

# cmake 실행 파일 경로를 찾는다. 빌드 폴더를 구성한 cmake(CMakeCache.txt 의 CMAKE_COMMAND)를 가장 먼저 쓰고,
# 없으면 PATH 의 cmake, 그다음 Visual Studio 에 포함된 cmake 를 쓴다. 못 찾으면 $null 이다.
# (2026-10-23 신규. 개발자 명령 프롬프트가 아니어도 빌드되게 하고, 빌드 폴더를 만든 것과 다른 버전의 cmake 로 이어 빌드해
#  생성기 상태가 어긋나는 일을 피하려고 추가)
function Find-CMakeTool {
    $cache = Join-Path $CppRoot 'build\CMakeCache.txt'
    if (Test-Path -LiteralPath $cache) {
        # 캐시에서 이 빌드 폴더를 구성한 cmake 의 경로를 한 줄씩 찾는다.
        foreach ($line in [System.IO.File]::ReadLines($cache)) {
            if ($line.StartsWith('CMAKE_COMMAND:INTERNAL=')) {
                $recorded = $line.Substring('CMAKE_COMMAND:INTERNAL='.Length)
                if (Test-Path -LiteralPath $recorded) { return $recorded }
                break
            }
        }
    }
    $command = Get-Command cmake -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    # PATH 에 없으면 설치된 Visual Studio 마다 번들 cmake 위치를 확인한다.
    foreach ($root in @(Get-VisualStudioRoots)) {
        $candidate = Join-Path $root 'Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe'
        if (Test-Path -LiteralPath $candidate) { return $candidate }
    }
    return $null
}

# cpppj 소스(src, cmake 폴더와 최상위 CMakeLists.txt) 중 가장 최근에 바뀐 파일의 시각(UTC)을 돌려준다.
# 실행 파일이 이 시각보다 오래되면 소스 변경이 반영되지 않은 실행 파일이다. (2026-10-23 신규. 오래된 exe 를 배포하는 실수를 막으려고 추가)
function Get-NewestSourceTime {
    $newest = [datetime]::MinValue
    $files = New-Object System.Collections.Generic.List[string]
    # 소스가 있는 두 폴더를 재귀적으로 훑는다. hist 같은 과거 복사본 폴더는 보지 않는다.
    foreach ($folder in @((Join-Path $CppRoot 'src'), (Join-Path $CppRoot 'cmake'))) {
        if (Test-Path -LiteralPath $folder -PathType Container) {
            # 폴더 안의 모든 파일 경로를 모은다.
            foreach ($file in [System.IO.Directory]::EnumerateFiles($folder, '*', [System.IO.SearchOption]::AllDirectories)) {
                $files.Add($file)
            }
        }
    }
    $files.Add((Join-Path $CppRoot 'CMakeLists.txt'))
    # 모은 파일 중 소스 확장자인 것만 최종 수정 시각을 비교한다.
    foreach ($file in $files) {
        if (-not (Test-Path -LiteralPath $file)) { continue }
        $extension = [System.IO.Path]::GetExtension($file).ToLowerInvariant()
        if ($SourceExtensions -contains $extension) {
            $time = [System.IO.File]::GetLastWriteTimeUtc($file)
            if ($time -gt $newest) { $newest = $time }
        }
    }
    return $newest
}

# 원본 R과 구분되는 현재 서버의 실제 파일버전/제품버전/식별 리소스를 읽기만 한다. 파일을 실행하지 않는다.
function Test-RebuiltRootExecutable {
    param([string] $File)
    if (-not (Test-Path -LiteralPath $File -PathType Leaf)) { return $false }
    $info = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($File)
    return ($info.FileMajorPart -eq 11 -and $info.FileMinorPart -eq 1 -and $info.FileBuildPart -eq 0 -and $info.FilePrivatePart -eq 0 -and
        $info.ProductMajorPart -eq 11 -and $info.ProductMinorPart -eq 1 -and $info.ProductBuildPart -eq 0 -and $info.ProductPrivatePart -eq 0 -and
        $info.OriginalFilename -ieq 'R.exe')
}

# NetstormCpp와 의존 NetstormRoot를 최대4개 병렬 작업의 Release 증분 빌드로 확인한다. 미구성 폴더는 먼저 구성한다.
# 시험 프로그램까지 빌드하면 오래 걸려 실행 파일 대상만 지정한다. (2026-10-23 신규)
function Invoke-ExeBuild {
    $cmake = Find-CMakeTool
    if (-not $cmake) {
        throw 'cmake 를 찾을 수 없습니다. cmake 4.2 이상을 설치하거나, 미리 빌드한 실행 파일을 -ExePath 로 지정하세요.'
    }
    $buildDir = Join-Path $CppRoot 'build'
    if (-not (Test-Path -LiteralPath (Join-Path $buildDir 'CMakeCache.txt'))) {
        Write-Host "빌드 폴더가 구성되지 않아 먼저 구성합니다: ${buildDir}"
        & $cmake -S $CppRoot -B $buildDir
        if ($LASTEXITCODE -ne 0) { throw "cmake 구성에 실패했습니다(종료 코드 ${LASTEXITCODE})." }
    }
    Write-Host 'NetstormCpp 및 새 R.exe를 Release 증분 빌드합니다(최대 4개 병렬 작업)...'
    # 생성기 공통 작업 상한이다. 최신 실행 파일도 CMake가 실제 포함 파일/리소스 의존성을 확인하게 한다.
    $buildArguments = @('--build', $buildDir, '--config', 'Release', '--target', 'NetstormCpp', '--parallel', '4')
    # Visual Studio의 내부 컴파일 작업도 제한한다. 다른 생성기에 MSBuild 전용 인자를 전달하지 않는다.
    if (Select-String -LiteralPath (Join-Path $buildDir 'CMakeCache.txt') -Pattern '^CMAKE_GENERATOR:INTERNAL=Visual Studio ' -Quiet) {
        $buildArguments += @('--', '/p:UseMultiToolTask=true', '/p:MultiProcMaxCount=4', '/p:EnforceProcessCountAcrossBuilds=true')
    }
    & $cmake @buildArguments
    if ($LASTEXITCODE -ne 0) { throw "빌드에 실패했습니다(종료 코드 ${LASTEXITCODE})." }
}

# 실행 파일이 필요로 하는 Visual C++ 런타임 DLL 의 위치 계획을 돌려준다.
# 실행 파일 바이트에서 DLL 이름을 찾아 필요한 것만 고르고, 개발자 환경 변수 -> Visual Studio 재배포 폴더 -> 시스템 폴더 순으로 파일을 찾는다.
# 필요한 DLL 을 하나라도 못 찾으면 오류로 멈춘다(런타임이 없는 PC 에서 실행되지 않는 배포판을 막기 위해).
# (2026-10-23 신규. 실행 파일이 MSVCP140/VCRUNTIME140 에 동적 링크되어 있어 받는 PC 에 설치가 없어도 실행되게 하려고 추가)
function Get-RuntimeDllPlan {
    param([string] $ExeFile)
    $bytes = [System.IO.File]::ReadAllBytes($ExeFile)
    $text = [System.Text.Encoding]::ASCII.GetString($bytes)
    $needed = New-Object System.Collections.Generic.List[string]
    # 후보 이름마다 실행 파일의 임포트 이름에 들어 있는지 확인한다.
    foreach ($name in $RuntimeDllCandidates) {
        if ($text.IndexOf($name, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) { $needed.Add($name) }
    }

    # 파일을 찾을 폴더 후보다. 앞에 있을수록 우선한다. 각 항목은 폴더와 출처 이름의 쌍이다.
    $searchDirs = New-Object System.Collections.Generic.List[object]
    if ($env:VCToolsRedistDir) {
        $redistX64 = Join-Path $env:VCToolsRedistDir 'x64'
        if (Test-Path -LiteralPath $redistX64) {
            # 개발자 명령 프롬프트가 지정한 재배포 폴더의 CRT 하위 폴더를 후보에 넣는다.
            foreach ($crt in @(Get-ChildItem -LiteralPath $redistX64 -Directory -Filter 'Microsoft.VC*.CRT')) {
                $searchDirs.Add([pscustomobject]@{ Path = $crt.FullName; Origin = 'VCToolsRedistDir' })
            }
        }
    }
    # 실행 파일을 빌드한 Visual Studio 를 맨 앞에 두고 나머지는 최신순으로 둔다. 목록에 없는 이전 판은 쓰지 않는다.
    $installed = @(Get-VisualStudioRoots)
    $builtWith = Get-BuildInstanceRoot $ExeFile
    $roots = @($installed | Where-Object { $_ -eq $builtWith }) + @($installed | Where-Object { $_ -ne $builtWith })
    # 설치된 Visual Studio 마다 가장 높은 버전의 재배포 CRT 폴더를 후보에 넣는다.
    foreach ($root in $roots) {
        $redistRoot = Join-Path $root 'VC\Redist\MSVC'
        if (-not (Test-Path -LiteralPath $redistRoot)) { continue }
        # 버전 이름(14.51.36231 등)인 폴더만 골라 높은 버전부터 본다. v145 같은 이름은 제외한다.
        $versions = @(Get-ChildItem -LiteralPath $redistRoot -Directory |
            Where-Object { $_.Name -match '^\d+(\.\d+)+$' } |
            Sort-Object { [version]$_.Name } -Descending)
        # 각 버전의 x64 CRT 폴더를 후보에 추가한다.
        foreach ($version in $versions) {
            $x64 = Join-Path $version.FullName 'x64'
            if (-not (Test-Path -LiteralPath $x64)) { continue }
            # x64 아래의 Microsoft.VC*.CRT 폴더가 실제 DLL 이 있는 곳이다.
            foreach ($crt in @(Get-ChildItem -LiteralPath $x64 -Directory -Filter 'Microsoft.VC*.CRT')) {
                $searchDirs.Add([pscustomobject]@{ Path = $crt.FullName; Origin = 'Visual Studio ' + $version.Name })
            }
        }
    }
    # 마지막 수단으로 시스템 폴더를 넣는다. 설치된 재배포 패키지의 사본이다.
    $searchDirs.Add([pscustomobject]@{ Path = (Join-Path $env:SystemRoot 'System32'); Origin = 'System32' })

    $plan = New-Object System.Collections.Generic.List[object]
    # 필요한 DLL 이름마다 후보 폴더를 차례로 뒤져 처음 발견한 파일을 채택한다.
    foreach ($name in $needed) {
        $found = $null
        # 후보 폴더를 앞에서부터 확인한다.
        foreach ($dir in $searchDirs) {
            $candidate = Join-Path $dir.Path $name
            if (Test-Path -LiteralPath $candidate -PathType Leaf) {
                $found = [pscustomobject]@{
                    Name    = $name
                    Path    = $candidate
                    Origin  = $dir.Origin
                    Version = (Get-Item -LiteralPath $candidate).VersionInfo.FileVersion
                }
                break
            }
        }
        if (-not $found) {
            throw "필요한 런타임 DLL 을 찾지 못했습니다: ${name}. Visual Studio 2026 또는 Build Tools 2026 의 C++ 구성 요소를 설치하거나 -NoRuntime 으로 생략하세요."
        }
        $plan.Add($found)
    }
    return $plan.ToArray()
}

# 저장소의 Git 정보를 한 줄로 돌려준다(커밋 해시, cpppj 의 미커밋 변경 여부). git 이 없으면 그 사실을 적는다.
# 배포판이 어느 소스에서 나왔는지 BUILD_INFO.txt 에 남기려는 용도이다. (2026-10-23 신규)
function Get-GitSummary {
    $git = Get-Command git -ErrorAction SilentlyContinue
    if (-not $git) { return '(git 을 찾을 수 없음)' }
    # git 이 stderr 로 경고를 내도 스크립트가 멈추지 않게 이 블록에서만 오류 처리를 완화한다.
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $head = (& git -C $RepoRoot rev-parse --short HEAD 2>$null)
        $dirty = (& git -C $RepoRoot status --porcelain -- cpppj 2>$null)
        if (-not $head) { return '(git 저장소 정보를 읽지 못함)' }
        if ($dirty) { return ('{0} (cpppj 에 커밋되지 않은 변경 있음)' -f $head) }
        return [string]$head
    } finally {
        $ErrorActionPreference = $previous
    }
}

# 실행용 배치 파일(.bat)의 본문을 돌려준다. WindowMode 가 참이면 `--window` 로 창 모드를 강제한다.
# cmd.exe 코드 페이지 문제를 피하려고 ASCII 문자만 쓴다. 게임 폴더(game)는 이 파일 기준 상대 경로로 지정한다.
# EXE의 무인자 실행은 저장된 화면 모드를 따른다. 배치는 창 강제와 추가 검사 인자를 위해 명시적 --run game을 유지한다.
function New-LauncherText {
    param([bool] $WindowMode)
    $runLine = if ($WindowMode) { '"Netstorm.exe" --run game --window %*' } else { '"Netstorm.exe" --run game %*' }
    $title = if ($WindowMode) { 'starts the clone in window mode' } else { 'starts the clone with the saved screen mode settings' }
    $lines = @(
        '@echo off',
        ('rem NetStorm cpppj launcher - ' + $title + '.'),
        'setlocal',
        'pushd "%~dp0"',
        'if not exist "Netstorm.exe" goto :missing',
        'if not exist "game\netstorm.tarc" goto :missing',
        $runLine,
        'set "RC=%ERRORLEVEL%"',
        'popd',
        'if "%RC%"=="0" exit /b 0',
        'echo.',
        'echo Netstorm.exe exited with code %RC%.',
        'pause',
        'exit /b %RC%',
        ':missing',
        'popd',
        'echo Netstorm.exe or game\netstorm.tarc was not found. Extract the whole archive first.',
        'pause',
        'exit /b 1')
    return (($lines -join "`r`n") + "`r`n")
}

# 압축파일 최상위에 넣는 안내문(README.txt) 본문을 돌려준다. 한국어와 영어를 함께 적는다.
# 받는 사람이 풀고 실행하는 방법, 폴더 구성, 설정 초기화 방법을 알려 준다. (2026-10-23 신규)
function New-ReadmeText {
    $lines = @(
        'NetStorm Reborn - cpppj (C++ clone) / NetStorm Reborn - cpppj (C++ 클론)',
        '========================================================================',
        '',
        '[실행 방법]',
        '1. 이 압축파일을 원하는 폴더에 풉니다. 설정과 저장 파일은 설치 폴더가 아니라',
        '   %USERPROFILE%\Saved Games\Netstorm\ 에 저장되므로 폴더 쓰기 권한이 없어도 됩니다.',
        '2. 최상위 Netstorm.exe 를 실행합니다. 저장된 화면 모드 설정(전체화면 포함)을 따릅니다.',
        '   창 모드로 강제 시작하려면 Netstorm.bat 를 실행합니다.',
        '   Netstorm-SavedMode.bat 는 저장된 화면 모드 설정(전체화면 포함)을 따릅니다.',
        '',
        '[필요 환경]',
        '- Windows 10 / 11 (64비트)',
        '- Visual C++ 런타임(msvcp140.dll 등)은 이 폴더에 들어 있어 따로 설치하지 않아도 됩니다.',
        '',
        '[폴더 구성]',
        '  Netstorm.exe     클론 실행 파일',
        '  R.exe             재빌드된 로컬 서버. 게임의 로컬 서버 시작 기능에서 사용합니다.',
        '  *.dll               Visual C++ 런타임 및 인트로 디코더',
        '  third-party\libsmacker\  디코더 라이선스와 대응 소스(동봉된 경우)',
        '  Netstorm.bat        창 모드 실행',
        '  Netstorm-SavedMode.bat  저장된 화면 모드로 실행',
        '  third-party\fsr1\   AMD FidelityFX FSR 1.0 헤더/라이선스(MIT)와 출처 설명',
        '  amd_fidelityfx_dx12.dll  큰 해상도에서 화면을 확대하는 AMD FSR 3.1 (없으면 FSR 1.0 사용, 라이선스는 third-party\fidelityfx-sdk\)',
        '  third-party\quickjs-ng\  Netstorm.exe에 정적으로 들어간 QuickJS-ng JavaScript 엔진의 라이선스(MIT)와 출처',
        '  modding\v0\         신뢰 API/고정 수학/정적 검증기와 전체 라이선스·출처',
        '  third-party\acorn\   고정 Acorn 분석기의 라이선스/출처',
        '  examples\modding\    설치 예제와 한국어/영어 실행 안내',
        ('  fonts\              한국어 글꼴({0})과 라이선스' -f $KoreanFontSettings.family),
        '  lang\               한국어·일본어 번역표와 언어별 공식 본문43개. Options > Language에서 언어를 고릅니다.',
        '  enhanced\           옵션의 「향상된 에셋 사용」을 켰을 때 쓰는 두 배 크기 그림과 출처 고지',
        '  game\               게임 데이터 (원본 Netstorm 10.78과 새 캠페인 Twisted Tide의 자료)',
        '    netstorm.tarc, d\, sound\, music\, MOVIE\ (영상 원천이 있을 때)',
        '    Admin.server, Update.server, Guild.server  로컬 서버 명령 페이지',
        '    Netstorm.exe      원본 실행 파일(없을 수도 있습니다). 클론이 아이콘, 커서, 로딩 그림을 읽는 자료로만',
        '                      쓰며 직접 실행하지 않습니다. 없으면 클론에 든 같은 그림을 씁니다.',
        '  BUILD_INFO.txt      이 배포판을 만든 소스와 실행 파일 정보',
        '  LICENSE.txt         라이선스',
        '',
        '[안티앨리어싱 / FSR]',
        '옵션 메뉴에서 Anti-Aliasing을 선택할 수 있으며 기본은 꺼짐입니다. FSR은 선택한 해상도에 따라 자동 적용됩니다.',
        '기본 최대 해상도는 화면비에 따라 1280x720(16:9), 1280x800(16:10), 1280x960(4:3), 1280x1024(5:4)입니다.',
        'FSR 1.0 출력기를 사용할 수 있으면 너비1920, 2560, 3840의 같은 화면비 해상도도 선택할 수 있습니다.',
        '이 해상도에서는 같은 화면비의 너비1280 화면을 확대하며 FSR이 자동으로 켜지고, 너비1280 이하로 돌아가면 꺼집니다(예: 1280x720 -> 1920x1080 / 2560x1440 / 3840x2160).',
        '이 해상도의 확대 방법은 옵션의 「업스케일링 방법」에서 FSR 3.1(기본, 더 매끄럽지만 그래픽 카드를 더 씀)과 FSR 1.0(가벼움) 가운데 고릅니다. 바로 적용되며 게임이 느리면 FSR 1.0을 고르세요.',
        'FSR 3.1을 쓸 수 없는 장치에서는 이 항목이 보이지 않고 FSR 1.0으로 그립니다. 「프레임 출력」 향상이나 「향상된 에셋 사용」을 켠 동안은 FSR 3.1을 골라도 FSR 1.0으로 그립니다.',
        '장치를 쓸 수 없거나 환경변수 NETSTORM_NO_GPU=1이면 이 항목들은 숨겨지고 기존 출력이 유지됩니다.',
        '',
        '[향상된 에셋]',
        '옵션의 「향상된 에셋 사용」을 켜면 너비 1920 이상의 화면이나 전체화면에서 유닛·건물·지형·효과·안내 그림을 두 배 크기 그림으로 표시합니다. 기본은 꺼짐이며 바로 적용됩니다.',
        '게임 진행과 저장은 바뀌지 않습니다. enhanced 폴더가 없거나 손상되면 원본 그림을 씁니다.',
        '',
        '[출력 프레임]',
        '옵션의 프레임 출력에서 기본(기본값)과 향상을 고릅니다. 숫자 FPS 상한 선택은 제공하지 않습니다.',
        '기본은 원본10.78의 대상별 주기를 유지하며, 향상은 원본 표시 사이의 중간 프레임을 보간합니다.',
        '게임 진행 속도는 유지합니다. 실제 표시 속도와 보간 품질은 장치 성능과 화면 주사율의 영향을 받습니다.',
        '',
        '[모드]',
        '메인/게임 중 Options > Manage Mods에서 Import File로 examples\modding의 .nsmod.json을 선택합니다.',
        '새 설치와 같은 ID 교체는 기본 꺼짐입니다. Enable로 켜면 다음 미션/전투부터 실행합니다.',
        '현재 전투는 최초 원문을 유지합니다. 오류는 해당 모드만 중지하며 다음 설정 재활성도 현재 오류를 해제하지 않습니다.',
        'LAN에서는 참가자의 활성 목록/버전/정규화 원문/신뢰 실행 자료가 같아야 합니다. 새 ID 중도 참가는 지원하지 않습니다.',
        '조회와 원래 플레이 입력만 공개하며 직접 SP/피해 변경, 파일/네트워크/OS 기능은 공개하지 않습니다.',
        '자세한 설치/예제는 examples\modding\README.txt, 기계 판독 계약은 modding\v0\contract.json을 참고하세요.',
        'MOD 제작 안내: docs\modding\mod-development.ko.md / mod-development.en.md.',
        '',
        '[설정 초기화]',
        '%USERPROFILE%\Saved Games\Netstorm\Saves\options.cfg 와 fullscreenStateFile.dat 를 지우면 기본 설정으로 돌아갑니다.',
        '',
        '[알림]',
        '- 첫 실행의 인트로는 동봉된 원본 영어·독일어 SMK를 사용합니다(다른 언어는 영어 영상). ESC/Space/좌우 클릭으로 건너뜁니다.',
        '- 원본의 CD 전용 영상은 이 배포본에서 game\MOVIE에 동봉됩니다. 영상 원천이 없으면 생략됩니다.',
        '- 로컬 TCP/IP 멀티플레이와 재빌드된 로컬 서버 R.exe를 지원합니다. 실물 LAN과 전체 시나리오 자연 완주는 사용자 확인이 남아 있습니다.',
        '- 전투 중에는 기존 참가자 ID의 저장 복구만 지원하며 새 ID의 중도 참가는 지원하지 않습니다.',
        '',
        '[How to run]',
        '1. Extract the archive anywhere. Settings and saves go to %USERPROFILE%\Saved Games\Netstorm\, so the install folder may be read-only.',
        '2. Run the top-level Netstorm.exe (saved screen mode). Use Netstorm.bat to force window mode.',
        '3. Requires Windows 10/11 x64. The Visual C++ runtime DLLs are bundled in this folder.',
        '4. game\Netstorm.exe, if present, is the original executable. The clone only reads its icon/cursor resources; do not run it directly.',
        '5. Delete %USERPROFILE%\Saved Games\Netstorm\Saves\options.cfg and fullscreenStateFile.dat to reset settings.',
        ('6. Korean: fonts\ ({0}, regular and bold) and lang\korean\xlat.korean and all 43 Korean bodies are bundled; pick Options > Language > Korean.' -f $KoreanFontSettings.family),
        '7. Japanese: the Noto Sans JP font, license, translation table and all 43 Japanese bodies are bundled; pick Options > Language > Japanese.',
        '   German, French and Spanish are also available under Options > Language. Each includes a UTF-8 translation table and all 43 official bodies in lang\. Original Latin bitmap glyphs are used; provenance.json records reused and machine-translated text.',
        '8. Anti-Aliasing is optional and off by default. AMD FidelityFX Super Resolution 1.0 (MIT, see third-party\fsr1\) is enabled automatically by the selected resolution. Native maximum sizes are 1280x720, 1280x800, 1280x960 and 1280x1024 for 16:9, 16:10, 4:3 and 5:4.',
        '   When the FSR output device is available, widths 1920, 2560 and 3840 also appear for each aspect ratio. They automatically enable FSR and upscale from width 1280 at the same aspect ratio (for example, 1280x720 -> 3840x2160).',
        '   Options > Upscaling Method picks FSR 3.1 (default, smoother, needs a faster GPU; MIT, see third-party\fidelityfx-sdk\) or FSR 1.0 (light; choose it if the game runs slowly) for those widths. When FSR 3.1 is unavailable the row is hidden and FSR 1.0 is used. Enhanced Frame Output and Use Enhanced Assets always use FSR 1.0.',
        '   Options > Use Enhanced Assets (off by default) shows double-size artwork from enhanced\ at widths 1920 and above or in fullscreen. It never changes gameplay; if the folder is missing or damaged the original artwork is used.',
        '9. Frame Output offers Basic (default, original 10.78 timing) and Enhanced (interpolated intermediate frames). Numeric FPS selection is removed. Display performance depends on your hardware and refresh rate.',
        '10. Local TCP/IP multiplayer and the rebuilt LAN server R.exe are supported. Physical LAN and complete scenario playthroughs still require user verification. An existing participant ID can restore its saved battle; new IDs cannot join a battle in progress.',
        '11. QuickJS-ng runs optional API 0.1.0 mods in single-player and matching local TCP/IP battles. Game logic and the original input queue remain native; scripts have no file, network or OS access.',
        '12. Options > Manage Mods > Import File installs examples\modding\*.nsmod.json disabled. Enable applies to the next mission/battle; current battles retain their frozen source and local fault state.',
        '    See examples\modding\README.txt for installation and samples, modding\v0\ for the runtime/contracts/licenses, and third-party\acorn\ for parser provenance.')
    return (($lines -join "`r`n") + "`r`n")
}

# 공통 예제를 실제 관리 화면에 설치하는 방법만 설명한다. 개발자용 전체 API 문서는 후속 작업으로 별도 작성한다.
function New-ModExamplesText {
    $lines = @(
        'NetStorm 11.01 MOD 예제 / MOD samples (API 0.1.0)',
        '',
        'session-observer.nsmod.json: 공개 세션 상태·게임 시각·독립 난수를 로그로 읽는 기본 예제입니다.',
        'hello-observer.nsmod.json: 시작 경고로 로그 파일을 열어 조회·난수를 확인하는 제작 안내 예제입니다.',
        'tcp-probe.nsmod.json: LAN seed 기반 독립 난수와 실제 사제 선택 입력을 확인하는 예제입니다.',
        '두 예제는 자동 설치되지 않습니다. Options > Manage Mods > Import File에서 이 파일을 선택하세요.',
        '가져오기와 교체는 기본 꺼짐이며 Enable 후 다음 미션/전투를 시작합니다. 설치 중 모듈은 실행하지 않습니다.',
        '단일 플레이 기본 확인은 튜토리얼에 진입해 잠시 기다리면 됩니다. 이 예제는 승리/포획/희생을 자동 수행하지 않습니다.',
        '사용자 설치: %USERPROFILE%\Saved Games\Netstorm\Mods\<id>, 상태: Saves\mods.json, 로그: logs\.',
        'INFO는 정상 실행 중 메모리에 보관되며 경고/오류가 발생하면 최근 기록과 함께 파일에 기록됩니다.',
        '현재 전투의 원문/seed는 설정 변경·교체·삭제와 분리됩니다. 오류 모드는 같은 전투 복구에서도 중지 상태를 유지합니다.',
        'LAN은 모든 참가자의 활성 목록·버전·정규화 원문·신뢰 API/수학 자료가 정확히 같아야 시작합니다.',
        '원본 비교/고정 입력 실행은 모드를 강제로 끕니다. Reset All 확인을 확정하면 설치 모드/설정/진행도 초기화됩니다.',
        '',
        'Samples are not auto-installed. Choose Options > Manage Mods > Import File and select a .nsmod.json file here.',
        'Import/replacement starts disabled. Enable it, then start the next mission or battle. Installation never evaluates the module.',
        'session-observer logs public state; tcp-probe checks independent seeded RNG and requests priest selection through normal input.',
        'hello-observer opens a log with one initial warning, then logs public queries and independent RNG. Author guides: docs/modding/.',
        'Enter a tutorial and wait briefly for a basic single-player check. These samples do not automate victories, capture or sacrifice.',
        'Installed sources/settings/logs live under %USERPROFILE%\Saved Games\Netstorm\, not in this install folder.',
        'INFO is buffered in memory until a warning/error opens the log file and writes recent activity.',
        'Current battles retain frozen source/seed and local faults even after changing the next settings or restoring an existing ID.',
        'LAN peers must match active IDs, versions, normalized packages and trusted API/math bytes. New IDs cannot join an active battle.',
        'Mods cannot directly change SP/health or access files/network/OS. Reset All confirmation also removes installed mods and progress.',
        'Runtime and machine contracts: modding\v0\ and modding\lan-v1\. QuickJS-ng/Acorn/math license notices are bundled separately.'
    )
    return (($lines -join "`r`n") + "`r`n")
}

# 제작 안내의 배포 자산 링크를 실제 ZIP 경로로 바꾼다. 미동봉 소스 참조는 저장소 경로 설명으로 남긴다.
function New-ModGuideText {
    param([string] $GuidePath)
    $guideText = [System.IO.File]::ReadAllText($GuidePath, [System.Text.Encoding]::UTF8) # 코드 예제 원문은 바꾸지 않는다.
    $guideLinkMap = @{ # 두 안내가 ZIP 안에서 참조할 수 있는 실제 동봉 파일만 연결한다.
        'mod-development.ko.md' = 'mod-development.ko.md'
        'mod-development.en.md' = 'mod-development.en.md'
        '../../shared/modding/v0/examples/hello-observer.nsmod.json' = '../../examples/modding/hello-observer.nsmod.json'
        '../../shared/modding/v0/examples/session-observer.nsmod.json' = '../../examples/modding/session-observer.nsmod.json'
        '../../shared/modding/lan-v1/examples/tcp-probe.nsmod.json' = '../../examples/modding/tcp-probe.nsmod.json'
        '../../shared/modding/v0/contract.json' = '../../modding/v0/contract.json'
        '../../shared/modding/v0/manifest.schema.json' = '../../modding/v0/manifest.schema.json'
        '../../shared/modding/v0/cpp-bindings.json' = '../../modding/v0/cpp-bindings.json'
        '../../cpppj/third_party/quickjs-ng/provenance.json' = '../../third-party/quickjs-ng/provenance.json'
        '../../cpppj/third_party/acorn/provenance.json' = '../../third-party/acorn/provenance.json'
        '../../cpppj/assets/modding/v0/math-sources.json' = '../../modding/v0/math-sources.json'
    }
    return [regex]::Replace($guideText, '\[([^\]]+)\]\(([^)]+)\)', {
        param($guideMatch) # Markdown 링크의 표시 이름과 대상만 치환한다.
        $guideLabel = $guideMatch.Groups[1].Value # 예제 JSON/JS를 건드리지 않는 표시 문자열이다.
        $guideTarget = $guideMatch.Groups[2].Value # 소스 체크아웃 기준 상대 경로다.
        if ($guideLinkMap.ContainsKey($guideTarget)) { return '[' + $guideLabel + '](' + $guideLinkMap[$guideTarget] + ')' }
        if ($guideTarget -match '^[a-z]+://' -or $guideTarget.StartsWith('#')) { return $guideMatch.Value }
        return $guideLabel + ' (source checkout: `' + $guideTarget + '`)' # 원천 근거를 깨진 로컬 링크로 배포하지 않는다.
    })
}

# 저장소의 신뢰 실행 자산/고정 분석기/고지/공통 예제만 넣는다. 사용자 Saved Games/Mods는 탐색하지 않는다.
function Add-ModdingItems {
    param($Items)
    $modAssetRoot = Join-Path $CppRoot 'assets/modding/v0' # 배포 실행기가 EXE 옆에서 읽을 실제 신뢰 자산의 원천이다.
    foreach ($required in @('mod-api.js','mod-math.js','mod-package.js','sources.json','math-sources.json','licenses/math/index.json')) { # 필수 실행/출처/라이선스 색인이 없으면 불완전한 배포를 중단한다.
        if (-not (Test-Path -LiteralPath (Join-Path $modAssetRoot $required) -PathType Leaf)) { throw "MOD 필수 자산 없음: $required" }
    }
    foreach ($modAssetFile in (Get-ChildItem -LiteralPath $modAssetRoot -Recurse -File | Sort-Object FullName)) { # 생성 번들의 모든 상류 고지를 원문 바이트로 보존한다.
        $modRelative = $modAssetFile.FullName.Substring($modAssetRoot.Length).TrimStart('\', '/').Replace('\', '/')
        Add-FileItem -Items $Items -Entry ($PackageRootName + '/modding/v0/' + $modRelative) -Source $modAssetFile.FullName
    }
    $acornRoot = Join-Path $CppRoot 'third_party/acorn' # 사용자 코드 평가 없이 AST만 생성하는 고정 분석기다.
    Add-FileItem -Items $Items -Entry ($PackageRootName + '/modding/v0/acorn.mjs') -Source (Join-Path $acornRoot 'acorn.mjs')
    foreach ($acornNotice in @('LICENSE','README.ko.md','provenance.json')) { # 분석기 MIT 본문과 출처를 같은 배포에 넣는다.
        Add-FileItem -Items $Items -Entry ($PackageRootName + '/third-party/acorn/' + $acornNotice) -Source (Join-Path $acornRoot $acornNotice)
    }
    foreach ($contractName in @('contract.json','manifest.schema.json','cpp-bindings.json')) { # 공개 이름/선언/검증된 CPP 상태의 값 사본이다.
        Add-FileItem -Items $Items -Entry ($PackageRootName + '/modding/v0/' + $contractName) -Source (Join-Path $RepoRoot ('shared/modding/v0/' + $contractName))
    }
    Add-FileItem -Items $Items -Entry ($PackageRootName + '/modding/lan-v1/contract.json') -Source (Join-Path $RepoRoot 'shared/modding/lan-v1/contract.json')
    Add-FileItem -Items $Items -Entry ($PackageRootName + '/examples/modding/session-observer.nsmod.json') -Source (Join-Path $RepoRoot 'shared/modding/v0/examples/session-observer.nsmod.json')
    Add-FileItem -Items $Items -Entry ($PackageRootName + '/examples/modding/hello-observer.nsmod.json') -Source (Join-Path $RepoRoot 'shared/modding/v0/examples/hello-observer.nsmod.json')
    Add-FileItem -Items $Items -Entry ($PackageRootName + '/examples/modding/tcp-probe.nsmod.json') -Source (Join-Path $RepoRoot 'shared/modding/lan-v1/examples/tcp-probe.nsmod.json')
    Add-TextItem -Items $Items -Entry ($PackageRootName + '/examples/modding/README.txt') -Text (New-ModExamplesText) -UseBom $true
    foreach ($guideLanguage in @('ko', 'en')) { # 제작자용 두 언어 안내를 동봉하고 자산 링크를 배포 경로에 맞춘다.
        $guideName = 'mod-development.' + $guideLanguage + '.md' # 두 파일은 같은 디렉토리에서 서로 연결된다.
        Add-TextItem -Items $Items -Entry ($PackageRootName + '/docs/modding/' + $guideName) -Text (New-ModGuideText -GuidePath (Join-Path $RepoRoot ('docs/modding/' + $guideName))) -UseBom $true
    }
}

# 목록에 파일 항목을 추가한다. 압축할 때 원본 파일을 스트림으로 읽는다.
# Entry 는 압축파일 안의 경로(슬래시 구분), Source 는 디스크 상의 원본 파일 경로이다. (2026-10-23 신규)
function Add-FileItem {
    param($Items, [string] $Entry, [string] $Source)
    $info = New-Object System.IO.FileInfo($Source)
    $Items.Add([pscustomobject]@{
        Entry  = $Entry
        Source = $Source
        Bytes  = $null
        Length = $info.Length
        Time   = $info.LastWriteTime
    })
}

# 목록에 스크립트가 직접 만든 텍스트 항목을 추가한다.
# UseBom 이 참이면 UTF-8 BOM 을 붙여 메모장 등에서 한글이 깨지지 않게 하고, 거짓이면 ASCII 로 쓴다(.bat 용).
# (2026-10-23 신규. 배치 파일은 BOM 이 있으면 첫 줄이 깨져서 ASCII 로 분리했다)
function Add-TextItem {
    param($Items, [string] $Entry, [string] $Text, [bool] $UseBom)
    $encoding = if ($UseBom) { New-Object System.Text.UTF8Encoding($true) } else { [System.Text.Encoding]::ASCII }
    $preamble = $encoding.GetPreamble()
    $body = $encoding.GetBytes($Text)
    $bytes = New-Object byte[] ($preamble.Length + $body.Length)
    [System.Array]::Copy($preamble, 0, $bytes, 0, $preamble.Length)
    [System.Array]::Copy($body, 0, $bytes, $preamble.Length, $body.Length)
    $Items.Add([pscustomobject]@{
        Entry  = $Entry
        Source = $null
        Bytes  = $bytes
        Length = [long]$bytes.Length
        Time   = Get-Date
    })
}

# 게임 데이터 폴더 기준 상대 경로(슬래시 구분)가 제외 대상인지 판정한다.
# 정확히 일치하는 경로 목록과 파일 이름 패턴 목록을 차례로 본다. (2026-10-23 신규)
function Test-GameExcluded {
    param([string] $Relative)
    # 경로 전체가 제외 목록과 같은지 확인한다.
    foreach ($path in $ExcludedRelativePaths) {
        if ($Relative -ieq $path) { return $true }
    }
    $leaf = $Relative.Substring($Relative.LastIndexOf('/') + 1)
    # 파일 이름이 제외 패턴에 맞는지 확인한다.
    foreach ($pattern in $ExcludedNamePatterns) {
        if ($leaf -like $pattern) { return $true }
    }
    return $false
}

# 게임 데이터 원천 폴더를 검사하고 압축할 항목 목록을 만든다. 결과는 Items(항목)와 Skipped(제외한 상대 경로)를 가진 객체이다.
# 필수 파일이 없으면 오류로 멈춘다. 항목은 경로 순(서수 비교)으로 정렬해 같은 입력이면 같은 순서로 압축한다.
# (2026-10-23 신규)
function Get-GameItems {
    param([string] $Source)
    # 필수 파일이 모두 있는지 먼저 확인한다.
    foreach ($required in $RequiredGameEntries) {
        $path = Join-Path $Source ($required -replace '/', '\')
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "게임 데이터에 필수 파일이 없습니다: ${required} (원천: ${Source})"
        }
    }
    $items = New-Object System.Collections.Generic.List[object]
    $skipped = New-Object System.Collections.Generic.List[string]
    $prefix = $PackageRootName + '/' + $GameFolderName

    # 최상위에서 그대로 복사할 파일을 추가한다.
    foreach ($name in $GameFiles) {
        Add-FileItem -Items $items -Entry ($prefix + '/' + $name) -Source (Join-Path $Source $name)
    }
    # 원본 실행 파일은 원천에 있을 때만 넣는다.
    foreach ($name in $OptionalGameFiles) {
        if (Test-Path -LiteralPath (Join-Path $Source $name) -PathType Leaf) { Add-FileItem -Items $items -Entry ($prefix + '/' + $name) -Source (Join-Path $Source $name) }
    }
    # 저장소 데이터를 쓸 때만 원본 바이트의 지도 사본을 겹친다. 사용자가 지정한 다른 폴더의 내용은 바꾸지 않는다.
    $useMapCopies = $Source.TrimEnd('\', '/') -ieq $RepositoryGameData -and (Test-Path -LiteralPath $OriginalMapCopies -PathType Container)
    # 실제 Client가 기본 폴더의 모든 TAFF를 등록하므로 추가 아카이브도 같은 게임 폴더에 동봉한다.
    foreach ($archive in [System.IO.Directory]::EnumerateFiles($Source, '*.tarc', [System.IO.SearchOption]::TopDirectoryOnly)) {
        $name = [System.IO.Path]::GetFileName($archive)
        if ($GameFiles -notcontains $name) {
            Add-FileItem -Items $items -Entry ($prefix + '/' + $name) -Source $archive
        }
    }
    # 통째로 복사할 폴더마다 하위 파일을 모아 제외 규칙을 적용한다.
    foreach ($dir in $GameDirs) {
        $base = Join-Path $Source $dir
        if (-not (Test-Path -LiteralPath $base -PathType Container)) {
            throw "게임 데이터에 필수 폴더가 없습니다: ${dir} (원천: ${Source})"
        }
        $files = New-Object System.Collections.Generic.List[string]
        # 폴더 아래 모든 파일의 전체 경로를 모은다.
        foreach ($file in [System.IO.Directory]::EnumerateFiles($base, '*', [System.IO.SearchOption]::AllDirectories)) {
            $files.Add($file)
        }
        $files.Sort([System.StringComparer]::Ordinal)
        # 파일마다 상대 경로를 만들고 제외 대상이면 건너뛴다.
        foreach ($file in $files) {
            $relative = $dir + '/' + $file.Substring($base.Length).TrimStart('\', '/').Replace('\', '/')
            if (Test-GameExcluded -Relative $relative) {
                $skipped.Add($relative)
                continue
            }
            if ($useMapCopies -and [System.IO.Path]::GetDirectoryName($relative) -ieq 'd') {
                $copy = Join-Path $OriginalMapCopies ([System.IO.Path]::GetFileName($file))
                if (Test-Path -LiteralPath $copy -PathType Leaf) { $file = $copy }
            }
            Add-FileItem -Items $items -Entry ($prefix + '/' + $relative) -Source $file
        }
    }
    # 저장소 데이터에 없는 서버 목록(!rootservers.dat)처럼 사본 폴더에만 있는 파일도 넣는다.
    if ($useMapCopies) {
        $present = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        # 이미 담은 항목의 이름을 모아 같은 파일을 두 번 넣지 않게 한다.
        foreach ($item in $items) { [void]$present.Add($item.Entry) }
        # 아직 담지 않은 원본 지도 사본을 이름 순서로 배포 항목에 더한다.
        foreach ($copy in ([System.IO.Directory]::GetFiles($OriginalMapCopies) | Sort-Object)) {
            $relative = 'd/' + [System.IO.Path]::GetFileName($copy)
            if (-not (Test-GameExcluded -Relative $relative) -and $present.Add($prefix + '/' + $relative)) { Add-FileItem -Items $items -Entry ($prefix + '/' + $relative) -Source $copy }
        }
    }
    # 원본 GIF를 보존하고 별도 RGB 타이틀을 게임 VFS의 같은 d 폴더에 동봉한다.
    $titleEntry = $prefix + '/d/titleMenu2x.bmp' # 런타임이 선택적으로 찾는 고해상도 파일이다.
    if (-not ($items | Where-Object { $_.Entry -eq $titleEntry })) {
        Add-FileItem -Items $items -Entry $titleEntry -Source (Join-Path $RepoRoot 'assets/game-data/d/titleMenu2x.bmp')
    }
    # 선택 원천에 일반 TYPE가 없으면 클론 실행 데이터의 TYPE 리소스를 동봉한다. 다른 유닛도 같은 폴더에서 관리한다.
    $cloneTypeRoot = Join-Path $RepoRoot 'assets/game-data/d'
    # 따로 관리하는 TYPE 정의 파일 가운데 아직 없는 것을 배포 항목에 더한다.
    foreach ($typeFile in [System.IO.Directory]::EnumerateFiles($cloneTypeRoot, '*.type', [System.IO.SearchOption]::TopDirectoryOnly)) {
        $typeEntry = $prefix + '/d/' + [System.IO.Path]::GetFileName($typeFile) # VFS가 아카이브보다 먼저 찾는 실제 파일 이름이다.
        if (-not ($items | Where-Object { $_.Entry -ieq $typeEntry })) {
            Add-FileItem -Items $items -Entry $typeEntry -Source $typeFile
            Write-Host ('클론 TYPE      : {0} <- {1}' -f $typeEntry, $typeFile)
        }
    }
    # 21차 캠페인 "Twisted Tide"의 스테이지 자료와 여섯 언어의 대본을 게임 데이터의 d 폴더에 넣는다. 언어별 공식 본문 43개와 따로 센다. (2026-12-30 CP1595 신규)
    $keepIslandRoot = Join-Path $RepoRoot 'assets/keep-your-island'
    Add-FileItem -Items $items -Entry ($prefix + '/d/keepIslandStages.json') -Source (Join-Path $keepIslandRoot 'stages.json')
    Add-FileItem -Items $items -Entry ($prefix + '/d/keepIslandEndless.json') -Source (Join-Path $keepIslandRoot 'endless.json') # 무한 모드의 자료다. 2027-01-01 CP1612에서 추가했다.
    # Twisted Tide 캠페인의 언어마다 대본 8개가 모두 있는지 확인하고 담는다.
    foreach ($keepIslandLanguage in @('english', 'korean', 'japanese', 'german', 'french', 'spanish')) {
        $keepIslandScripts = @(Get-ChildItem -LiteralPath (Join-Path $keepIslandRoot $keepIslandLanguage) -File | Where-Object { $_.Name -match ('^KeepIsland[1-7]?\.' + $keepIslandLanguage + '$') } | Sort-Object Name)
        if ($keepIslandScripts.Count -ne 8) { throw "Twisted Tide의 $keepIslandLanguage 대본 8개가 필요합니다: $($keepIslandScripts.Count)" }
        foreach ($keepIslandScript in $keepIslandScripts) { Add-FileItem -Items $items -Entry ($prefix + '/d/' + $keepIslandScript.Name) -Source $keepIslandScript.FullName } # 목록 대본 하나와 스테이지 일곱 개다(무한 모드 포함).
    }
    return [pscustomobject]@{ Items = $items; Skipped = $skipped }
}

# 영상 원천을 명시값/게임 MOVIE/cpppj 에셋 MOVIE 순으로 정하고 실제 SMK만 읽기 전용으로 등록한다.
# originalCD가 Git에서 빠져 새 체크아웃에도 있는 cpppj\assets\MOVIE를 쓴다. 2026-12-26 CM-ORIG-1에서 바꿨다.
function Get-MovieItems {
    param([string] $DataSource, [string] $ExplicitSource)
    $selected = ''
    $candidates = @((Join-Path $DataSource 'MOVIE'), (Join-Path $RepoRoot 'cpppj\assets\MOVIE'))
    if (-not [string]::IsNullOrWhiteSpace($ExplicitSource)) {
        if (-not [System.IO.Path]::IsPathRooted($ExplicitSource)) { $ExplicitSource = Join-Path (Get-Location).ProviderPath $ExplicitSource } # PowerShell 현재 위치를 기준으로 명시 상대 경로를 해석한다.
        $selected = [System.IO.Path]::GetFullPath($ExplicitSource)
        if (-not (Test-Path -LiteralPath $selected -PathType Container)) { throw "인트로 영상 원천 폴더가 없습니다: ${selected}" }
    } else {
        # 게임 자료가 이미 영상을 동봉했다면 저장소 에셋보다 그 원천을 우선한다.
        foreach ($candidate in $candidates) {
            if ((Test-Path -LiteralPath $candidate -PathType Container) -and @([System.IO.Directory]::EnumerateFiles($candidate, '*.smk')).Count -gt 0) { $selected = $candidate; break }
        }
    }
    $items = New-Object System.Collections.Generic.List[object]
    if ($selected) {
        $files = New-Object System.Collections.Generic.List[string]
        foreach ($file in [System.IO.Directory]::EnumerateFiles($selected, '*.smk')) { $files.Add($file) } # CD의 부수 ANG/실행 파일은 영상에 포함하지 않는다.
        $files.Sort([System.StringComparer]::Ordinal)
        foreach ($file in $files) { Add-FileItem -Items $items -Entry ($PackageRootName + '/' + $GameFolderName + '/MOVIE/' + [System.IO.Path]::GetFileName($file)) -Source $file } # 원문 SMK 바이트를 그대로 동봉한다.
        if (-not $items.Count) { throw "인트로 영상 원천에 SMK가 없습니다: ${selected}" }
    } else {
        Write-Warning '인트로 SMK 원천이 없어 영상을 동봉하지 않습니다. 원본의 CD 부재처럼 영상 없이 시작합니다.'
    }
    return [pscustomobject]@{ Items = $items; Source = $selected }
}

# 앞서 모은 실행/런타임/게임/영상 목록을 실제 ZIP 스트림에 쓴다.
# 항목 이름은 슬래시 구분 UTF-8/Optimal이며 원본은 공유 읽기만 한다.
# Compress-Archive5.1의 역슬래시 항목 대신 실제 ZIP 스트림과 PowerShell 진행률을 사용한다.
function Write-ZipPackage {
    param($Items, [string] $PartialPath)
    $totalBytes = [long]0
    # 진행률 계산을 위해 전체 바이트 수를 합산한다.
    foreach ($item in $Items) { $totalBytes += $item.Length }
    $doneBytes = [long]0
    $doneCount = 0
    $minimumTime = [datetime]'1980-01-01'

    $stream = [System.IO.File]::Open($PartialPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
    try {
        $zip = New-Object System.IO.Compression.ZipArchive($stream, [System.IO.Compression.ZipArchiveMode]::Create, $false, (New-Object System.Text.UTF8Encoding($false)))
        try {
            # 항목을 순서대로 압축파일에 쓴다.
            foreach ($item in $Items) {
                $entry = $zip.CreateEntry($item.Entry, [System.IO.Compression.CompressionLevel]::Optimal)
                # zip 의 시각은 1980년 이후만 표현할 수 있어 그 이전 시각은 보정한다.
                $time = $item.Time
                if ($time -lt $minimumTime) { $time = $minimumTime }
                $entry.LastWriteTime = [System.DateTimeOffset]$time
                $output = $entry.Open()
                try {
                    if ($null -ne $item.Bytes) {
                        $output.Write($item.Bytes, 0, $item.Bytes.Length)
                    } else {
                        $reader = [System.IO.File]::Open($item.Source, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
                        try { $reader.CopyTo($output, 1048576) } finally { $reader.Dispose() }
                    }
                } finally {
                    $output.Dispose()
                }
                $doneBytes += $item.Length
                $doneCount++
                # 항목마다 갱신하면 느려지므로 64개마다 한 번 진행 표시줄을 갱신한다.
                if (($doneCount % 64) -eq 0) {
                    $percent = if ($totalBytes -gt 0) { [int](100 * $doneBytes / $totalBytes) } else { 100 }
                    Write-Progress -Activity '배포판 압축 중' -Status ('{0} / {1} 항목' -f $doneCount, $Items.Count) -PercentComplete $percent
                }
            }
        } finally {
            $zip.Dispose()
        }
    } finally {
        $stream.Dispose()
        Write-Progress -Activity '배포판 압축 중' -Completed
    }
}

# 만든 zip 을 다시 열어 항목 수·이름·크기가 계획과 같은지, 들어가면 안 되는 파일이 없는지 확인한다.
# 문제 설명 문자열의 배열을 돌려주며 비어 있으면 통과이다. (2026-10-23 신규. 불완전한 압축파일이 배포되는 것을 막으려고 추가)
function Test-ZipPackage {
    param($Items, [string] $ZipPath)
    $problems = New-Object System.Collections.Generic.List[string]
    $stream = [System.IO.File]::Open($ZipPath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::Read)
    try {
        $zip = New-Object System.IO.Compression.ZipArchive($stream, [System.IO.Compression.ZipArchiveMode]::Read, $false, (New-Object System.Text.UTF8Encoding($false)))
        try {
            $actual = @{}
            # 압축파일 안의 항목을 이름 -> 크기 표로 만든다.
            foreach ($entry in $zip.Entries) {
                if ($actual.ContainsKey($entry.FullName)) { $problems.Add('ZIP 항목 이름 중복: ' + $entry.FullName) }
                $actual[$entry.FullName] = $entry.Length
            }
            if ($zip.Entries.Count -ne $Items.Count) {
                $problems.Add(('항목 수가 다릅니다: 계획 {0}개, 실제 {1}개' -f $Items.Count, $zip.Entries.Count))
            }
            # 계획한 항목이 모두 같은 크기로 들어 있는지 확인한다.
            foreach ($item in $Items) {
                if (-not $actual.ContainsKey($item.Entry)) {
                    $problems.Add('누락: ' + $item.Entry)
                } elseif ([long]$actual[$item.Entry] -ne [long]$item.Length) {
                    $problems.Add(('크기 불일치: {0} (계획 {1}, 실제 {2})' -f $item.Entry, $item.Length, $actual[$item.Entry]))
                }
            }
            # 모든 항목의 압축 해제 바이트와 계획의 파일/생성 텍스트를 비교해 같은 크기 손상도 거부한다.
            foreach ($item in $Items) {
                if (-not $actual.ContainsKey($item.Entry)) { continue }
                $entryStream = $zip.GetEntry($item.Entry).Open()
                $digestAlgorithm = [System.Security.Cryptography.SHA256]::Create()
                try {
                    $entryDigest = [System.BitConverter]::ToString($digestAlgorithm.ComputeHash($entryStream))
                    if ($null -ne $item.Bytes) {
                        $expectedDigest = [System.BitConverter]::ToString($digestAlgorithm.ComputeHash([byte[]]$item.Bytes))
                    } else {
                        $expectedDigest = Get-PackageFileHash -FilePath $item.Source
                    }
                    if ($entryDigest.Replace('-', '').ToLowerInvariant() -ne $expectedDigest.Replace('-', '').ToLowerInvariant()) {
                        $problems.Add('내용 SHA256 불일치: ' + $item.Entry)
                    }
                } finally { $digestAlgorithm.Dispose(); $entryStream.Dispose() }
            }
            # 새 서버가 반드시 하나 포함되고 ZIP 안의 실제 바이트도 계획한 재빌드 R.exe와 같은지 확인한다. 서버를 실행하지 않는다.
            $rootEntryName = $PackageRootName + '/' + $RootExeName
            $rootPlan = @($Items | Where-Object { $_.Entry -eq $rootEntryName })
            if (-not $actual.ContainsKey($rootEntryName) -or $rootPlan.Count -ne 1) {
                $problems.Add('새 로컬 서버 R.exe 항목이 없거나 중복됩니다.')
            } else {
                $rootStream = $zip.GetEntry($rootEntryName).Open()
                $algorithm = [System.Security.Cryptography.SHA256]::Create()
                try { $rootHash = ([System.BitConverter]::ToString($algorithm.ComputeHash($rootStream))).Replace('-', '').ToLowerInvariant() }
                finally { $algorithm.Dispose(); $rootStream.Dispose() }
                if ($rootHash -ne (Get-PackageFileHash -FilePath $rootPlan[0].Source)) { $problems.Add('ZIP의 새 R.exe SHA256이 원본 빌드 산출물과 다릅니다.') }
            }
            # 실행 자산·고지·공통 계약·예제가 실제 배포 경로에 있는지 확인한다.
            foreach ($requiredModEntry in @(
                'modding/v0/mod-api.js', 'modding/v0/mod-math.js', 'modding/v0/mod-package.js',
                'modding/v0/acorn.mjs', 'modding/v0/sources.json', 'modding/v0/math-sources.json',
                'modding/v0/licenses/math/index.json', 'modding/v0/contract.json',
                'modding/v0/manifest.schema.json', 'modding/v0/cpp-bindings.json',
                'modding/lan-v1/contract.json', 'third-party/acorn/LICENSE',
                'examples/modding/session-observer.nsmod.json', 'examples/modding/tcp-probe.nsmod.json',
                'examples/modding/hello-observer.nsmod.json',
                'docs/modding/mod-development.ko.md', 'docs/modding/mod-development.en.md',
                'examples/modding/README.txt')) {
                if (-not $actual.ContainsKey($PackageRootName + '/' + $requiredModEntry)) {
                    $problems.Add('MOD 필수 배포 항목 누락: ' + $requiredModEntry)
                }
            }
            # 사용자별 상태 파일이나 서버 잔재가 섞였는지 이름으로 확인한다.
            foreach ($name in $actual.Keys) {
                $leaf = $name.Substring($name.LastIndexOf('/') + 1)
                if ($name -like '*/d/options.cfg' -or $leaf -like 'fullscreenStateFile.dat' -or $leaf -like '*.php' -or $name -like '*/Mods/*' -or $leaf -eq 'mods.json' -or $name -like '*/logs/*') {
                    $problems.Add('들어가면 안 되는 파일: ' + $name)
                }
            }
        } finally {
            $zip.Dispose()
        }
    } finally {
        $stream.Dispose()
    }
    return $problems.ToArray()
}

# ----------------------------------------------------------------------------------------------
# 본문
# ----------------------------------------------------------------------------------------------

# 최종 종료 코드다. 정상 완료와 사용자 취소는 0, 실패는 1이다. (2026-10-23 신규)
$exitCode = 0
# 쓰는 도중의 임시 압축파일 경로다. 성공하면 최종 이름으로 옮기고, 실패하면 지운다. (2026-10-23 신규)
$partialPath = $null

try {
    $startedAt = Get-Date
    Add-Type -AssemblyName System.IO.Compression

    # 1) 저장 위치를 정한다. 매개변수가 없으면 입력받고, 빈 값이면 취소한다.
    $interactive = $false
    if ([string]::IsNullOrWhiteSpace($OutputPath)) {
        $interactive = $true
        $answer = $null
        try {
            $answer = Read-ZipPathFromUser
        } catch {
            throw '저장 위치를 입력받을 수 없습니다(비대화형 실행). 저장 위치를 첫 번째 매개변수로 지정하세요.'
        }
        if ([string]::IsNullOrWhiteSpace($answer)) {
            Write-Host '입력이 비어 있어 취소했습니다. 압축파일을 만들지 않았습니다.'
            exit 0
        }
        $OutputPath = $answer
    }
    $zipPath = Resolve-ZipPath -Raw $OutputPath
    if ($interactive -and (Test-Path -LiteralPath $zipPath)) {
        $overwrite = Read-Host "이미 파일이 있습니다: ${zipPath}`n덮어쓸까요? (y/N)"
        if ($overwrite -notmatch '^[yY]') {
            Write-Host '취소했습니다. 압축파일을 만들지 않았습니다.'
            exit 0
        }
    }

    # 2) 게임 데이터 원천을 정하고 항목을 모은다.
    # 원본 폴더는 Git에 없다. 있으면 그대로 쓰고, 없는 새 체크아웃에서는 저장소의 게임 데이터를 쓴다. (2026-12-27 CM-ORIG-4)
    if ([string]::IsNullOrWhiteSpace($GameSource)) {
        $GameSource = Join-Path $RepoRoot 'originals'
        if (-not (Test-Path -LiteralPath (Join-Path $GameSource 'netstorm.tarc') -PathType Leaf)) { $GameSource = $RepositoryGameData }
    }
    $GameSource = [System.IO.Path]::GetFullPath($GameSource)
    $game = Get-GameItems -Source $GameSource
    $movies = Get-MovieItems -DataSource $GameSource -ExplicitSource $MovieSource

    # 3) 직접 지정한 실행 파일은 그대로 쓰고 기본 경로는 CMake 증분 빌드로 모든 입력을 확인한다.
    $exeExplicit = -not [string]::IsNullOrWhiteSpace($ExePath)
    if ($exeExplicit) {
        $ExePath = [System.IO.Path]::GetFullPath($ExePath)
    } else {
        $ExePath = $DefaultExePath
    }
    $exeExists = Test-Path -LiteralPath $ExePath -PathType Leaf
    $rootExePath = Join-Path (Split-Path -Parent $ExePath) $RootExeName
    $rootExists = Test-Path -LiteralPath $rootExePath -PathType Leaf
    $buildNeeded = $false
    $buildReason = ''
    if (-not $exeExplicit) {
        if (-not $exeExists -or -not $rootExists) {
            $buildNeeded = $true
            $buildReason = '게임 또는 새 로컬 서버 실행 파일이 없습니다'
        } else {
            $newestSource = Get-NewestSourceTime
            $exeTime = @((Get-Item -LiteralPath $ExePath).LastWriteTimeUtc, (Get-Item -LiteralPath $rootExePath).LastWriteTimeUtc) | Sort-Object | Select-Object -First 1
            if ($exeTime -lt $newestSource) {
                $buildNeeded = $true
                $buildReason = ('실행 파일({0:yyyy-MM-dd HH:mm})이 가장 최근 소스({1:yyyy-MM-dd HH:mm})보다 오래됐습니다' -f $exeTime.ToLocalTime(), $newestSource.ToLocalTime())
            }
        }
        # 타임스탬프 비교만으로 manifest/생성 파일/되돌린 소스의 의존성을 판단하지 않는다.
        # -NoBuild는 이전의 생략/경고 동작을 유지하며 기본 실행만 실제 CMake에 최신 여부를 맡긴다.
        if (-not $NoBuild) {
            $buildNeeded = $true
            if ([string]::IsNullOrEmpty($buildReason)) { $buildReason = '배포 전에 CMake 의존성으로 실행 파일의 최신 여부를 확인합니다' }
        }
    }
    if ($buildNeeded) {
        if ($NoBuild) {
            if (-not $exeExists) { throw "${buildReason}. -NoBuild 를 빼고 다시 실행하거나 -ExePath 로 지정하세요." }
            Write-Warning "${buildReason}. -NoBuild 라서 빌드하지 않고 그대로 묶습니다."
        } elseif ($DryRun) {
            Write-Host "[DryRun] ${buildReason}. 실제 실행에서는 NetstormCpp 를 Release 로 빌드합니다."
        } else {
            Write-Host "${buildReason}."
            Invoke-ExeBuild
            $exeExists = Test-Path -LiteralPath $ExePath -PathType Leaf
            $rootExists = Test-Path -LiteralPath $rootExePath -PathType Leaf
        }
    }
    if (-not $exeExists -and -not ($DryRun -and $buildNeeded)) {
        throw "실행 파일을 찾을 수 없습니다: ${ExePath}"
    }
    if ($rootExists -and -not (Test-RebuiltRootExecutable -File $rootExePath)) {
        if ($DryRun -and $buildNeeded -and -not $NoBuild) { $rootExists = $false }
        else { throw "새11.01 로컬 서버 식별과 일치하지 않습니다: ${rootExePath}. 현재 NetstormRoot를 빌드한 R.exe가 필요합니다." }
    }
    if (-not $rootExists -and -not ($DryRun -and $buildNeeded -and -not $NoBuild)) { throw "새 로컬 서버를 찾을 수 없습니다: ${rootExePath}. NetstormCpp를 빌드하거나 지정한 클론 실행 파일 옆에 새 R.exe를 두세요." }

    # 4) 전체 항목 목록을 조립한다. 순서는 실행 파일, 런타임 DLL, 배치 파일, 안내문, 라이선스, 게임 데이터이다.
    $items = New-Object System.Collections.Generic.List[object]
    $runtimePlan = @()
    $exeHash = '(빌드 후 계산)'
    $rootHash = '(빌드 후 계산)'
    if ($rootExists) {
        Add-FileItem -Items $items -Entry ($PackageRootName + '/' + $RootExeName) -Source $rootExePath
        $rootHash = Get-PackageFileHash -FilePath $rootExePath
    }
    if ($exeExists) {
        Add-FileItem -Items $items -Entry ($PackageRootName + '/' + $ExeName) -Source $ExePath
        $exeHash = Get-PackageFileHash -FilePath $ExePath
        if (-not $NoRuntime) {
            $runtimeByName = @{}
            $runtimePrograms = @($ExePath)
            if ($rootExists) { $runtimePrograms += $rootExePath } # DryRun에서 아직 재빌드할 잘못된 옛R의 임포트를 계획에 넣지 않는다.
            # 실제 게임/서버가 각각 가져오는 런타임 목록의 합집합을 만들고 같은 DLL은 한 번만 동봉한다.
            foreach ($program in $runtimePrograms) {
                if (-not (Test-Path -LiteralPath $program -PathType Leaf)) { continue }
                foreach ($dll in @(Get-RuntimeDllPlan -ExeFile $program)) { if (-not $runtimeByName.ContainsKey($dll.Name)) { $runtimeByName[$dll.Name] = $dll } } # 각 실제 임포트 이름의 첫 재배포 경로/버전을 보존한다.
            }
            $runtimePlan = @($runtimeByName.Values | Sort-Object Name)
            # 필요한 런타임 DLL 을 두 실행 파일 옆에 넣는다. 같은 폴더가 DLL 검색 순서의 첫 번째이다.
            foreach ($dll in $runtimePlan) {
                Add-FileItem -Items $items -Entry ($PackageRootName + '/' + $dll.Name) -Source $dll.Path
            }
        }
        # 원본32비트 DLL 대신 Windows10/11 x64용 별도 디코더와 LGPL 대응 소스를 함께 배포한다.
        $smackerDll = Join-Path (Split-Path -Parent $ExePath) 'NetstormSmacker.dll'
        if (Test-Path -LiteralPath $smackerDll -PathType Leaf) {
            Add-FileItem -Items $items -Entry ($PackageRootName + '/NetstormSmacker.dll') -Source $smackerDll
            $smackerSource = Join-Path $PSScriptRoot 'third_party/libsmacker'
            # libsmacker의 소스와 라이선스, 출처 자료를 배포판에 담는다.
            foreach ($sourceName in @('smacker.c', 'smacker.h', 'smk_malloc.h', 'COPYING', 'README', 'CMakeLists.txt', 'README.ko.md', 'provenance.json')) {
                Add-FileItem -Items $items -Entry ($PackageRootName + '/third-party/libsmacker/' + $sourceName) -Source (Join-Path $smackerSource $sourceName)
            } # 상류 소스/라이선스와 독립 재빌드 자료를 빠짐없이 넣는다.
        }
    }
    Add-TextItem -Items $items -Entry ($PackageRootName + '/Netstorm.bat') -Text (New-LauncherText -WindowMode $true) -UseBom $false
    Add-TextItem -Items $items -Entry ($PackageRootName + '/Netstorm-SavedMode.bat') -Text (New-LauncherText -WindowMode $false) -UseBom $false
    Add-TextItem -Items $items -Entry ($PackageRootName + '/README.txt') -Text (New-ReadmeText) -UseBom $true
    $licensePath = Join-Path $RepoRoot 'LICENSE'
    if (Test-Path -LiteralPath $licensePath -PathType Leaf) {
        Add-FileItem -Items $items -Entry ($PackageRootName + '/LICENSE.txt') -Source $licensePath
    }
    # 7차 FSR 1.0: 실행 파일에 AMD 공식 셰이더 헤더가 들어 있으므로 MIT 라이선스와 출처 자료를 third-party\fsr1 에 함께 둔다. (2026-11-06 신규)
    $fsrSource = Join-Path $PSScriptRoot 'third_party/fsr1'
    # FSR 1.0의 라이선스와 셰이더 원본을 배포판에 담는다.
    foreach ($fsrName in @('LICENSE.txt', 'README.ko.md', 'ffx_a.h', 'ffx_fsr1.h')) {
        $fsrFile = Join-Path $fsrSource $fsrName
        if (-not (Test-Path -LiteralPath $fsrFile -PathType Leaf)) { throw "FSR 1.0 자료를 찾을 수 없습니다: ${fsrFile}" }
        Add-FileItem -Items $items -Entry ($PackageRootName + '/third-party/fsr1/' + $fsrName) -Source $fsrFile
    }
    # 16차 FSR 3.1: 서명된 DLL은 실행 파일 옆에, 라이선스와 출처는 third-party\fidelityfx-sdk 에 둔다. DLL이 없는 소스 배포본에서 만들면 빼고 게임은 FSR 1.0을 쓴다. (2026-12-31 CP1607 신규)
    $ffxSource = Join-Path $PSScriptRoot 'third_party/fidelityfx-sdk'
    $ffxDll = Join-Path $ffxSource 'amd_fidelityfx_dx12.dll'
    if (Test-Path -LiteralPath $ffxDll -PathType Leaf) {
        $ffxSignature = Get-AuthenticodeSignature -LiteralPath $ffxDll
        if ($ffxSignature.Status -ne 'Valid' -or $ffxSignature.SignerCertificate.Subject -notlike '*Advanced Micro Devices*') { throw "FSR 3.1 DLL의 AMD 서명이 유효하지 않습니다: ${ffxDll}" }
        Add-FileItem -Items $items -Entry ($PackageRootName + '/amd_fidelityfx_dx12.dll') -Source $ffxDll
        # 라이선스와 출처 설명을 함께 담는다.
        foreach ($ffxName in @('LICENSE.txt', 'README.ko.md')) { Add-FileItem -Items $items -Entry ($PackageRootName + '/third-party/fidelityfx-sdk/' + $ffxName) -Source (Join-Path $ffxSource $ffxName) }
    } else { Write-Warning 'FSR 3.1 DLL이 없어 배포본에서 뺍니다. 게임은 FSR 1.0으로 확대합니다.' }
    # 14차 QuickJS: 실행 파일에 QuickJS-ng 엔진이 정적으로 들어 있으므로 MIT 라이선스와 출처 자료를 third-party\quickjs-ng 에 함께 둔다.
    # 엔진 소스 전체는 넣지 않는다(MIT는 저작권·허가 고지 동봉만 요구). 출처 커밋과 파일별 SHA-256은 provenance.json에 있다. (2026-11-11 신규)
    $quickJsSource = Join-Path $PSScriptRoot 'third_party/quickjs-ng'
    # QuickJS-ng의 라이선스와 출처 자료를 배포판에 담는다.
    foreach ($quickJsName in @('LICENSE', 'README.ko.md', 'provenance.json')) {
        $quickJsFile = Join-Path $quickJsSource $quickJsName
        if (-not (Test-Path -LiteralPath $quickJsFile -PathType Leaf)) { throw "QuickJS-ng 자료를 찾을 수 없습니다: ${quickJsFile}" }
        Add-FileItem -Items $items -Entry ($PackageRootName + '/third-party/quickjs-ng/' + $quickJsName) -Source $quickJsFile
    }
    # 18차 향상된 에셋: 게임은 game 폴더 옆의 enhanced\pack-2x 에서 두 배 그림 묶음을 찾는다. 목록에 적힌 파일이 하나라도 없거나 해시가 다르면 배포를 멈춘다. (2026-12-30 CP1594 신규)
    $enhancedRoot = Join-Path $RepoRoot 'assets/enhanced'
    $enhancedManifest = Join-Path $enhancedRoot 'pack-2x/manifest.json'
    if (-not (Test-Path -LiteralPath $enhancedManifest -PathType Leaf)) { throw "향상된 에셋 묶음을 찾을 수 없습니다: ${enhancedManifest}" }
    $enhancedOutputs = @((Get-Content -LiteralPath $enhancedManifest -Raw -Encoding UTF8 | ConvertFrom-Json).outputs)
    Add-FileItem -Items $items -Entry ($PackageRootName + '/enhanced/NOTICE.txt') -Source (Join-Path $enhancedRoot 'NOTICE.txt')
    Add-FileItem -Items $items -Entry ($PackageRootName + '/enhanced/pack-2x/manifest.json') -Source $enhancedManifest
    foreach ($enhancedOutput in $enhancedOutputs) { # 셰이프·커서·GIF 파일을 목록 그대로 넣는다.
        $enhancedFile = Join-Path (Join-Path $enhancedRoot 'pack-2x') $enhancedOutput.path
        if (-not (Test-Path -LiteralPath $enhancedFile -PathType Leaf) -or (Get-PackageFileHash -FilePath $enhancedFile).Replace('-', '').ToLowerInvariant() -ne $enhancedOutput.sha256) { throw "향상된 에셋 파일이 없거나 목록과 다릅니다: ${enhancedFile}" }
        Add-FileItem -Items $items -Entry ($PackageRootName + '/enhanced/pack-2x/' + $enhancedOutput.path) -Source $enhancedFile
    }
    Add-ModdingItems -Items $items # MOD 실행 자산/예제와 전체 라이선스는 기본 게임 데이터와 별개로 명시 수집한다.
    # 공통 JSON의 일반/굵은 한국어 글꼴과 라이선스를 exe 옆 fonts/에 넣는다. 글꼴 바이트는 exe에 내장하지 않는다.
    $fontsDir = Join-Path $RepoRoot 'fonts'
    foreach ($koreanFontName in @($KoreanFontSettings.regular, $KoreanFontSettings.bold, $KoreanFontSettings.license)) { # 실제 두 굵기와 허가 문서가 모두 있어야 배포한다.
        $koreanFontPath = Join-Path $fontsDir $koreanFontName
        if (-not (Test-Path -LiteralPath $koreanFontPath -PathType Leaf)) { throw "한국어 글꼴 자료를 찾을 수 없습니다: ${koreanFontPath}" }
        Add-FileItem -Items $items -Entry ($PackageRootName + '/fonts/' + $koreanFontName) -Source $koreanFontPath
    }
    # 11차 일본어: Noto Sans JP 글꼴(가장 새 NotoSansJP*.ttf 하나)과 라이선스, 일본어 번역표를 exe 옆 fonts\, lang\ 에 넣는다. 글꼴은 exe에 내장하지 않는다. (2026-11-11 신규)
    $japaneseFonts = @(Get-ChildItem -LiteralPath $fontsDir -Filter 'NotoSansJP*.ttf' -File -ErrorAction SilentlyContinue | Sort-Object Name)
    if (-not $japaneseFonts.Count) { throw "일본어 글꼴(NotoSansJP*.ttf)을 찾을 수 없습니다: ${fontsDir}" }
    $japaneseFont = $japaneseFonts[$japaneseFonts.Count - 1]
    Add-FileItem -Items $items -Entry ($PackageRootName + '/fonts/' + $japaneseFont.Name) -Source $japaneseFont.FullName
    $japaneseLicense = Join-Path $fontsDir 'NotoSansJP-License.txt'
    if (-not (Test-Path -LiteralPath $japaneseLicense -PathType Leaf)) { throw "일본어 글꼴 라이선스를 찾을 수 없습니다: ${japaneseLicense}" }
    Add-FileItem -Items $items -Entry ($PackageRootName + '/fonts/NotoSansJP-License.txt') -Source $japaneseLicense
    $japaneseTable = Join-Path $RepoRoot 'assets\lang\japanese\xlat.japanese'
    if (-not (Test-Path -LiteralPath $japaneseTable -PathType Leaf)) { throw "일본어 번역표를 찾을 수 없습니다: ${japaneseTable}" }
    Add-FileItem -Items $items -Entry ($PackageRootName + '/lang/japanese/xlat.japanese') -Source $japaneseTable
    $koreanTable = Join-Path $RepoRoot 'assets\lang\korean\xlat.korean'
    if (-not (Test-Path -LiteralPath $koreanTable -PathType Leaf)) { throw "한국어 번역표를 찾을 수 없습니다: ${koreanTable}" }
    Add-FileItem -Items $items -Entry ($PackageRootName + '/lang/korean/xlat.korean') -Source $koreanTable
    # 공통11/공식32본문은원문game자료와분리하며원본파일을덮어쓰지않는다(K1).
    $koreanBodyDirectory = Join-Path $RepoRoot 'assets\lang\korean\d'
    $koreanBodies = @(Get-ChildItem -LiteralPath $koreanBodyDirectory -Filter '*.korean' -File -ErrorAction Stop | Sort-Object Name)
    if ($koreanBodies.Count -ne 43) { throw "공식 한국어 본문 43개가 필요합니다: $($koreanBodies.Count)" }
    foreach ($koreanBody in $koreanBodies) { # 실행파일옆언어namespace로본문만동봉하며AI/SP설정이나BOM을다시쓰지않는다.
        Add-FileItem -Items $items -Entry ($PackageRootName + '/lang/korean/d/' + $koreanBody.Name) -Source $koreanBody.FullName
    }
    # 일본어는번역된공식본문만같은namespace에넣고미번역본문은기존영어대체를유지한다.
    $japaneseBodyDirectory = Join-Path $RepoRoot 'assets\lang\japanese\d'
    if (Test-Path -LiteralPath $japaneseBodyDirectory -PathType Container) {
        $japaneseBodies = @(Get-ChildItem -LiteralPath $japaneseBodyDirectory -Filter '*.japanese' -File -ErrorAction Stop | Sort-Object Name) # 번역완료파일만열거한다.
        $officialBodyStems = @($koreanBodies | ForEach-Object { $_.BaseName }) # 한국어와같은43공식stem을사용해사용자맵을배포번들로혼합하지않는다.
        foreach ($japaneseBody in $japaneseBodies) { # 원문수치/명령/BOM을바꾸지않고해당읽기전용언어번들에복사한다.
            if ($japaneseBody.BaseName -notin $officialBodyStems) { throw "미등록 일본어 본문: $($japaneseBody.Name)" }
            Add-FileItem -Items $items -Entry ($PackageRootName + '/lang/japanese/d/' + $japaneseBody.Name) -Source $japaneseBody.FullName
        }
    }

    # 검증된 유럽어 공통 자산은 원본 TAFF의 시험 자료를 덮어쓰지 않고 별도 namespace로 배포한다.
    foreach ($europeanLanguage in @('german', 'french', 'spanish')) {
        $europeanDirectory = Join-Path $RepoRoot ('assets\lang\' + $europeanLanguage) # 공통 UTF-8 번들의 원천이다.
        $europeanBodies = @(Get-ChildItem -LiteralPath (Join-Path $europeanDirectory 'd') -Filter ('*.' + $europeanLanguage) -File -ErrorAction Stop) # 공식 본문만 선택한다.
        if ($europeanBodies.Count -ne 43) { throw "공식 $europeanLanguage 본문 43개가 필요합니다." }
        foreach ($europeanBody in $europeanBodies) { # 기존 공식 stem/명령/초기값을 보존한 번들을 바이트 그대로 복사한다.
            if ($europeanBody.BaseName -notin $officialBodyStems) { throw "미등록 유럽어 본문: $($europeanBody.Name)" }
            Add-FileItem -Items $items -Entry ($PackageRootName + '/lang/' + $europeanLanguage + '/d/' + $europeanBody.Name) -Source $europeanBody.FullName
        }
        foreach ($europeanMetadata in @(('xlat.' + $europeanLanguage), 'ui.json', 'provenance.json')) { # 번역표와 출처/추가 UI를 함께 보존한다.
            Add-FileItem -Items $items -Entry ($PackageRootName + '/lang/' + $europeanLanguage + '/' + $europeanMetadata) -Source (Join-Path $europeanDirectory $europeanMetadata)
        }
    }

    # 세 서버 페이지는 사용자가 지정한 게임 원천에 있으면 보존하고, 없으면 클론의 호환 콘텐츠를 동봉한다.
    foreach ($serverPageName in @('Admin.server', 'Update.server', 'Guild.server')) {
        $serverPageSource = Join-Path $GameSource $serverPageName # 명시한 원천의 사용자 페이지가 배포 기본본보다 우선한다.
        if (-not (Test-Path -LiteralPath $serverPageSource -PathType Leaf)) { $serverPageSource = Join-Path $CppRoot ('assets\server\' + $serverPageName) }
        if (-not (Test-Path -LiteralPath $serverPageSource -PathType Leaf)) { throw "로컬 서버 페이지를 찾을 수 없습니다: ${serverPageSource}" }
        Add-FileItem -Items $items -Entry ($PackageRootName + '/' + $GameFolderName + '/' + $serverPageName) -Source $serverPageSource
        Write-Host ('서버 페이지   : {0}/{1} <- {2}' -f $GameFolderName, $serverPageName, $serverPageSource) # DryRun에서도 세 실제 원천과 압축 내부 reader 위치를 확인할 수 있게 한다.
    }

    # BUILD_INFO.txt 는 게임 항목을 포함한 전체 수를 알아야 해서 게임 항목을 더한 뒤 마지막에 만든다.
    $gameBytes = [long]0
    # 게임 데이터 항목을 전체 목록에 옮기면서 크기를 합산한다.
    foreach ($item in $game.Items) {
        $items.Add($item)
        $gameBytes += $item.Length
    }
    foreach ($item in $movies.Items) { $items.Add($item) } # 원본 CD 전용 동작과 다른 배포 편의로 같은 영상을 설치 경로에 둔다.
    $sourceLabel = $GameSource
    if ($GameSource.StartsWith($RepoRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        $sourceLabel = $GameSource.Substring($RepoRoot.Length).TrimStart('\', '/')
    }
    $infoLines = New-Object System.Collections.Generic.List[string]
    $infoLines.Add('NetStorm Reborn - cpppj distribution')
    $infoLines.Add(('Created      : {0:yyyy-MM-dd HH:mm:ss}' -f $startedAt))
    $infoLines.Add('Source commit: ' + (Get-GitSummary))
    if ($exeExists) {
        $exeInfo = Get-Item -LiteralPath $ExePath
        $infoLines.Add(('Executable   : {0}  {1:N0} bytes  built {2:yyyy-MM-dd HH:mm:ss}' -f $ExeName, $exeInfo.Length, $exeInfo.LastWriteTime))
        $infoLines.Add('Executable SHA256: ' + $exeHash)
    }
    if ($rootExists) {
        $rootInfo = Get-Item -LiteralPath $rootExePath
        $infoLines.Add(('Root server  : {0}  {1:N0} bytes  built {2:yyyy-MM-dd HH:mm:ss}' -f $RootExeName, $rootInfo.Length, $rootInfo.LastWriteTime))
        $infoLines.Add('Root server SHA256: ' + $rootHash)
    }
    $infoLines.Add(('Game data    : original 10.78 files from "{0}"  ({1} files, {2:N0} bytes, {3} excluded)' -f $sourceLabel, $game.Items.Count, $gameBytes, $game.Skipped.Count))
    $infoLines.Add(('인트로 영상  : "{0}" ({1} SMK), 원본 CD 파일을 game\MOVIE에 동봉' -f $movies.Source, $movies.Items.Count))
    foreach ($item in $movies.Items) { $infoLines.Add(('영상 SHA256  : {0}  {1}' -f $item.Entry, (Get-PackageFileHash -FilePath $item.Source))) } # 동봉 파일의 출처/원문 바이트를 사용자가 확인할 수 있게 기록한다.
    # 동봉한 런타임 DLL 마다 버전과 출처를 적는다.
    foreach ($dll in $runtimePlan) {
        $infoLines.Add(('Runtime      : {0}  {1}  ({2})' -f $dll.Name, $dll.Version, $dll.Origin))
    }
    if ($NoRuntime) { $infoLines.Add('Runtime      : not bundled (-NoRuntime)') }
    # 14차: 실행 파일에 정적으로 넣은 QuickJS-ng 엔진의 고정 릴리스와 커밋을 provenance.json에서 읽어 적는다(문서와 어긋나지 않게). (2026-11-11 신규)
    $quickJsProvenance = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'third_party/quickjs-ng/provenance.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $infoLines.Add(('Script engine: QuickJS-ng {0} (commit {1}), static in {2}, MIT (third-party\quickjs-ng\)' -f $quickJsProvenance.release, $quickJsProvenance.commit, $ExeName))
    $infoLines.Add('Mods         : API 0.1.0; optional single-player/local TCP LAN-v1; frozen config/seed/local faults; next settings only')
    $infoLines.Add('Mod assets   : modding/v0 (trusted API/math/Acorn; complete math licenses); third-party/acorn; examples/modding (not auto-installed)')
    Add-TextItem -Items $items -Entry ($PackageRootName + '/BUILD_INFO.txt') -Text ((($infoLines -join "`r`n")) + "`r`n") -UseBom $true

    $totalBytes = [long]0
    # 압축 전 전체 크기를 합산한다.
    foreach ($item in $items) { $totalBytes += $item.Length }

    # 5) DryRun 이면 계획만 출력하고 끝낸다.
    Write-Host ''
    Write-Host ('저장 위치      : ' + $zipPath)
    Write-Host ('실행 파일      : ' + $ExePath)
    Write-Host ('새 로컬 서버   : ' + $rootExePath)
    Write-Host ('게임 데이터 원천: ' + $GameSource)
    # 동봉할 런타임 DLL 을 출처와 함께 보여 준다.
    foreach ($dll in $runtimePlan) {
        Write-Host ('런타임 DLL     : {0}  {1}  ({2})' -f $dll.Name, $dll.Version, $dll.Origin)
    }
    Write-Host ('항목 {0}개, 압축 전 {1}' -f $items.Count, (Format-Size $totalBytes))
    Write-Host ('제외한 파일 {0}개' -f $game.Skipped.Count)
    # 제외한 파일을 모두 보여 주면 길어서 앞 10개만 보여 준다.
    foreach ($skippedName in ($game.Skipped | Select-Object -First 10)) {
        Write-Host ('  - ' + $skippedName)
    }
    if ($DryRun) {
        Write-Host ''
        Write-Host '[DryRun] 압축파일을 만들지 않았습니다.'
        exit 0
    }

    # 6) 임시 파일로 압축하고 검증한 뒤 최종 이름으로 옮긴다. 검증 실패 시 기존 파일을 건드리지 않는다.
    $zipDir = [System.IO.Path]::GetDirectoryName($zipPath)
    if (-not (Test-Path -LiteralPath $zipDir -PathType Container)) {
        New-Item -ItemType Directory -Path $zipDir -Force | Out-Null
    }
    $partialPath = $zipPath + '.partial'
    Write-Host ''
    Write-Host '압축 중입니다...'
    Write-ZipPackage -Items $items -PartialPath $partialPath
    $problems = @(Test-ZipPackage -Items $items -ZipPath $partialPath)
    if ($problems.Count -gt 0) {
        # 검증에서 나온 문제를 모두 보여 준 뒤 실패로 처리한다.
        foreach ($problem in $problems) { Write-Host ('  ! ' + $problem) -ForegroundColor Red }
        throw '만든 압축파일의 검증에 실패했습니다.'
    }
    Move-Item -LiteralPath $partialPath -Destination $zipPath -Force
    $partialPath = $null

    $zipSize = (Get-Item -LiteralPath $zipPath).Length
    $elapsed = (Get-Date) - $startedAt
    Write-Host ''
    Write-Host ('완료: {0}' -f $zipPath) -ForegroundColor Green
    Write-Host ('  압축 파일 {0} (압축 전 {1}), 항목 {2}개, 소요 {3:N0}초' -f (Format-Size $zipSize), (Format-Size $totalBytes), $items.Count, $elapsed.TotalSeconds)
} catch {
    Write-Host ('오류: ' + $_.Exception.Message) -ForegroundColor Red
    $exitCode = 1
} finally {
    # 실패했거나 중단됐을 때 남은 임시 파일을 지운다.
    if ($partialPath -and (Test-Path -LiteralPath $partialPath)) {
        Remove-Item -LiteralPath $partialPath -Force -ErrorAction SilentlyContinue
    }
}
exit $exitCode
