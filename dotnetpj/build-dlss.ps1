# NVIDIA DLSS SDK의 정적 라이브러리를 C#이 부를 수 있는 연결 DLL(NetstormDlss.dll)로 만든다.
# 사용법: build-dlss.ps1 -OutputDirectory <폴더> [-Configuration Release|Debug]. SDK가 third_party/nvidia-dlss에 있을 때만 Netstorm.Game 빌드가 자동으로 부른다.
# Windows x64 전용이다. 2027-01-02 DN-DLSS-2(2.527)에서 추가했다.
[CmdletBinding()]
param(
    # MSBuild가 Content로 복사할 최종 DLL 파일의 디렉터리다.
    [Parameter(Mandatory = $true)][string] $OutputDirectory,
    # 현재 게임과 같은 빌드 구성이다.
    [ValidateSet('Debug', 'Release')][string] $Configuration = 'Release'
)
# CMake 오류 뒤 낡은 DLL을 성공으로 복사하지 않는다.
$ErrorActionPreference = 'Stop'
# 연결 코드와 CMake 정의가 있는 폴더다.
$source = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'native/dlss'))
# 전용 캐시와 출력은 MSBuild obj 아래 구성별로 둔다.
$destination = [IO.Path]::GetFullPath($OutputDirectory)
$cache = Join-Path $destination 'cmake'
# PATH에 없으면 Visual Studio 2026이나 Insiders에 든 CMake를 쓴다.
. (Join-Path $PSScriptRoot 'find-cmake.ps1')
$cmake = Find-CMakeTool
$generator = 'Visual Studio 18 2026'
# 다른 생성기로 만들었거나 지워진 Visual Studio를 가리키는 캐시는 새로 만든다.
$fresh = @()
if (Test-StaleCMakeCache (Join-Path $cache 'CMakeCache.txt') $generator) { $fresh = @('--fresh') }
New-Item -ItemType Directory -Path $destination -Force | Out-Null
# SDK의 정적 라이브러리가 /MT 릴리스 판이므로 구성과 관계없이 같은 런타임을 쓴다.
& $cmake @fresh -S $source -B $cache -G $generator -A x64 '-DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded'
if ($LASTEXITCODE -ne 0) { throw "NetstormDlss CMake 구성 실패: $LASTEXITCODE (Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026의 C++ 도구와 CMake 4.2 이상이 필요하다)" }
& $cmake --build $cache --config $Configuration --target NetstormDlss
if ($LASTEXITCODE -ne 0) { throw "NetstormDlss DLL 빌드 실패: $LASTEXITCODE" }
# 단일 DLL만 공개하고 CMake 검사/중간 산출물은 배포하지 않는다.
$compiled = Join-Path $cache "$Configuration/NetstormDlss.dll"
if (!(Test-Path -LiteralPath $compiled -PathType Leaf)) { throw 'NetstormDlss의 실제 DLL 산출물이 없다' }
Copy-Item -LiteralPath $compiled -Destination (Join-Path $destination 'NetstormDlss.dll') -Force
# CMake가 기존 동일 DLL을 재사용해도 성공한 빌드의 현재 시각을 MSBuild에 알린다.
[IO.File]::SetLastWriteTimeUtc((Join-Path $destination 'NetstormDlss.dll'), [DateTime]::UtcNow)
