# build-cpppj.ps1과 package-cpppj.ps1이 함께 쓰는 CMake·Visual Studio 찾기 함수다.
# 사용법: 이 파일을 점(.)으로 불러온 뒤 Find-CMakeTool, Test-StaleCMakeCache 등을 부른다.
# 두 스크립트가 같은 일을 다르게 하던 것을 합치고 버전 검사와 낡은 캐시 판정을 넣으려고 2027-01-02에 추가했다.

# 'Visual Studio 18 2026' 생성기를 아는 CMake의 최소 버전이다. 이보다 낮으면 2026이 있어도 이전 판을 고른다.
$MinCMakeVersion = [version]'4.2'
# cpppj를 빌드할 수 있는 Visual Studio의 최소 주 버전이다(2026 = 18).
$MinVisualStudioMajor = 18

# 지정한 cmake.exe가 최소 버전 이상인지 확인한다. 실행되지 않는 파일도 쓸 수 없는 것으로 본다.
function Test-CMakeVersion([string] $Path) {
    try { $line = [string](& $Path --version | Select-Object -First 1) } catch { return $false }
    return ($line -match '(\d+\.\d+(?:\.\d+)?)' -and [version]$Matches[1] -ge $MinCMakeVersion)
}

# CMakeCache.txt에서 이름이 같은 항목 하나의 값을 읽는다. 파일이나 항목이 없으면 $null이다. 항목의 형식(INTERNAL 등)은 따지지 않는다.
function Get-CMakeCacheValue([string] $CacheFile, [string] $Name) {
    if (-not (Test-Path -LiteralPath $CacheFile -PathType Leaf)) { return $null }
    # 처음 맞는 항목에서 멈춘다. ReadLines는 도중에 멈추면 파일을 연 채로 두어 cmake --fresh가 캐시를 지우지 못하므로 한 번에 읽는다.
    foreach ($line in [IO.File]::ReadAllLines($CacheFile)) {
        if ($line -match ('^' + [regex]::Escape($Name) + ':[^=]+=(.*)$')) { return $Matches[1] }
    }
    return $null
}

# 빌드 폴더의 캐시를 더 쓸 수 없는지 판정한다. 2026보다 낮은 Visual Studio로 구성했거나, 구성에 쓴 Visual Studio가 지워졌으면 참이다.
# 참이면 cmake --fresh로 새로 구성한다. 캐시가 없거나 다른 생성기(Ninja 등)의 캐시면 거짓이다.
function Test-StaleCMakeCache([string] $CacheFile) {
    if ((Get-CMakeCacheValue $CacheFile 'CMAKE_GENERATOR') -notmatch '^Visual Studio (\d+)') { return $false }
    if ([int]$Matches[1] -lt $MinVisualStudioMajor) { return $true }
    $instance = ([string](Get-CMakeCacheValue $CacheFile 'CMAKE_GENERATOR_INSTANCE')).Split(',')[0]
    return ($instance -and -not (Test-Path -LiteralPath $instance -PathType Container))
}

# 설치된 Visual Studio 2026(18.0) 이상의 설치 폴더를 최신순으로 돌려준다. Insiders와 Build Tools도 들어간다. vswhere가 없으면 빈 목록이다.
function Get-VisualStudioRoots {
    if (-not ${env:ProgramFiles(x86)}) { return @() }
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (-not (Test-Path -LiteralPath $vswhere -PathType Leaf)) { return @() }
    # -sort로 최신 버전이 먼저 오고, -prerelease가 있어야 Insiders 채널도 나온다.
    return @(& $vswhere -products '*' -prerelease -version "[$MinVisualStudioMajor.0," -sort -property installationPath | Where-Object { $_ })
}

# 쓸 수 있는 cmake.exe의 경로를 돌려준다. 빌드 폴더를 구성한 것, PATH에 있는 것 전부, Visual Studio에 든 것 순으로 보고
# 최소 버전 이상인 첫 번째를 고른다. 구성한 것을 먼저 쓰는 까닭은 버전이 바뀌면 생성기 상태가 어긋날 수 있어서다. 없으면 $null이다.
function Find-CMakeTool([string] $CacheFile) {
    $candidates = @(Get-CMakeCacheValue $CacheFile 'CMAKE_COMMAND')
    $candidates += @(Get-Command cmake -CommandType Application -ErrorAction SilentlyContinue | ForEach-Object { $_.Source })
    $candidates += @(Get-VisualStudioRoots | ForEach-Object { Join-Path $_ 'Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe' })
    # 후보를 순서대로 확인한다.
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate -PathType Leaf) -and (Test-CMakeVersion $candidate)) { return $candidate }
    }
    return $null
}
