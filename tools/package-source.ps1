<#
.SYNOPSIS
    모든 서브프로젝트의 소스·문서·개발 도구·빌드 에셋을 빈 디렉토리에 배치한다.
.DESCRIPTION
    저장소의 현재 파일을 사용하므로 Git 미추적 소스도 포함한다. Git이나 개발 SDK는 필요 없다.
    원본 설치본, 실행 바이너리, 빌드 출력, 작업 캡처, 의존성 캐시는 제외한다.
    CD 인트로 두 개는 닷넷 빌드 입력이므로 assets/game-data/MOVIE로 복사한다.
    기존 대상 파일을 덮어쓰거나 삭제하지 않는다. Windows PowerShell 5.1 이상에서 실행한다.
.EXAMPLE
    .\package-source.bat "D:\배포\NetstormReborn-source"
.EXAMPLE
    .\package-source.bat -DryRun
#>
[CmdletBinding()]
param(
    # 비어 있으면 콘솔에서 입력받는 배포본 저장 디렉토리다. 상대 경로는 호출한 위치를 기준으로 한다.
    [Parameter(Position = 0)]
    [string] $OutputDirectory,
    # 복사/일반 파일 내용 읽기 없이 경로·확장자로 예상 수량을 확인한다. 실행 헤더 판별은 실제 배포 때 한다.
    [switch] $DryRun
)

# 정의되지 않은 변수와 파일 접근 오류가 불완전한 배포본을 성공으로 표시하지 못하게 한다.
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
# 배치와 PowerShell 5.1 모두 한국어 안내를 UTF-8로 출력한다.
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
[Console]::InputEncoding = New-Object System.Text.UTF8Encoding($false) # 리디렉션한 한글 경로도 콘솔 입력과 같은 UTF-8로 읽는다.
# 배포 스크립트가 있는 tools의 부모를 원천으로 삼아 실행 위치에 의존하지 않는다.
$SourceRoot = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot)).TrimEnd('\', '/')
# Windows 파일 이름과 경로를 대소문자 구별 없이 비교한다.
$PathComparison = [StringComparison]::OrdinalIgnoreCase
# 폴더 자체가 실행 파일·설치 기록·사용자 캡처 자료인 최상위 경로다.
$ExcludedRootPattern = '^(originals|originalCD|originalPatches|original\d[^/]*|playingVideos|screenShots)(/|$)'
# 어느 깊이에서도 제외할 빌드·복원 가능한 의존성·IDE·시험 출력 디렉토리다.
# tools/build-*-oracle 같은 소스 폴더는 build-*라는 이름만으로 제외하지 않는다.
$ExcludedDirectoryNames = @(
    '.git', '.svn', '.hg', '.vs', '.idea', '.claude', '.codex',
    'node_modules', 'vcpkg_installed', '_deps', '.venv', 'venv', '__pycache__',
    '.pytest_cache', '.mypy_cache', '.ruff_cache', '.cache', '.nuget', '.npm',
    'build', 'bin', 'obj', 'out', 'dist', 'publish', 'Debug', 'Release',
    'CMakeFiles', 'TestResults', 'test-results', 'playwright-report', 'coverage'
)
# 확장자가 없는 ELF/Mach-O도 별도 검사하며, 아래 파일 형식은 경로에 관계없이 제외한다.
# .bin·.dat·.tarc·.shp·.mus 등 실행 에셋/고정 검사 자료는 확장자로 일괄 제외하지 않는다.
$ExcludedExtensions = @(
    '.exe', '.dll', '.com', '.scr', '.msi', '.msp', '.msix', '.appx', '.appimage',
    '.o', '.obj', '.a', '.lib', '.so', '.dylib', '.wasm', '.pdb', '.ilk', '.exp',
    '.pch', '.gch', '.res', '.idb', '.ipch', '.tlog', '.nupkg', '.snupkg', '.xnb',
    '.pyc', '.pyo', '.class', '.jar', '.log', '.stackdump', '.dmp', '.core',
    '.zip', '.7z', '.rar', '.tar', '.gz', '.xz', '.bz2', '.iso', '.cab',
    '.gpr', '.id0', '.id1', '.id2', '.i64', '.dd32', '.dd64', '.suo', '.user', '.tmp'
)
# 작업 화면/녹화는 에셋 경로 밖에서 제외한다. SMK는 아래 지정한 빌드용 인트로만 허용한다.
$MediaExtensions = @(
    '.png', '.bmp', '.gif', '.jpg', '.jpeg', '.webp', '.tif', '.tiff', '.avif',
    '.mp4', '.mkv', '.avi', '.mov', '.webm', '.wmv', '.smk', '.mp3', '.wav', '.ogg', '.flac', '.m4a'
)
# 그래픽·음향·아이콘을 캡처 자료와 구별하기 위한 실제 제품 입력 경로다.
$AssetPathPattern = '^(assets/|fonts/|webpj/www/data/|cpppj/src/app/|elecpj/app/[^/]+$)'
# 로컬 캐시, 자동 생성 빌드 장부와 이 스크립트가 이전에 만든 배포 장부는 다시 배포하지 않는다.
$ExcludedFileNames = @(
    'CMakeCache.txt', 'CMakeUserPresets.json', 'cmake_install.cmake', 'compile_commands.json',
    'build.ninja', '.ninja_deps', '.ninja_log', '.eslintcache', '.DS_Store', 'Thumbs.db', 'desktop.ini',
    'SOURCE_DISTRIBUTION.json'
)
# extracted 아래의 관찰 사본에는 원본 데이터와 실행 상태가 반복되므로 소스/문서 형식만 남긴다.
# 디컴파일 코드·자체 임시 도구·기록 JSON은 유지하고, 필요한 제품 에셋은 정식 assets 경로에서 가져온다.
$ScratchTextExtensions = @(
    '.c', '.cpp', '.cc', '.cxx', '.h', '.hpp', '.hxx', '.inc', '.cs', '.java', '.py', '.ps1', '.psm1', '.psd1', '.sh', '.bat', '.cmd',
    '.js', '.mjs', '.cjs', '.ts', '.tsx', '.jsx', '.html', '.css', '.scss', '.json', '.jsonl', '.md', '.txt',
    '.tsv', '.csv', '.yaml', '.yml', '.toml', '.ini', '.cfg', '.xml', '.props', '.targets', '.csproj', '.sln',
    '.cmake', '.rc', '.manifest', '.patch', '.diff', '.rst', '.asm', '.s', '.def', '.resx', '.properties'
)
# 필수 빌드 입력의 누락은 복사 전에 검출한다. 배포에서 실행 파일은 요구하지 않는다.
$RequiredEntries = @(
    'AGENTS.md', 'README.md', 'PREPARE.ps1', 'PREPARE.sh',
    'package-source.bat', 'tools/package-source.ps1', 'docs/source-distribution.md',
    'cpppj/CMakeLists.txt', 'cpppj/build-cpppj.ps1', 'cpppj/src/app/Loading-147.bmp',
    'dotnetpj/Netstorm.sln', 'dotnetpj/build-smacker.ps1', 'analyzeManager/AnalyzeManager.csproj',
    'webpj/package.json', 'webpj/package-lock.json', 'elecpj/package.json', 'elecpj/package-lock.json',
    'assets/Netstorm.ico', 'assets/game-data/netstorm.tarc',
    'assets/game-data/d/_shapes.shp', 'assets/game-data/d/GIFCLOUD.COL',
    'fonts/Galmuri11Bitmap-Regular-2.40.4.ttf', 'fonts/Galmuri11Bitmap-Bold-2.40.4.ttf',
    'fonts/Galmuri11-LICENSE.txt', 'cpppj/third_party/libsmacker/smacker.c',
    'cpppj/third_party/quickjs-ng/quickjs.c', 'cpppj/third_party/fsr1/ffx_fsr1.h',
    'webpj/www/data/manifest.json'
)
# 기존 CD 전체가 아닌 빌드 필수 인트로만 관리 에셋 경로에 넣는다.
$IntroNames = @('englishintro2x.smk', 'germanintro2x.smk')

# 실행 파일의 머리말을 읽어 확장자가 없거나 바뀐 PE·ELF·Mach-O도 배포에서 제외한다.
function Test-ExecutableContent {
    param([string] $FilePath) # 검사할 실제 파일의 절대 경로다.
    $stream = [IO.File]::OpenRead($FilePath) # 머리말만 읽고 즉시 닫을 파일 스트림이다.
    try {
        $header = New-Object byte[] 4 # 실행 형식 판정에 필요한 첫 네 바이트다.
        $count = $stream.Read($header, 0, $header.Length) # 아주 짧은 텍스트 파일은 있는 바이트만 검사한다.
        if ($count -lt 2) { return $false }
        if ($header[0] -eq 0x4d -and $header[1] -eq 0x5a) { return $true }
        if ($count -lt 4) { return $false }
        $magic = [BitConverter]::ToString($header) # 플랫폼별 실행 형식의 고정 머리말과 비교할 값이다.
        return $magic -in @('7F-45-4C-46', 'FE-ED-FA-CE', 'CE-FA-ED-FE', 'FE-ED-FA-CF', 'CF-FA-ED-FE', 'CA-FE-BA-BE', 'BE-BA-FE-CA', 'CA-FE-BA-BF', 'BF-BA-FE-CA')
    } finally {
        $stream.Dispose()
    }
}

# 심볼릭 링크/junction인 경로를 거절한다. 원천 밖 유출과 순환 탐색, 출력 경로 우회를 막는다.
function Assert-NoReparseAncestor {
    param([string] $Path) # 존재하지 않는 대상이라도 부모까지 검사할 절대 경로다.
    $cursor = $Path # 파일 시스템 루트에 닿을 때까지 부모로 이동할 현재 경로다.
    # 경로를 구성하는 각 기존 디렉토리에 링크가 있는지 확인한다.
    while ($cursor) {
        if (Test-Path -LiteralPath $cursor) {
            $entry = Get-Item -LiteralPath $cursor -Force # 숨김 디렉토리도 같은 규칙으로 검사한다.
            if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "링크 또는 junction을 경유하는 경로는 사용할 수 없습니다: $cursor"
            }
        }
        $cursor = Split-Path -Parent $cursor
    }
}

# 파일을 바이트 그대로 복사하고 원천·사본의 SHA-256이 같은지 확인해 배포 장부 행을 반환한다.
function Copy-DistributionEntry {
    param(
        [object] $Entry, # 원천 절대 경로와 배포 상대 경로·원천 상대 경로를 담은 계획 행이다.
        [string] $DestinationRoot # 이미 비어 있음을 확인한 배포 루트다.
    )
    $target = Join-Path $DestinationRoot $Entry.Path # 계획의 상대 경로를 유지할 사본 위치다.
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
    $sourceHash = (Get-FileHash -LiteralPath $Entry.FullName -Algorithm SHA256).Hash # 복사 전 원천의 무결성 값이다.
    [IO.File]::Copy($Entry.FullName, $target, $false)
    $targetHash = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash # 복사 오류/작업 중 원천 변경을 검출할 사본 값이다.
    if ($sourceHash -ne $targetHash) { throw "복사한 파일의 SHA-256이 다릅니다: $($Entry.Path)" }
    return [ordered]@{ path = $Entry.Path; source = $Entry.Source; bytes = (Get-Item -LiteralPath $target).Length; sha256 = $targetHash }
}

try {
    if (-not $DryRun -and [string]::IsNullOrWhiteSpace($OutputDirectory)) {
        $OutputDirectory = Read-Host '소스코드 배포판을 저장할 디렉토리 경로 (빈 값: 취소)'
        if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
            Write-Host '취소했습니다.'
            exit 0
        }
    }
    # 경로를 셸 명령으로 해석하지 않고 .NET 파일 API에 문자열 그대로 전달한다.
    $Destination = $null # 미리 보기에서는 출력 경로 없이도 파일 계획을 확인할 수 있다.
    if (-not [string]::IsNullOrWhiteSpace($OutputDirectory)) {
        $inputPath = [Environment]::ExpandEnvironmentVariables($OutputDirectory.Trim().Trim('"')) # 탐색기의 경로 복사와 환경 변수를 지원한다.
        if (-not [IO.Path]::IsPathRooted($inputPath)) { $inputPath = Join-Path (Get-Location).ProviderPath $inputPath }
        $fullDestination = [IO.Path]::GetFullPath($inputPath) # 드라이브/공유 루트를 다듬기 전에 구별할 절대 경로다.
        if ($fullDestination.TrimEnd('\', '/') -eq [IO.Path]::GetPathRoot($fullDestination).TrimEnd('\', '/')) {
            throw '드라이브 또는 공유 루트 대신 그 아래 새 디렉토리를 지정하세요.'
        }
        $Destination = $fullDestination.TrimEnd('\', '/')
        # 원천 내부/동일/상위 폴더에는 출력하지 않아 재귀 복사와 원천 덮어쓰기를 막는다.
        if ($Destination.Equals($SourceRoot, $PathComparison) -or
            $Destination.StartsWith($SourceRoot + '\', $PathComparison) -or
            $SourceRoot.StartsWith($Destination + '\', $PathComparison)) {
            throw '저장소와 분리된 새 디렉토리를 지정하세요. 저장소 내부·자체·상위 경로는 사용할 수 없습니다.'
        }
        Assert-NoReparseAncestor $Destination
        if (Test-Path -LiteralPath $Destination) {
            if (-not (Test-Path -LiteralPath $Destination -PathType Container)) { throw '저장 위치가 디렉토리가 아닙니다.' }
            if (@(Get-ChildItem -LiteralPath $Destination -Force | Select-Object -First 1).Count -ne 0) {
                throw '대상 디렉토리가 비어 있지 않습니다. 새 디렉토리 또는 빈 디렉토리를 지정하세요.'
            }
        }
    }
    Assert-NoReparseAncestor $SourceRoot
    # SDK와 대용량 원본 없이도 계획을 만들되 제품별 필수 입력은 빠짐없이 확인한다.
    foreach ($required in $RequiredEntries) {
        if (-not (Test-Path -LiteralPath (Join-Path $SourceRoot $required) -PathType Leaf)) {
            throw "필수 소스/빌드 에셋이 없습니다: $required"
        }
    }

    $plan = New-Object 'System.Collections.Generic.List[object]' # 사본 경로·원천 경로를 저장할 복사 계획이다.
    $selectedPaths = @{} # 필수 입력/인트로 존재 조회를 전체 계획 반복 검색 없이 처리할 상대 경로 집합이다.
    $pending = New-Object 'System.Collections.Generic.Stack[System.IO.DirectoryInfo]' # 링크를 따라가지 않는 반복 탐색 스택이다.
    $pending.Push((New-Object IO.DirectoryInfo($SourceRoot)))
    $skippedLinks = 0 # 배포에서 제외한 링크 수를 안내해 필요한 입력의 누락을 드러낸다.
    $visitedEntries = 0 # 대용량 관찰 자료의 탐색 진행을 출력할 처리 항목 수다.
    Write-Host '소스·문서·도구·에셋 목록을 확인하고 있습니다...'
    # 모든 실제 소스 파일을 탐색한다. Git ignore/추적 여부는 포함 여부에 영향을 주지 않는다.
    while ($pending.Count -gt 0) {
        $directory = $pending.Pop() # 다음으로 조사할 실제 디렉토리다.
        # 하위 항목별로 출력/바이너리/캡처 여부를 판정한다.
        foreach ($entry in $directory.GetFileSystemInfos()) {
            $visitedEntries++
            if ($visitedEntries % 25000 -eq 0) { Write-Host ('목록 확인: {0:N0}개 항목 / 포함 예정: {1:N0}개 파일' -f $visitedEntries, $plan.Count) }
            $relative = $entry.FullName.Substring($SourceRoot.Length + 1).Replace('\', '/') # 배포 장부에서도 쓰는 정규화 상대 경로다.
            if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { $skippedLinks++; continue }
            if ($relative -match $ExcludedRootPattern) { continue }
            if (($entry.Attributes -band [IO.FileAttributes]::Directory) -ne 0) {
                if ($entry.Name -in $ExcludedDirectoryNames -or $entry.Name -like 'test-results-*' -or
                    $entry.Name -like '*.rep' -or $entry.Name -like '*.app' -or
                    (Test-Path -LiteralPath (Join-Path $entry.FullName 'CMakeCache.txt') -PathType Leaf)) { continue }
                $pending.Push($entry)
                continue
            }
            if ($entry.Extension -in $ExcludedExtensions -or $entry.Name -in $ExcludedFileNames -or
                $entry.Name -like '*.so.*' -or $entry.Name -like '*.lock~' -or $entry.Name -like '*~' -or
                $entry.Name -like '*.bundle.*' -or $entry.Name -like '*.tsbuildinfo' -or
                $entry.Name -like '*hjowx3d*.ps1') { continue }
            if ($entry.Extension -in $MediaExtensions -and $relative -notmatch $AssetPathPattern) { continue }
            if ($relative -match '(^|/)extracted/' -and $entry.Extension -notin $ScratchTextExtensions -and
                $entry.Name -notmatch '^(README|LICENSE|COPYING|NOTICE)(\..*)?$') { continue }
            if (-not $DryRun -and (Test-ExecutableContent $entry.FullName)) { continue }
            $plan.Add([pscustomobject]@{ Path = $relative; Source = $relative; FullName = $entry.FullName; Bytes = $entry.Length })
            $selectedPaths[$relative] = $true
        }
    }
    # 패치 실행 파일은 제외하되 이 프로젝트에서 작성한 패치 자료 설명서는 유지한다.
    $patchReadme = Join-Path $SourceRoot 'originalPatches/README.md' # 원본 폴더 밖으로부터 선택적으로 포함할 자체 문서다.
    if (Test-Path -LiteralPath $patchReadme -PathType Leaf) {
        Assert-NoReparseAncestor $patchReadme
        $plan.Add([pscustomobject]@{ Path = 'originalPatches/README.md'; Source = 'originalPatches/README.md'; FullName = $patchReadme; Bytes = (Get-Item -LiteralPath $patchReadme).Length })
        $selectedPaths['originalPatches/README.md'] = $true
    }
    # 관리 에셋이 이미 있으면 재배포에도 그대로 쓰고, 처음에는 CD에서 인트로 두 개만 읽는다.
    foreach ($intro in $IntroNames) {
        $relative = 'assets/game-data/MOVIE/' + $intro # 닷넷 빌드가 원본 CD 없이 찾을 수 있는 관리 에셋 위치다.
        if ($selectedPaths.ContainsKey($relative)) { continue }
        $sourceRelative = 'originalCD/MOVIE/' + $intro # 최초 배포에서만 사용하는 읽기 전용 원천이다.
        $sourcePath = Join-Path $SourceRoot $sourceRelative # CD 설치본의 나머지 파일은 탐색/복사하지 않는다.
        if (-not (Test-Path -LiteralPath $sourcePath -PathType Leaf)) { throw "빌드에 필요한 인트로 에셋이 없습니다: $relative 또는 $sourceRelative" }
        Assert-NoReparseAncestor $sourcePath
        if (Test-ExecutableContent $sourcePath) { throw "인트로 에셋에 실행 파일이 들어 있습니다: $sourceRelative" }
        $plan.Add([pscustomobject]@{ Path = $relative; Source = $sourceRelative; FullName = $sourcePath; Bytes = (Get-Item -LiteralPath $sourcePath).Length })
        $selectedPaths[$relative] = $true
    }
    # 필수 입력이 링크/제외 규칙 때문에 빠졌다면 복사를 시작하지 않는다.
    foreach ($required in $RequiredEntries) {
        if (-not $selectedPaths.ContainsKey($required)) { throw "필수 입력이 배포에서 제외됐습니다: $required" }
    }
    $orderedPlan = @($plan | Sort-Object Path) # 동일 작업 트리에서는 같은 순서로 장부를 작성한다.
    $totalBytes = ($plan | Measure-Object -Property Bytes -Sum).Sum # 복사 예정 용량을 바이트 단위로 합산한다.
    Write-Host ('포함: {0:N0}개 파일, {1:N1} MiB / 링크 제외: {2:N0}개' -f $plan.Count, ($totalBytes / 1MB), $skippedLinks)
    # 미리 보기에서는 최상위 폴더별 수량으로 네 프로젝트와 도구/자료의 포함을 확인한다.
    if ($DryRun) {
        $orderedPlan | Group-Object { ($_.Path -split '/')[0] } | Sort-Object Name | ForEach-Object { Write-Host ('  {0}: {1:N0}' -f $_.Name, $_.Count) }
        Write-Host '미리 보기 완료. 파일을 만들거나 복사하지 않았습니다.'
        Write-Host '미리 보기는 경로·확장자 기준 예상입니다. 위장한 실행 파일의 헤더 판별은 실제 배포 때 수행합니다.'
        exit 0
    }
    [void][IO.Directory]::CreateDirectory($Destination)
    $manifest = New-Object 'System.Collections.Generic.List[object]' # 복사와 SHA-256 검증을 마친 파일별 장부다.
    $copied = 0 # 긴 복사에서 콘솔 진행률을 갱신할 완료 파일 수다.
    # 계획한 파일을 하나씩 복사하고 무결성을 확인한다. 실패 시 완료 장부를 만들지 않는다.
    foreach ($item in $orderedPlan) {
        $manifest.Add((Copy-DistributionEntry $item $Destination))
        $copied++
        if ($copied % 500 -eq 0) { Write-Host ('복사·검증: {0:N0}/{1:N0}' -f $copied, $plan.Count) }
    }
    $metadata = [ordered]@{
        format = 1
        createdUtc = [DateTime]::UtcNow.ToString('o')
        files = @($manifest.ToArray())
    } # 절대 사용자 경로 없이 배포 상대 경로·출처·크기·해시만 담는 완료 장부다.
    $json = $metadata | ConvertTo-Json -Depth 5 # 문서/도구에서 읽을 UTF-8 JSON 문자열이다.
    [IO.File]::WriteAllText((Join-Path $Destination 'SOURCE_DISTRIBUTION.json'), $json, (New-Object Text.UTF8Encoding($false)))
    Write-Host "소스코드 배포판 생성 완료: $Destination"
    Write-Host '파일별 출처·크기·SHA-256: SOURCE_DISTRIBUTION.json'
    exit 0
} catch {
    [Console]::Error.WriteLine(('소스코드 배포판 생성 실패: ' + $_.Exception.Message))
    [Console]::Error.WriteLine('오류가 나면 대상에 일부 파일이 남을 수 있습니다. 완료 장부가 없는 폴더는 배포하지 마세요.')
    exit 1
}
