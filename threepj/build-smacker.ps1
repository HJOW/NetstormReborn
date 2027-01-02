# 같은 CPP 상류 소스를 수정하지 않고 교체 가능한 Windows 디코더 DLL을 별도로 만든다.
[CmdletBinding()]
param(
    # MSBuild가 Content로 복사할 최종 DLL 파일의 디렉터리다.
    [Parameter(Mandatory = $true)][string] $OutputDirectory,
    # Windows C ABI를 쓰는 대상 CPU다. 캐시는 CPU마다 분리한다.
    [ValidateSet('x64', 'ARM64')][string] $Architecture = 'x64',
    # 현재 게임과 같은 빌드 구성이다.
    [ValidateSet('Debug', 'Release')][string] $Configuration = 'Release'
)
# CMake 오류 뒤 낡은 DLL을 성공으로 복사하지 않는다.
$ErrorActionPreference = 'Stop'
# 상류 소스는 읽기만 하며 원본 게임이나 CPP 빌드 폴더를 바꾸지 않는다.
$vendor = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../cpppj/third_party/libsmacker'))
# 전용 캐시와 출력은 MSBuild obj 아래 CPU/구성별로 둔다.
$destination = [IO.Path]::GetFullPath($OutputDirectory)
$cache = Join-Path $destination 'cmake'
# MSVC 도구를 쓰는 실제 CMake 실행 파일이다. PATH에 없으면 Visual Studio 2026이나 Insiders에 든 것을 쓴다(2027-01-02).
. (Join-Path $PSScriptRoot 'find-cmake.ps1')
$cmake = Find-CMakeTool
# Visual Studio 2026(Build Tools 2026과 Insiders 포함)의 CMake 생성기 이름이다. CMake 4.2부터 있다. 2027-01-02에 2022에서 올렸다.
$generator = 'Visual Studio 18 2026'
# 다른 생성기로 만든 캐시가 남아 있으면 CMake가 거절하므로 그때만 캐시를 새로 만든다. 2022로 빌드하던 폴더를 그대로 쓸 수 있게 2027-01-02에 추가했다.
$cacheFile = Join-Path $cache 'CMakeCache.txt'
$fresh = @()
if ((Test-Path -LiteralPath $cacheFile -PathType Leaf) -and !(Select-String -LiteralPath $cacheFile -SimpleMatch "CMAKE_GENERATOR:INTERNAL=$generator" -Quiet)) { $fresh = @('--fresh') }
New-Item -ItemType Directory -Path $destination -Force | Out-Null
& $cmake @fresh -S $vendor -B $cache -G $generator -A $Architecture '-DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded'
if ($LASTEXITCODE -ne 0) { throw "Smacker CMake 구성 실패: $LASTEXITCODE (Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026의 C++ 도구와 CMake 4.2 이상이 필요하다)" }
& $cmake --build $cache --config $Configuration --target NetstormSmacker
if ($LASTEXITCODE -ne 0) { throw "Smacker DLL 빌드 실패: $LASTEXITCODE" }
# 단일 decoder DLL만 공개하고 CMake 검사/중간 산출물은 배포하지 않는다.
$compiled = Join-Path $cache "$Configuration/NetstormSmacker.dll"
if (!(Test-Path -LiteralPath $compiled -PathType Leaf)) { throw 'Smacker의 실제 DLL 산출물이 없다' }
Copy-Item -LiteralPath $compiled -Destination (Join-Path $destination 'NetstormSmacker.dll') -Force
# CMake가 기존 동일 DLL을 재사용해도 실제 성공한 빌드 스크립트의 현재 입력 시각을 MSBuild에 알린다.
[IO.File]::SetLastWriteTimeUtc((Join-Path $destination 'NetstormSmacker.dll'), [DateTime]::UtcNow)
