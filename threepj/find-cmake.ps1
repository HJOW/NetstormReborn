# build-smacker.ps1과 build-script.ps1이 함께 쓰는 CMake 찾기와 캐시 판정 함수다.
# 사용법: 이 파일을 점(.)으로 불러온 뒤 Find-CMakeTool과 Test-StaleCMakeCache를 부른다.
# CMake를 따로 설치하지 않아도 Visual Studio 2026이나 Insiders에 든 것으로 빌드하도록 2027-01-02에 추가했다.

# 'Visual Studio 18 2026' 생성기를 아는 CMake의 최소 버전이다.
$MinCMakeVersion = [version]'4.2'

# 지정한 cmake.exe가 최소 버전 이상인지 확인한다. 실행되지 않는 파일도 쓸 수 없는 것으로 본다.
function Test-CMakeVersion([string] $Path) {
    try { $line = [string](& $Path --version | Select-Object -First 1) } catch { return $false }
    return ($line -match '(\d+\.\d+(?:\.\d+)?)' -and [version]$Matches[1] -ge $MinCMakeVersion)
}

# 쓸 수 있는 cmake.exe의 경로를 돌려준다. PATH의 것을 모두 보고, 없거나 낮은 버전뿐이면 Visual Studio에 든 것을 쓴다.
function Find-CMakeTool {
    # PATH에 여러 개가 있으면 최소 버전 이상인 첫 번째를 쓴다.
    foreach ($command in @(Get-Command cmake -CommandType Application -ErrorAction SilentlyContinue)) {
        if (Test-CMakeVersion $command.Source) { return $command.Source }
    }
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vswhere -PathType Leaf) {
        # C++ 도구가 든 2026 설치를 모두 본다. -prerelease가 있어야 Insiders 채널도 나온다.
        foreach ($root in (& $vswhere -products * -prerelease -version '[18.0,19.0)' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath)) {
            $bundled = Join-Path $root 'Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe'
            if ((Test-Path -LiteralPath $bundled -PathType Leaf) -and (Test-CMakeVersion $bundled)) { return $bundled }
        }
    }
    throw "CMake $MinCMakeVersion 이상을 찾지 못했다. CMake를 설치하거나 Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026에 C++ 도구와 CMake 구성 요소를 추가한다"
}

# 네이티브 빌드 캐시를 더 쓸 수 없는지 판정한다. 다른 생성기로 구성했거나, 구성에 쓴 Visual Studio가 지워졌으면 참이다.
# 참이면 cmake --fresh로 새로 구성한다. 캐시가 없으면 거짓이다.
function Test-StaleCMakeCache([string] $CacheFile, [string] $Generator) {
    if (!(Test-Path -LiteralPath $CacheFile -PathType Leaf)) { return $false }
    if (!(Select-String -LiteralPath $CacheFile -SimpleMatch "CMAKE_GENERATOR:INTERNAL=$Generator" -Quiet)) { return $true }
    $entry = Select-String -LiteralPath $CacheFile -Pattern '^CMAKE_GENERATOR_INSTANCE:[^=]+=([^,]+)' | Select-Object -First 1
    return ($entry -and !(Test-Path -LiteralPath $entry.Matches[0].Groups[1].Value -PathType Container))
}
