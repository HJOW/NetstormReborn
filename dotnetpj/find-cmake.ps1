# build-smacker.ps1과 build-script.ps1이 함께 쓰는 CMake 찾기 함수다.
# 사용법: 이 파일을 점(.)으로 불러온 뒤 Find-CMakeTool을 부른다.
# CMake를 따로 설치하지 않아도 Visual Studio 2026이나 Insiders에 든 것으로 빌드하도록 2027-01-02에 추가했다.

# 'Visual Studio 18 2026' 생성기를 아는 CMake의 최소 버전이다.
$MinCMakeVersion = [version]'4.2'

# 지정한 cmake.exe가 최소 버전 이상인지 확인한다.
function Test-CMakeVersion([string] $Path) {
    $line = [string](& $Path --version | Select-Object -First 1)
    return ($line -match '(\d+\.\d+(?:\.\d+)?)' -and [version]$Matches[1] -ge $MinCMakeVersion)
}

# 쓸 수 있는 cmake.exe의 경로를 돌려준다. PATH의 것을 먼저 보고, 없거나 낮은 버전이면 Visual Studio에 든 것을 쓴다.
function Find-CMakeTool {
    $command = Get-Command cmake -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($command -and (Test-CMakeVersion $command.Source)) { return $command.Source }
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
