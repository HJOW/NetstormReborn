<#
.SYNOPSIS
    dotnetpj(C# + MonoGame 클론) 배포판 압축파일(zip)을 만든다.

.DESCRIPTION
    게임 프로젝트(Netstorm.Game)를 Release / win-x64 로 `dotnet publish` 한 결과에 안내문, 빌드 정보,
    라이선스 고지를 더해 하나의 zip 으로 묶는다. 받은 사람이 압축을 풀고 Netstorm.exe 를 실행하면
    되도록 구성한다. 게임 데이터(game-data)와 한국어·일본어 글꼴(fonts)은 게시 결과에 이미 포함되어 있다.
    (2026-10-23 신규. AGENTS.md 의 "배포판 압축파일 생성용 스크립트" 요구사항을 따른다.)

    - 저장 위치(파일명 포함)를 첫 번째 매개변수로 주면 그 위치를 쓴다.
    - 매개변수를 생략하면 실행 중에 입력을 받는다. 빈 값을 입력하면 취소로 보고 종료한다(종료 코드 0).
    - 폴더만 입력하면 그 폴더 안에 기본 파일명으로 만든다. 확장자를 생략하면 .zip 을 붙인다.
    - 기본은 프레임워크 종속 배포다. AGENTS.md 의 가정대로 받는 사람이 .NET 10 런타임을 미리 설치한다.
      -SelfContained 를 주면 .NET 런타임까지 포함한다(용량이 늘어난다).
    - 게시는 임시 폴더에서 하고 끝나면 지운다. 저장소 안에 dist 같은 산출물을 남기지 않는다.
    - 디버그 기호(*.pdb)는 넣지 않는다.

.PARAMETER OutputPath
    배포판 압축파일을 저장할 위치(파일명 포함). 생략하면 실행 중에 입력받는다.

.PARAMETER PublishDir
    이미 `dotnet publish` 한 폴더를 그대로 묶는다. 지정하면 게시를 건너뛴다.
    이 폴더는 지우거나 바꾸지 않는다.

.PARAMETER SelfContained
    .NET 런타임을 포함해 게시한다. 받는 PC 에 .NET 을 설치하지 않아도 실행되지만 용량이 커진다.
    -PublishDir 와 함께 쓰면 안내문과 검사 기준만 바뀐다(게시 결과는 그대로).

.PARAMETER MovieSourceDirectory
    직접 게시할 때 영어·독일어 SMK를 읽을 폴더다. 생략하면 게임 프로젝트의 관리 자료/MOVIE 또는 cpppj/assets/MOVIE를 쓴다.
    이미 완성된 -PublishDir에는 두 영상이 포함되어 있어야 하며 이 인자와 함께 사용하지 않는다.

.PARAMETER WithoutDlss
    DLSS 없이 묶는다. 이 스위치가 없으면 DLSS SDK 파일이 없을 때 배포판을 만들지 않고 멈춘다.
    SDK 파일은 fetch-dlss.ps1 을 한 번 실행해 받는다. -PublishDir 와 함께 쓰면 그 폴더에도 DLSS 가 없어야 한다.

.PARAMETER DryRun
    게시도 압축도 하지 않고 계획만 보여 준다. -PublishDir 를 함께 주면 실제 포함 목록 요약까지 보여 준다.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File dotnetpj\package-dotnetpj.ps1 D:\dist\NetstormReborn-dotnetpj.zip

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File dotnetpj\package-dotnetpj.ps1 -SelfContained D:\dist
#>
[CmdletBinding()]
param(
    # 배포판 압축파일 저장 위치(파일명 포함)다. 비어 있으면 실행 중에 입력받는다. (2026-10-23 AGENTS.md 요구사항으로 추가)
    [Parameter(Position = 0)]
    [string] $OutputPath,

    # 이미 게시한 폴더다. 비어 있지 않으면 dotnet publish 를 건너뛰고 이 폴더를 묶는다. (2026-10-23 미리 만든 게시 결과를 쓰게 하려고 추가)
    [string] $PublishDir,

    # 직접 게시에서만 사용하는 영상 원천이다. 보호 CD를 수정하지 않고 두 SMK만 읽는다.
    [Alias('MovieSource')]
    [string] $MovieSourceDirectory,

    # 켜면 .NET 런타임을 포함해 게시한다. 기본은 프레임워크 종속이다. (2026-10-23 런타임 설치가 어려운 환경용으로 추가)
    [switch] $SelfContained,

    # 함께 넣을 재빌드 로컬 서버(11.01 R.exe)다. 생략하면 cpppj 의 Release 빌드 산출물을 쓴다.
    # (2026-12-20 2.350 배포판만으로 로컬 멀티플레이 서버를 열 수 있게 하려고 추가)
    [string] $ServerExe,

    # 켜면 서버 없이 묶는다. 멀티플레이 서버는 열 수 없다. (2026-12-20 2.350 cpppj 를 빌드하지 않은 PC 용)
    [switch] $WithoutServer,

    # 켜면 DLSS 없이 묶는다. 배포판에는 DLSS 를 넣는 것이 기본이다. (2027-01-03 SDK 가 없을 때 조용히 빠지지 않게 하려고 추가)
    [switch] $WithoutDlss,

    # 켜면 게시와 압축 없이 계획만 출력한다. (2026-10-23 실행 전 점검용으로 추가)
    [switch] $DryRun
)

# 정의되지 않은 변수 사용을 오류로 잡는다. (2026-10-23 오타로 인한 조용한 실패를 막으려고 추가)
Set-StrictMode -Version 2
# 모든 오류에서 즉시 멈춘다. 불완전한 배포판이 만들어지지 않게 한다. (2026-10-23 신규)
$ErrorActionPreference = 'Stop'

# ----------------------------------------------------------------------------------------------
# 상수
# ----------------------------------------------------------------------------------------------

# 이 스크립트가 있는 dotnetpj 폴더다. 게임 프로젝트를 여기서 상대적으로 찾는다. (2026-10-23 신규)
$DotnetRoot = $PSScriptRoot

# 저장소 최상위 폴더다. LICENSE 와 git 정보를 여기서 찾는다. (2026-10-23 신규)
$RepoRoot = Split-Path -Parent $DotnetRoot

# 게시할 유일한 게임 프로젝트다. Netstorm.Client를 실행하고 Netstorm.exe를 출력한다.
$GameProject = Join-Path $DotnetRoot 'src\Netstorm.Game\Netstorm.Game.csproj'

# 게시 대상 런타임 식별자다. Windows 10/11 x64 만 지원한다(리눅스는 후순위, AGENTS.md). (2026-10-23 신규)
$RuntimeId = 'win-x64'

# 압축파일 안에서 모든 항목을 감싸는 최상위 폴더 이름이다. 풀 때 현재 폴더가 어지러워지지 않게 한다. (2026-10-23 신규)
$PackageRootName = 'NetstormReborn-dotnetpj'

# 게임 실행 파일 이름이다. 게시 결과 최상위에 있다. (2026-10-23 신규)
$ExeName = 'Netstorm.exe'

# 폴더만 입력했을 때 쓰는 기본 압축파일 이름이다. 날짜와 배포 방식을 붙여 이전 배포판을 덮어쓰지 않게 한다. (2026-10-23 신규)
$DefaultZipName = 'NetstormReborn-dotnetpj-{0}.zip' -f (Get-Date -Format 'yyyyMMdd')

# 임시 게시 폴더 이름의 접두어다. 이 접두어로 시작하는 폴더만 스크립트가 지운다. (2026-10-23 사용자 폴더를 잘못 지우지 않게 하려고 추가)
$StagingPrefix = 'NetstormReborn-dotnetpj-'

# 압축파일에서 제외할 파일 이름 패턴이다. 디버그 기호는 배포판에 필요하지 않고 용량만 늘린다.
# Thumbs.db, desktop.ini 는 탐색기가 만든 파일이다. (2026-10-23 신규)
$ExcludedNamePatterns = @('*.pdb', 'Thumbs.db', 'desktop.ini')

# 배포하지 않을 게시 폴더 기준 상대 경로(슬래시 구분)다. MyOnlineGame.fort 는 원본 개발자 개인의 멀티플레이 이름/ID가 든 프로필이라
# 같은 이름/ID가 모든 사용자에게 퍼지지 않게 뺀다. 없으면 게임이 첫 Multiplayer에서 이름 입력과 새 ID를 만든다.
# (2026-12-24 DN 2.408, cpppj CP1552와 같은 제외, DN-CP1552-1)
$ExcludedRelativePaths = @('game-data/d/MyOnlineGame.fort')

# 게시 결과에 반드시 있어야 하는 파일(게시 폴더 기준 상대 경로, 슬래시 구분)이다. 하나라도 없으면 불완전한 게시로 보고 멈춘다.
# game-data 세 파일은 Netstorm.Game.csproj 의 ValidateGameData 대상과 같고, SDL2/openal 은 MonoGame 이 쓰는 네이티브 라이브러리이다.
# (2026-10-23 신규)
$RequiredPublishEntries = @(
    'NetstormSmacker.dll',
    'game-data/MOVIE/englishintro2x.smk', 'game-data/MOVIE/germanintro2x.smk',
    'sources/libsmacker/smacker.c', 'sources/libsmacker/smacker.h', 'sources/libsmacker/smk_malloc.h',
    'sources/libsmacker/CMakeLists.txt', 'sources/libsmacker/COPYING', 'sources/libsmacker/README',
    'sources/libsmacker/README.ko.md', 'sources/libsmacker/provenance.json',
    'Netstorm.exe', 'Netstorm.dll', 'Netstorm.deps.json', 'Netstorm.runtimeconfig.json',
    'SDL2.dll', 'openal.dll',
    # 2026-12-22 DN-GFX-3: DirectX 12 기본 출력에 필요한 Vortice·SharpGen 관리 DLL
    'Vortice.Direct3D12.dll', 'Vortice.DXGI.dll', 'Vortice.D3DCompiler.dll',
    'Vortice.DirectX.dll', 'Vortice.Mathematics.dll', 'SharpGen.Runtime.dll', 'SharpGen.Runtime.COM.dll',
    # 2026-12-22 DN-GFX-8: Vulkan 기본 출력의 바인딩과 시작할 때 GLSL을 SPIR-V로 바꾸는 shaderc
    'Vortice.Vulkan.dll', 'Vortice.ShaderCompiler.dll', 'shaderc_shared.dll',
    'game-data/netstorm.tarc', 'game-data/d/_shapes.shp', 'game-data/d/GIFCLOUD.COL',
    # 2026-12-29 DN-SUB-01(2.494): 네 언어의 인트로 번역 자막
    'lang/intro-subtitles.json',
    # 2026-12-29 DN-KYIS-01(2.495): 21차 캠페인의 스테이지 자료와 언어별 대본
    'game-data/d/keepIslandStages.json', 'game-data/d/keepIslandEndless.json', 'game-data/d/KeepIsland7.english', 'game-data/d/KeepIsland7.korean', 'game-data/d/KeepIsland.english', 'game-data/d/KeepIsland6.korean', 'game-data/d/KeepIsland6.japanese',
    'game-data/d/KeepIsland6.german', 'game-data/d/KeepIsland6.french', 'game-data/d/KeepIsland6.spanish',
    # 2026-12-25 DN-ENH-5: 옵션 「향상된 에셋 사용」이 읽는 묶음과 출처 고지
    'enhanced/pack-2x/manifest.json', 'enhanced/pack-2x/shapes.nsep', 'enhanced/pack-2x/cursors.nsep', 'enhanced/NOTICE.txt',
    # 2026-12-25 MOD-2·3(2.454): 모드 엔진 DLL과 신뢰 실행 자료, 라이선스·출처
    'NetstormScript.dll', 'modding/v0/mod-api.js', 'modding/v0/mod-math.js', 'modding/v0/mod-package.js', 'modding/v0/acorn.mjs',
    'modding/v0/sources.json', 'modding/v0/math-sources.json', 'modding/v0/licenses/math/index.json',
    'third-party/quickjs-ng/LICENSE', 'third-party/quickjs-ng/provenance.json', 'third-party/acorn/LICENSE', 'third-party/acorn/provenance.json',
    'fonts/Galmuri11Bitmap-Regular-2.40.4.ttf', 'fonts/Galmuri11Bitmap-Bold-2.40.4.ttf', 'fonts/Galmuri11-LICENSE.txt',
    # 2026-12-26 DN-LANG-3(2.475): 일본어 화면의 외부 글꼴
    'fonts/NotoSansJP-VariableFont_wght.ttf', 'fonts/NotoSansJP-License.txt')

# 자체 포함 게시일 때 추가로 필요한 파일이다. .NET 런타임의 핵심 라이브러리가 들어 있는지 본다. (2026-10-23 신규)
$RequiredSelfContainedEntries = @('coreclr.dll', 'hostfxr.dll')

# FSR 3.1 확대에 쓰는 AMD 서명 DLL과 라이선스다. 저장소에 DLL이 있을 때만 필수로 본다.
# 소스 배포본에는 DLL이 없으며 그때는 FSR 1.0만 든 배포판을 만든다. (2026-12-28 DN-FSR31-5, 2.491)
$FidelityFxRoot = Join-Path $DotnetRoot 'third_party\fidelityfx-sdk'
if (Test-Path -LiteralPath (Join-Path $FidelityFxRoot 'amd_fidelityfx_vk.dll') -PathType Leaf) {
    $RequiredPublishEntries += @('amd_fidelityfx_vk.dll', 'amd_fidelityfx_dx12.dll', 'licenses/FidelityFX-SDK-LICENSE.txt')
}
# DLSS 확대에 쓰는 NVIDIA DLL과 라이선스·고지다. -WithoutDlss 를 주지 않으면 필수다.
# (2027-01-02 DN-DLSS-3, 2.527. 2027-01-03 SDK 가 없으면 DLSS 없이 만들던 것을 멈추도록 바꿈)
$DlssIncluded = -not $WithoutDlss
# DLSS 가 든 게시 결과에만 있는 파일이다. 빼고 만들 때는 하나도 없어야 한다.
$DlssEntries = @('NetstormDlss.dll', 'nvngx_dlss.dll', 'licenses/NVIDIA-DLSS-LICENSE.txt', 'licenses/NVIDIA-DLSS-THIRD-PARTY-NOTICES.txt')
# 배포해도 되는 nvngx_dlss.dll 310.9.16 의 SHA-256 이다. 배포가 금지된 개발용 DLL 이나 바뀐 파일을 막는다.
$DlssLibraryHash = 'd00b5b0ab29c3ca101b70c3a5ecb3a01b7ef33766a3383a28a18623083e6123e'
if ($DlssIncluded) { $RequiredPublishEntries += $DlssEntries }

# 글꼴 폴더에서 찾아 함께 넣을 라이선스 전문 파일 후보 이름이다. 저장소에 전문이 추가되면 자동으로 포함된다.
# (2026-10-23 SIL OFL 은 글꼴을 재배포할 때 전문을 함께 주어야 하는데 현재 저장소에 전문 파일이 없어 후보만 열어 둠)
$FontLicenseCandidates = @('Galmuri11-LICENSE.txt', 'NotoSansJP-License.txt')

# 배포하는 외부 글꼴(갈무리11 두 개와 Noto Sans JP)의 실제 동봉 라이선스 고지다.
$FontNoticeLines = @(
    'Galmuri11Bitmap (Regular/Bold 2.40.4, fonts/)',
    '  Copyright (c) 2019–2025 Lee Minseo (quiple@quiple.dev)',
    '  This Font Software is licensed under the SIL Open Font License, Version 1.1.',
    '  Full license: fonts/Galmuri11-LICENSE.txt and licenses/Galmuri11-LICENSE.txt',
    '',
    'Noto Sans JP (Variable, fonts/)',
    '  Copyright 2014-2021 Adobe (http://www.adobe.com/), with Reserved Font Name ''Source''',
    '  This Font Software is licensed under the SIL Open Font License, Version 1.1.',
    '  Full license: fonts/NotoSansJP-License.txt and licenses/NotoSansJP-License.txt',
    '  SIL OFL 1.1 official site: https://openfontlicense.org')

# shaderc_shared.dll(Silk.NET.Shaderc.Native 패키지)의 라이선스 고지다. 패키지에는 전문 파일이 없어 licenses 폴더에 따로 넣는다.
# (2026-12-22 DN-GFX-8 Vulkan 출력의 셰이더 컴파일러를 배포하게 되어 추가)
$ShadercNoticeLines = @(
    'shaderc (shaderc_shared.dll, built by the Silk.NET.Shaderc.Native package)',
    '  shaderc and SPIRV-Tools: Apache License 2.0, Copyright (c) Google LLC and The Khronos Group Inc.',
    '  glslang: BSD-3-Clause and other permissive terms, see https://github.com/KhronosGroup/glslang/blob/main/LICENSE.txt',
    '  Full Apache 2.0 text: licenses/Apache-2.0.txt')

# 위 고지가 가리키는 Apache 2.0 전문이다. (2026-12-22 DN-GFX-8)
$ApacheLicensePath = Join-Path $DotnetRoot 'licenses\Apache-2.0.txt'

# ----------------------------------------------------------------------------------------------
# 함수
# ----------------------------------------------------------------------------------------------

# 바이트 수를 읽기 쉬운 문자열(예: 12.3 MB)로 바꾼다. 요약 출력에 쓴다. (2026-10-23 신규)
function Format-Size {
    param([long] $Bytes)
    return ('{0:N1} MB' -f ($Bytes / 1MB))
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
    Write-Host '  예: D:\dist\NetstormReborn-dotnetpj.zip   (폴더만 입력하면 기본 파일명을 사용합니다)'
    Write-Host ('  정해 둔 배포판 폴더: ' + [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\dist')) + '   (저장소의 clean.bat 이 비우는 곳입니다)')
    Write-Host '  아무것도 입력하지 않고 Enter 를 누르면 취소합니다.'
    return (Read-Host '저장 위치')
}

# dotnet 실행 파일 경로를 찾는다. PATH 를 먼저 보고, 없으면 기본 설치 위치를 본다. 못 찾으면 $null 이다.
# (2026-10-23 신규. 빌드 도구가 PATH 에 없는 환경에서도 안내 메시지를 분명히 하려고 추가)
function Find-DotnetTool {
    $command = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    $default = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $default) { return $default }
    return $null
}

# 게임 프로젝트를 Release / win-x64 로 게시한다. Destination 은 출력 폴더이다.
# SelfContained 가 참이면 .NET 런타임까지 포함한다. 복원에 NuGet 연결이 필요할 수 있어 실패하면 그 가능성을 안내한다.
# dotnet 이 RID 별 중간 폴더(bin\Release\net10.0\win-x64)를 쓰므로 개발용 빌드 출력과 섞이지 않는다.
# (2026-10-23 신규. README 의 배포 명령을 스크립트로 옮김)
function Invoke-GamePublish {
    param([string] $Destination, [bool] $EmbedRuntime)
    $dotnet = Find-DotnetTool
    if (-not $dotnet) {
        throw 'dotnet 을 찾을 수 없습니다. .NET 10 SDK 를 설치하거나, 이미 게시한 폴더를 -PublishDir 로 지정하세요.'
    }
    $selfContainedText = if ($EmbedRuntime) { 'true' } else { 'false' }
    Write-Host ("dotnet publish: Release / ${RuntimeId} / self-contained=${selfContainedText}")
    # 경로는 한 native 인자로 전달하고 MSBuild의 속성 구문 문자는 문자 그대로 보존한다.
    $publishArguments = @('publish', $GameProject, '-c', 'Release', '-r', $RuntimeId, '--self-contained', $selfContainedText, '-o', $Destination, '--nologo', '-v', 'minimal')
    if (-not [string]::IsNullOrWhiteSpace($MovieSourceDirectory)) {
        # PowerShell 현재 위치 기준 실제 폴더와 필수 두 파일을 먼저 확인한다.
        $movieRoot = (Resolve-Path -LiteralPath $MovieSourceDirectory).ProviderPath
        # 인트로 영상 두 개가 모두 있는지 확인한다.
        foreach ($movieName in @('englishintro2x.smk', 'germanintro2x.smk')) {
            if (-not (Test-Path -LiteralPath (Join-Path $movieRoot $movieName) -PathType Leaf)) { throw "영상 원천에 필수 파일이 없습니다: ${movieName}" }
        }
        # 원천 이름의 특수 문자를 다른 MSBuild 속성이나 식으로 해석하지 않게 한다.
        $escapedMovie = $movieRoot.Replace('%', '%25').Replace(';', '%3B').Replace('$', '%24').Replace('@', '%40').Replace('(', '%28').Replace(')', '%29').Replace("'", '%27')
        $publishArguments += '-p:MovieSourceDirectory=' + $escapedMovie
    }
    # SDK 를 받아 둔 PC 에서도 DLSS 를 뺄 수 있게 프로젝트의 자동 판단을 끈다. (2027-01-03)
    if (-not $DlssIncluded) { $publishArguments += '-p:DlssEnabled=false' }
    # dotnetpj/global.json 이 정한 SDK 를 쓰도록 그 폴더에서 실행한다. 저장소 루트에서는 더 새로운 SDK 가 잡힌다. (2027-01-03)
    Push-Location -LiteralPath $DotnetRoot
    try { & $dotnet @publishArguments } finally { Pop-Location }
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish 에 실패했습니다(종료 코드 ${LASTEXITCODE}). NuGet 패키지를 처음 받는 경우 인터넷 연결이 필요합니다."
    }
}

# 직접 게시하기 전에 DLSS SDK 파일이 모두 정해진 판인지 확인한다. 아니면 해결 방법을 알리고 멈춘다.
# 내려받기는 라이선스 동의가 필요해 여기서 대신 하지 않는다. (2027-01-03 신규)
function Assert-DlssSdk {
    & (Join-Path $DotnetRoot 'fetch-dlss.ps1') -Check | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw 'DLSS SDK 가 준비되지 않아 배포판을 만들지 않았습니다. dotnetpj\fetch-dlss.ps1 을 한 번 실행해 받으세요. DLSS 없이 만들려면 -WithoutDlss 를 줍니다.'
    }
}

# 게시 결과의 DLSS 파일이 이번 배포 방식과 맞는지 확인한다. Folder 는 게시 폴더이다. (2027-01-03 신규)
function Assert-PublishDlss {
    param([string] $Folder)
    if ($DlssIncluded) {
        $library = Join-Path $Folder 'nvngx_dlss.dll'
        # 파일이 없는 경우는 Get-PublishItems 가 필수 파일로 알려 준다.
        if ((Test-Path -LiteralPath $library -PathType Leaf) -and (Get-FileHash -LiteralPath $library -Algorithm SHA256).Hash -ine $DlssLibraryHash) {
            throw "nvngx_dlss.dll이 배포용 310.9.16 판이 아닙니다: $library"
        }
        return
    }
    # DLSS 를 뺀다고 적은 배포판에 일부 파일만 남지 않게 모두 확인한다.
    foreach ($entry in $DlssEntries) {
        if (Test-Path -LiteralPath (Join-Path $Folder $entry) -PathType Leaf) { throw "-WithoutDlss 를 주었지만 게시 폴더에 DLSS 파일이 있습니다: $entry" }
    }
}

# 게시 폴더 기준 상대 경로(슬래시 구분)의 파일 이름이 제외 패턴에 맞는지 판정한다. (2026-10-23 신규)
function Test-PublishExcluded {
    param([string] $Relative)
    # 개인 프로필처럼 경로로 지정한 파일은 대소문자 없이 뺀다. (2026-12-24 DN 2.408, DN-CP1552-1)
    foreach ($excludedPath in $ExcludedRelativePaths) {
        if ([string]::Equals($Relative, $excludedPath, [System.StringComparison]::OrdinalIgnoreCase)) { return $true }
    }
    $leaf = $Relative.Substring($Relative.LastIndexOf('/') + 1)
    # 파일 이름이 제외 패턴 중 하나에 맞는지 확인한다.
    foreach ($pattern in $ExcludedNamePatterns) {
        if ($leaf -like $pattern) { return $true }
    }
    return $false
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

# 목록에 스크립트가 직접 만든 텍스트 항목을 추가한다. UTF-8 BOM 을 붙여 메모장 등에서 한글이 깨지지 않게 한다.
# (2026-10-23 신규)
function Add-TextItem {
    param($Items, [string] $Entry, [string] $Text)
    $encoding = New-Object System.Text.UTF8Encoding($true)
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

# 게시 폴더를 검사하고 압축할 항목 목록을 만든다. 결과는 Items(항목)와 Skipped(제외한 상대 경로)를 가진 객체이다.
# 필수 파일이 없으면 오류로 멈춘다. 항목은 경로 순(서수 비교)으로 정렬해 같은 입력이면 같은 순서로 압축한다.
# (2026-10-23 신규)
function Get-PublishItems {
    param([string] $Folder, [bool] $EmbedRuntime)
    # 필수 파일이 모두 있는지 먼저 확인한다. 자체 포함이면 런타임 핵심 파일도 요구한다.
    $required = New-Object System.Collections.Generic.List[string]
    $required.AddRange([string[]]$RequiredPublishEntries)
    if ($EmbedRuntime) { $required.AddRange([string[]]$RequiredSelfContainedEntries) }
    # 필수 항목마다 게시 폴더에 실제 파일이 있는지 확인한다.
    foreach ($entry in $required) {
        $path = Join-Path $Folder ($entry -replace '/', '\')
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "게시 결과에 필수 파일이 없습니다: ${entry} (폴더: ${Folder})"
        }
    }
    $items = New-Object System.Collections.Generic.List[object]
    $skipped = New-Object System.Collections.Generic.List[string]
    $files = New-Object System.Collections.Generic.List[string]
    # 게시 폴더 아래 모든 파일의 전체 경로를 모은다.
    foreach ($file in [System.IO.Directory]::EnumerateFiles($Folder, '*', [System.IO.SearchOption]::AllDirectories)) {
        $files.Add($file)
    }
    $files.Sort([System.StringComparer]::Ordinal)
    $prefix = $Folder.TrimEnd('\', '/')
    # 파일마다 상대 경로를 만들고 제외 대상이면 건너뛴다.
    foreach ($file in $files) {
        $relative = $file.Substring($prefix.Length).TrimStart('\', '/').Replace('\', '/')
        if (Test-PublishExcluded -Relative $relative) {
            $skipped.Add($relative)
            continue
        }
        Add-FileItem -Items $items -Entry ($PackageRootName + '/' + $relative) -Source $file
    }
    return [pscustomobject]@{ Items = $items; Skipped = $skipped }
}

# 공통 모드 예제의 설치 방법이다. 영어 사용자도 볼 수 있게 두 언어로 쓴다. (2026-12-25 DN 2.459, MOD-5c)
function New-ModExamplesText {
    $lines = @(
        'NetStorm 11.01 MOD 예제 / MOD samples (API 0.1.0)',
        '',
        'hello-observer.nsmod.json: 시작할 때 로그 파일을 열고 게임 상태·선택·난수를 기록합니다. 처음 볼 예제입니다.',
        'session-observer.nsmod.json: 같은 내용을 INFO로만 기록합니다. 경고나 오류가 없으면 로그 파일이 생기지 않습니다.',
        'tcp-probe.nsmod.json: LAN 전투의 난수를 기록하고 p 키로 사제를 선택합니다.',
        '',
        '1. Options > Manage Mods > Import File 에서 이 폴더의 파일을 고릅니다. 자동으로 설치되지 않습니다.',
        '2. 가져온 모드는 꺼져 있습니다. Enable 을 누르면 다음 미션이나 전투부터 동작합니다.',
        '3. 결과는 %USERPROFILE%\Saved Games\Netstorm\logs\ 의 로그에서 봅니다.',
        '4. LAN 전투는 모든 참가자의 켜진 모드가 같아야 시작합니다. cpppj·elecpj 11.01 과도 같은 조건으로 만납니다.',
        '모드 만드는 방법은 moddev\index.html 에 있습니다 (튜토리얼과 API, 한국어/영어/일본어).',
        '',
        'hello-observer opens a log when a mission starts and records state, selection and random samples. Start here.',
        'session-observer records the same data at INFO level only, so no log file appears unless a warning or error occurs.',
        'tcp-probe records LAN random samples and selects your priest with the p key.',
        '',
        '1. Choose Options > Manage Mods > Import File and select a file in this folder. Samples are not installed automatically.',
        '2. Imported mods start disabled. Enable one, then start the next mission or battle.',
        '3. Read the results in %USERPROFILE%\Saved Games\Netstorm\logs\.',
        '4. A LAN battle starts only when every player has the same enabled mods. This also applies to cpppj and elecpj 11.01 players.',
        'Open moddev\index.html to write your own mod (tutorial and API in Korean, English and Japanese).')
    return (($lines -join "`r`n") + "`r`n")
}

# 배포판에 반드시 있어야 하는 모드 개발 문서다(moddev 폴더 기준). 하나라도 없으면 압축을 만들지 않는다.
# (2026-12-26 DN 2.478, DN-MODDEV-1. AGENTS.md 가 dotnetpj 배포판에 moddev 를 넣으라고 정했다)
$RequiredModDocs = @(
    'index.html', 'style.css', 'README.md',
    'tutorial.ko.md', 'tutorial.en.md', 'tutorial.ja.md', 'tutorial.ko.html', 'tutorial.en.html', 'tutorial.ja.html',
    'api.ko.md', 'api.en.md', 'api.ja.md', 'api.ko.html', 'api.en.html', 'api.ja.html')

# 네 판본 공통 모드 개발 문서 moddev 를 폴더 그대로 목록에 더한다. 상대 링크가 폴더 안에서 끝나므로 내용을 바꾸지 않는다.
# (2026-12-26 DN 2.478, DN-MODDEV-1. 두 언어 안내 docs/modding 을 대신한다)
function Add-ModDocItems {
    param($Items)
    $root = Join-Path $RepoRoot 'moddev'
    # 필수 문서가 저장소에 모두 있는지 먼저 본다.
    foreach ($name in $RequiredModDocs) {
        if (-not (Test-Path -LiteralPath (Join-Path $root $name) -PathType Leaf)) { throw "모드 개발 문서가 없습니다: moddev/$name" }
    }
    # 예제·원문·계약 사본까지 하위 파일을 모두 넣는다. 탐색기가 만든 파일은 뺀다.
    foreach ($file in (Get-ChildItem -LiteralPath $root -Recurse -File | Sort-Object FullName)) {
        if ($ExcludedNamePatterns -contains $file.Name) { continue }
        $relative = $file.FullName.Substring($root.Length + 1).Replace('\', '/')
        Add-FileItem -Items $Items -Entry ($PackageRootName + '/moddev/' + $relative) -Source $file.FullName
    }
}

# 모드 예제·계약·제작 안내를 목록에 더한다. 엔진과 신뢰 자료는 게시 결과에 이미 들어 있다. 사용자가 설치한 모드는 찾지 않는다.
# (2026-12-25 DN 2.459, MOD-5c. 2026-12-26 DN 2.478 에서 제작 안내를 moddev 문서로 바꿈)
function Add-ModdingItems {
    param($Items)
    $shared = Join-Path $RepoRoot 'shared/modding'
    # 배포 경로와 저장소 원천을 짝지어 넣는다. 하나라도 없으면 Add-FileItem 이 멈춘다.
    foreach ($pair in @(
            @('modding/v0/contract.json', 'v0/contract.json'), @('modding/v0/manifest.schema.json', 'v0/manifest.schema.json'),
            @('modding/lan-v1/contract.json', 'lan-v1/contract.json'),
            @('examples/modding/hello-observer.nsmod.json', 'v0/examples/hello-observer.nsmod.json'),
            @('examples/modding/session-observer.nsmod.json', 'v0/examples/session-observer.nsmod.json'),
            @('examples/modding/tcp-probe.nsmod.json', 'lan-v1/examples/tcp-probe.nsmod.json'))) {
        $source = Join-Path $shared $pair[1]
        if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "모드 배포 자료가 없습니다: $source" }
        Add-FileItem -Items $Items -Entry ($PackageRootName + '/' + $pair[0]) -Source $source
    }
    Add-TextItem -Items $Items -Entry ($PackageRootName + '/examples/modding/README.txt') -Text (New-ModExamplesText)
    Add-ModDocItems -Items $Items
}

# NuGet 전역 패키지 폴더 경로를 돌려준다. NUGET_PACKAGES 환경 변수를 먼저 보고, 없으면 사용자 폴더의 기본 위치를 쓴다.
# (2026-10-23 신규. 라이선스 정보를 패키지 메타데이터에서 읽기 위해 추가)
function Get-NuGetPackagesRoot {
    if ($env:NUGET_PACKAGES) { return $env:NUGET_PACKAGES }
    return (Join-Path $env:USERPROFILE '.nuget\packages')
}

# 게시 결과의 deps.json 에 적힌 NuGet 패키지마다 버전과 라이선스를 NuGet 캐시의 nuspec 에서 읽어 고지문을 만든다.
# 라이선스를 파일로 제공하는 패키지는 그 파일을 licenses 폴더에 함께 넣도록 FileItems 에 모은다.
# 메타데이터를 찾지 못하면 그 사실을 적고 계속한다(배포판 생성을 막지 않는다). 결과는 Text(문자열)와 FileItems(Entry/Source 쌍)를 가진 객체이다.
# (2026-10-23 신규. 라이선스 이름을 기억에 의존하지 않고 실제 패키지 정보에서 가져오려고 추가)
function Get-ThirdPartyNotices {
    param([string] $DepsJsonPath)
    $lines = New-Object System.Collections.Generic.List[string]
    $fileItems = New-Object System.Collections.Generic.List[object]
    $lines.Add('Third-party components bundled with NetStorm Reborn (dotnetpj)')
    $lines.Add('================================================================')
    $lines.Add('')
    $lines.Add('NetStorm Reborn itself is distributed under the MIT License (see LICENSE.txt).')
    $lines.Add('')
    $lines.Add('[Font]')
    # 글꼴 고지문을 그대로 옮긴다.
    foreach ($line in $FontNoticeLines) { $lines.Add($line) }
    $lines.Add('')
    # shaderc 고지문을 라이선스 안내에 한 줄씩 옮긴다.
    foreach ($line in $ShadercNoticeLines) { $lines.Add($line) }
    $lines.Add('')
    $lines.Add('[FidelityFX SDK]')
    $lines.Add('amd_fidelityfx_vk.dll, amd_fidelityfx_dx12.dll (FSR 3.1, unmodified signed binaries): MIT License, Copyright (C) 2024 Advanced Micro Devices, Inc. (licenses/FidelityFX-SDK-LICENSE.txt).')
    $lines.Add('FSR 1.0 shaders: MIT License, Copyright (c) 2021 Advanced Micro Devices, Inc. (licenses/FSR1-LICENSE.txt).')
    $lines.Add('')
    # -WithoutDlss 로 만든 배포판에는 DLSS가 없다.
    if ($DlssIncluded) {
        $lines.Add('[NVIDIA DLSS]')
        $lines.Add('nvngx_dlss.dll (unmodified signed binary 310.9.16), NetstormDlss.dll (links the NVIDIA DLSS SDK): Copyright NVIDIA Corporation. NVIDIA RTX SDKs License, not an open source license (licenses/NVIDIA-DLSS-LICENSE.txt).')
        $lines.Add('Use only on systems with NVIDIA GPUs. Do not redistribute these files separately from the game.')
        $lines.Add('Third-party notices for DLSS: licenses/NVIDIA-DLSS-THIRD-PARTY-NOTICES.txt.')
        $lines.Add('')
    }
    $lines.Add('[Native Smacker decoder]')
    $lines.Add('NetstormSmacker.dll: libsmacker, GNU Lesser General Public License 2.1.')
    $lines.Add('Corresponding source, build instructions and license: sources/libsmacker/.')
    $lines.Add('')
    $lines.Add('[Mod script engine]')
    $lines.Add('NetstormScript.dll: QuickJS-ng, MIT License (third-party/quickjs-ng/).')
    $lines.Add('modding/v0/acorn.mjs: Acorn, MIT License (third-party/acorn/).')
    $lines.Add('modding/v0/mod-math.js: stdlib math modules; complete notices in modding/v0/licenses/math/.')
    $lines.Add('')
    $lines.Add('[NuGet packages]')

    $packageRoot = Get-NuGetPackagesRoot
    $deps = Get-Content -LiteralPath $DepsJsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
    # deps.json 의 라이브러리 항목 중 패키지(또는 자체 포함 런타임 묶음)만 골라 정보를 찾는다.
    foreach ($library in $deps.libraries.PSObject.Properties) {
        $kind = $library.Value.type
        if ($kind -ne 'package' -and $kind -ne 'runtimepack') { continue }
        $slash = $library.Name.LastIndexOf('/')
        $name = $library.Name.Substring(0, $slash) -replace '^runtimepack\.', ''
        $version = $library.Name.Substring($slash + 1)
        $lines.Add('')
        $lines.Add("${name} ${version}")
        $folder = Join-Path $packageRoot (Join-Path $name.ToLowerInvariant() $version.ToLowerInvariant())
        $nuspecFile = $null
        if (Test-Path -LiteralPath $folder -PathType Container) {
            $nuspecFile = Get-ChildItem -LiteralPath $folder -Filter '*.nuspec' -File | Select-Object -First 1
        }
        if (-not $nuspecFile) {
            $lines.Add('  License: (package metadata not found in the NuGet cache; see the package page on nuget.org)')
            continue
        }
        $xml = New-Object System.Xml.XmlDocument
        $xml.Load($nuspecFile.FullName)
        $licenseNode = $xml.GetElementsByTagName('license') | Select-Object -First 1
        $copyrightNode = $xml.GetElementsByTagName('copyright') | Select-Object -First 1
        if ($copyrightNode -and $copyrightNode.InnerText) { $lines.Add('  Copyright: ' + $copyrightNode.InnerText.Trim()) }
        if (-not $licenseNode) {
            $lines.Add('  License: (not declared in the package metadata)')
        } elseif ($licenseNode.GetAttribute('type') -eq 'file') {
            # 라이선스를 파일로 제공하는 패키지는 그 파일을 licenses 폴더에 복사한다.
            $source = Join-Path $folder ($licenseNode.InnerText.Trim() -replace '/', '\')
            if (Test-Path -LiteralPath $source -PathType Leaf) {
                $leaf = [System.IO.Path]::GetFileName($source)
                if (-not [System.IO.Path]::GetExtension($leaf)) { $leaf = $leaf + '.txt' }
                $entry = $PackageRootName + '/licenses/' + $name + '-' + $leaf
                $fileItems.Add([pscustomobject]@{ Entry = $entry; Source = $source })
                $lines.Add('  License: see licenses/' + $name + '-' + $leaf)
            } else {
                $lines.Add('  License: file declared but not found in the NuGet cache: ' + $licenseNode.InnerText.Trim())
            }
        } else {
            $expression = $licenseNode.InnerText.Trim()
            # 공백이나 괄호가 있는 복합 식은 주소 형식을 확인하지 못했으므로 식만 적고, 단순한 식에만 주소를 붙인다.
            if ($expression -match '^[A-Za-z0-9.+-]+$') {
                $lines.Add('  License: ' + $expression + '  (SPDX expression; https://licenses.nuget.org/' + $expression + ')')
            } else {
                $lines.Add('  License: ' + $expression + '  (SPDX expression)')
            }
        }
    }
    return [pscustomobject]@{ Text = ((($lines -join "`r`n")) + "`r`n"); FileItems = $fileItems }
}

# 저장소의 Git 정보를 한 줄로 돌려준다(커밋 해시, 배포에 영향을 주는 폴더의 미커밋 변경 여부). git 이 없으면 그 사실을 적는다.
# 배포판이 어느 소스에서 나왔는지 BUILD_INFO.txt 에 남기려는 용도이다. (2026-10-23 신규)
function Get-GitSummary {
    $git = Get-Command git -ErrorAction SilentlyContinue
    if (-not $git) { return '(git 을 찾을 수 없음)' }
    # git 이 stderr 로 경고를 내도 스크립트가 멈추지 않게 이 블록에서만 오류 처리를 완화한다.
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $head = (& git -C $RepoRoot rev-parse --short HEAD 2>$null)
        $dirty = (& git -C $RepoRoot status --porcelain -- dotnetpj assets fonts 2>$null)
        if (-not $head) { return '(git 저장소 정보를 읽지 못함)' }
        if ($dirty) { return ('{0} (dotnetpj/assets/fonts 에 커밋되지 않은 변경 있음)' -f $head) }
        return [string]$head
    } finally {
        $ErrorActionPreference = $previous
    }
}

# 서버의 Visual C++ 런타임 DLL 을 가져올 폴더를 돌려준다. 세 파일이 모두 있는 폴더 가운데 msvcp140.dll 버전이 가장 높은 것을 쓴다.
# 런타임이 서버를 빌드한 도구보다 오래되면 실행이 깨질 수 있어, Visual Studio 2026(Insiders 포함)의 재배포 폴더와 시스템 폴더를 함께 비교한다.
# (2027-01-02 신규. 전에는 System32 의 것만 썼다)
function Find-ServerRuntimeFolder {
    param([string[]] $Names) # 모두 있어야 하는 DLL 파일 이름이다.
    $folders = @(Join-Path $env:SystemRoot 'System32')
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vswhere -PathType Leaf) {
        # 설치마다 재배포 폴더의 버전별 x64 CRT 폴더를 후보에 넣는다.
        foreach ($root in @(& $vswhere -products '*' -prerelease -version '[18.0,' -property installationPath)) {
            $folders += @(Get-ChildItem -Path (Join-Path $root 'VC\Redist\MSVC\*\x64\Microsoft.VC*.CRT') -Directory -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
        }
    }
    $best = $null
    $bestVersion = [version]'0.0'
    # 후보마다 필요한 파일이 모두 있는지 보고 버전이 더 높으면 바꾼다.
    foreach ($folder in $folders) {
        if (@($Names | Where-Object { -not (Test-Path -LiteralPath (Join-Path $folder $_) -PathType Leaf) }).Count) { continue }
        $info = (Get-Item -LiteralPath (Join-Path $folder 'msvcp140.dll')).VersionInfo
        $version = New-Object version($info.FileMajorPart, $info.FileMinorPart, $info.FileBuildPart, $info.FilePrivatePart)
        if ($version -gt $bestVersion) { $best = $folder; $bestVersion = $version }
    }
    if (-not $best) { throw ('서버에 필요한 런타임이 없습니다: ' + ($Names -join ', ')) }
    return $best
}

# 기본 위치의 R.exe 가 cpppj 소스보다 오래됐으면 경고한다. 서버 없이 게임만 고치는 일이 많아 배포를 막지는 않는다.
# (2027-01-02 신규. 다른 폴더에 cpppj 를 빌드하면 옛 서버가 조용히 들어갈 수 있었다)
function Show-ServerAgeWarning {
    param([string] $Source) # 검사할 R.exe 의 경로다.
    $newest = Get-ChildItem -LiteralPath (Join-Path $RepoRoot 'cpppj\src') -Recurse -File | Where-Object { $_.Extension -in '.cpp', '.h', '.rc' } | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    $built = (Get-Item -LiteralPath $Source).LastWriteTimeUtc
    if ($newest -and $built -lt $newest.LastWriteTimeUtc) {
        Write-Warning ('로컬 서버 R.exe({0:yyyy-MM-dd HH:mm})가 가장 최근 cpppj 소스({1:yyyy-MM-dd HH:mm})보다 오래됐습니다. 서버 코드가 바뀌었으면 cpppj 를 다시 빌드하거나 -ServerExe 로 지정하세요.' -f $built.ToLocalTime(), $newest.LastWriteTimeUtc.ToLocalTime())
    }
}

# 배포판에 넣을 로컬 서버와 런타임 DLL 목록을 돌려준다. 서버는 버전 리소스가 11.01 R.exe 인 재빌드 산출물만 받는다.
# 원본 게임의 R.exe 는 넣지 않는다. 서버를 실행하지 않고 파일 정보만 읽는다. (2026-12-20 2.350 신규)
function Get-ServerItems {
    param([string] $Source)
    $isDefault = -not $Source
    if ($isDefault) { $Source = Join-Path $RepoRoot 'cpppj\build\bin\Release\R.exe' }
    if (-not (Test-Path -LiteralPath $Source -PathType Leaf)) {
        throw ('로컬 서버 R.exe 가 없습니다: ' + $Source + '  cpppj 를 Release 로 빌드하거나 -ServerExe 로 지정하세요. 서버 없이 묶으려면 -WithoutServer 를 씁니다.')
    }
    $info = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($Source)
    if ($info.FileMajorPart -ne 11 -or $info.FileMinorPart -ne 1 -or $info.OriginalFilename -ine 'R.exe') {
        throw ('재빌드 11.01 R.exe 가 아닙니다: ' + $Source)
    }
    if ($isDefault) { Show-ServerAgeWarning -Source $Source }
    $result = @([pscustomobject]@{ Name = 'R.exe'; Source = $Source })
    # R.exe 가 가져오는 Visual C++ 런타임이다. 받는 PC 에 재배포 패키지가 없어도 실행되게 함께 둔다.
    $runtimeNames = @('msvcp140.dll', 'vcruntime140.dll', 'vcruntime140_1.dll')
    $runtimeFolder = Find-ServerRuntimeFolder -Names $runtimeNames
    # 고른 폴더의 세 파일을 목록에 더한다.
    foreach ($dll in $runtimeNames) { $result += [pscustomobject]@{ Name = $dll; Source = (Join-Path $runtimeFolder $dll) } }
    return $result
}

# 압축파일 최상위에 넣는 안내문(README.txt) 본문을 돌려준다. 한국어와 영어를 함께 적는다.
# EmbedRuntime 에 따라 .NET 런타임 설치 안내가 달라진다. (2026-10-23 신규)
function New-ReadmeText {
    param([bool] $EmbedRuntime)
    $runtimeKo = if ($EmbedRuntime) {
        '- .NET 런타임이 포함되어 있어 따로 설치하지 않아도 됩니다.'
    } else {
        '- .NET 10 런타임(x64)을 미리 설치해야 합니다. 없으면 실행할 때 설치 안내가 표시됩니다.  https://dotnet.microsoft.com/download/dotnet/10.0'
    }
    $runtimeEn = if ($EmbedRuntime) {
        '3. The .NET runtime is bundled; nothing else needs to be installed.'
    } else {
        '3. Install the .NET 10 Runtime (x64) beforehand: https://dotnet.microsoft.com/download/dotnet/10.0'
    }
    # DLSS DLL이 들어가는 배포판에만 적는 줄이다. (2027-01-02 DN-DLSS-3, 2.527)
    $dlssFiles = if ($DlssIncluded) { "`r`n  nvngx_dlss.dll, NetstormDlss.dll  NVIDIA RTX GPU 에서 고를 수 있는 DLSS 4.5 확대 (Options > 업스케일링 방법). 이 파일만 따로 배포하지 마세요" } else { '' }
    $lines = @(
        'NetStorm Reborn - dotnetpj (C# + MonoGame clone) / NetStorm Reborn - dotnetpj (C# + MonoGame 클론)',
        '==================================================================================================',
        '',
        '[실행 방법]',
        '1. 압축을 풀고 Netstorm.exe 를 실행합니다.',
        '2. 시작 옵션은 명령 프롬프트나 바로가기의 대상 뒤에 붙입니다.',
        '     Netstorm.exe --set "currentLanguage=english"   현재 영어 경로',
        '     Netstorm.exe --window              이번 실행만 창 모드',
        '     Netstorm.exe --fullscreen          이번 실행만 전체화면',
        '     Netstorm.exe --window --width 1280 --height 960   창 크기 지정',
        '',
        '[필요 환경]',
        '- Windows 10 / 11 (64비트)',
        '- Vulkan 또는 DirectX 12를 지원하는 GPU. 기본은 Vulkan이며 메인 메뉴 Options 의 「그래픽 모드」에서 바꿉니다.',
        '  Vulkan 을 쓸 수 없으면 DirectX 12, 둘 다 쓸 수 없으면 OpenGL 출력으로 동작합니다.',
        $runtimeKo,
        '',
        '[설정과 저장 위치]',
        '- 설정·진행 상황: %USERPROFILE%\Saved Games\Netstorm\Saves\',
        '- Edit 메뉴로 만든 맵: %USERPROFILE%\Saved Games\Netstorm\CustomMaps\',
        '- 오류 로그: %USERPROFILE%\Saved Games\Netstorm\logs\',
        '  설치 폴더에는 쓰지 않으므로 관리자 권한이 없는 위치에 풀어도 됩니다.',
        '',
        '[폴더 구성]',
        '  Netstorm.exe     게임 실행 파일',
        '  R.exe            로컬 네트워크 멀티플레이 서버(재빌드 11.01). Multiplayer 의 Connect! 가 서버를 찾지 못하면 실행합니다',
        '  server\          R.exe 가 쓰는 길드·관리자·공지 메뉴 페이지',
        '  *.dll, *.json         게임 라이브러리, Vulkan·DirectX 12 바인딩(Vortice/SharpGen), 셰이더 컴파일러(shaderc)와 실행 설정',
        ('  amd_fidelityfx_*.dll  큰 해상도에서 화면을 선명하게 확대하는 AMD FSR 3.1 (없으면 FSR 1.0 사용)' + $dlssFiles),
        '  SDL2.dll, openal.dll  MonoGame 이 쓰는 창/소리 라이브러리',
        '  game-data\            게임 데이터 (원본 Netstorm 10.78에서 옮긴 그래픽, 지도, 미션, 소리)',
        '  game-data\MOVIE\      CD 영어·독일어 인트로 SMK (원본 바이트)',
        '  enhanced\             옵션의 「향상된 에셋 사용」을 켰을 때 쓰는 두 배 크기 그림과 출처 고지',
        '  sources\libsmacker\   교체 가능한 영상 디코더의 대응 소스/빌드 방법/라이선스',
        '  NetstormScript.dll    모드 실행용 QuickJS-ng 엔진',
        '  modding\              모드 실행기와 검증기가 읽는 자료·계약과 라이선스',
        '  examples\modding\     가져와서 써 볼 수 있는 모드 예제와 설치 방법',
        '  moddev\               모드 개발 문서. index.html 을 열면 튜토리얼과 API 를 읽을 수 있습니다 (한국어/영어/일본어)',
        '  third-party\          QuickJS-ng와 Acorn의 라이선스·출처',
        '  fonts\                외부 글꼴과 라이선스 (한국어·일본어 화면에 사용)',
        '  licenses\             제3자 구성 요소 라이선스',
        '  BUILD_INFO.txt        이 배포판을 만든 소스와 실행 파일 정보',
        '  LICENSE.txt           라이선스',
        '',
        '[모드]',
        '- Options > Manage Mods(모드 관리)에서 .nsmod.json 파일을 가져와 켭니다. 다음 미션이나 전투부터 동작합니다.',
        '  처음에는 examples\modding\ 의 예제를 써 보세요. LAN 전투는 모든 참가자의 켜진 모드가 같아야 시작합니다.',
        '  직접 만들려면 moddev\index.html 의 튜토리얼을 따라 하세요.',
        '',
        '[알림]',
        '- 개발 중인 클론이라 원본과 다른 동작이 남아 있을 수 있습니다. 튜토리얼·캠페인·스커미시·편집은 실행되지만',
        '  모든 미션을 끝까지 확인한 것은 아닙니다.',
        '- 로컬 TCP/IP 멀티플레이는 접속, 전투 방, 전투 시작과 건설, 끊긴 뒤 재접속까지 확인했습니다. 별도 PC 두 대의 통신은 확인 전입니다.',
        '  처음 서버를 열 때 Windows 방화벽 확인 창이 뜨면 개인 네트워크를 허용합니다.',
        '',
        '[How to run]',
        '1. Extract the archive and run Netstorm.exe.',
        '2. Options: --set "currentLanguage=english", --window, --fullscreen, --width 1280 --height 960.',
        $runtimeEn,
        '4. Settings, saves, custom maps and logs go to %USERPROFILE%\Saved Games\Netstorm\ (nothing is written to the install folder).',
        '5. Requires Windows 10/11 x64. Video output uses Vulkan by default; DirectX 12 can be chosen in Options > Graphics Mode (falls back to DirectX 12 and then OpenGL). Tutorials, campaigns, skirmish and the editor run, but not every mission has been played to the end.',
        '6. Local TCP/IP multiplayer (server R.exe) works through joining, battle start, construction and reconnecting; play across two PCs is not verified yet.',
        '7. Mods: import a .nsmod.json file in Options > Manage Mods and enable it for the next mission or battle. Samples are in examples\modding\, the tutorial and API documents in moddev\index.html (Korean, English, Japanese).')
    return (($lines -join "`r`n") + "`r`n")
}

# 항목 목록을 zip 으로 쓴다. 항목 이름은 슬래시 구분 UTF-8 이며 압축 수준은 Optimal 이다.
# 원본 파일을 읽는 중에 다른 프로그램이 열고 있어도 읽을 수 있게 공유 읽기로 연다.
# 진행 상황은 PowerShell 진행 표시줄로 보여 준다. (2026-10-23 신규. Compress-Archive 는 5.1 에서 역슬래시 이름을 만들어 직접 구현)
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
            foreach ($entry in $zip.Entries) { $actual[$entry.FullName] = $entry.Length }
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
            # 디버그 기호나 최상위 폴더 밖의 항목이 섞였는지 이름으로 확인한다.
            foreach ($name in $actual.Keys) {
                if ($name -like '*.pdb') { $problems.Add('들어가면 안 되는 파일: ' + $name) }
                if (-not $name.StartsWith($PackageRootName + '/')) { $problems.Add('최상위 폴더 밖의 항목: ' + $name) }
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
# 스크립트가 직접 만든 임시 게시 폴더다. 끝나면 지운다. -PublishDir 로 받은 폴더는 여기에 넣지 않는다. (2026-10-23 신규)
$stagingDir = $null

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

    # 직접 게시할 때는 오래 걸리는 게시 전에 DLSS 준비 상태부터 본다. DryRun 도 같은 이유로 멈춘다.
    if ($DlssIncluded -and [string]::IsNullOrWhiteSpace($PublishDir)) { Assert-DlssSdk }

    # 2) 게시 폴더를 정한다. 지정한 폴더가 있으면 그대로 쓰고, 아니면 임시 폴더에 게시한다. DryRun 은 게시하지 않는다.
    $publishFolder = $null
    $publishedByScript = $false
    if (-not [string]::IsNullOrWhiteSpace($PublishDir)) {
        if (-not [string]::IsNullOrWhiteSpace($MovieSourceDirectory)) { throw '-PublishDir에는 완성된 영상이 포함되어 있어야 합니다. -MovieSourceDirectory는 직접 게시할 때만 사용하세요.' }
        $publishFolder = [System.IO.Path]::GetFullPath($PublishDir)
        if (-not (Test-Path -LiteralPath $publishFolder -PathType Container)) {
            throw "게시 폴더를 찾을 수 없습니다: ${publishFolder}"
        }
    } elseif (-not $DryRun) {
        $stagingDir = Join-Path ([System.IO.Path]::GetTempPath()) ($StagingPrefix + [System.Guid]::NewGuid().ToString('N'))
        Invoke-GamePublish -Destination $stagingDir -EmbedRuntime ([bool]$SelfContained)
        $publishFolder = $stagingDir
        $publishedByScript = $true
    }

    # 3) DryRun 이고 게시 폴더가 없으면 여기서 계획만 보여 주고 끝낸다.
    Write-Host ''
    Write-Host ('저장 위치      : ' + $zipPath)
    Write-Host ('배포 방식      : ' + $(if ($SelfContained) { '자체 포함(.NET 런타임 포함)' } else { '프레임워크 종속(.NET 10 런타임 필요)' }))
    Write-Host ('대상           : Release / ' + $RuntimeId)
    Write-Host ('DLSS           : ' + $(if ($DlssIncluded) { '포함' } else { '제외(-WithoutDlss)' }))
    if ($null -eq $publishFolder) {
        Write-Host ('게시 프로젝트  : ' + $GameProject)
        Write-Host '[DryRun] 게시와 압축을 하지 않았습니다. 실제 실행에서는 임시 폴더에 dotnet publish 한 뒤 묶습니다.'
        exit 0
    }

    # 4) 게시 결과를 검사하고 항목 목록을 조립한다.
    Assert-PublishDlss -Folder $publishFolder
    $publish = Get-PublishItems -Folder $publishFolder -EmbedRuntime ([bool]$SelfContained)
    $items = New-Object System.Collections.Generic.List[object]
    $publishBytes = [long]0
    # 게시 결과 항목을 전체 목록에 옮기면서 크기를 합산한다.
    foreach ($item in $publish.Items) {
        $items.Add($item)
        $publishBytes += $item.Length
    }

    # 제3자 고지문과 라이선스 파일을 만든다. 글꼴 라이선스 전문이 저장소에 있으면 함께 넣는다.
    $notices = Get-ThirdPartyNotices -DepsJsonPath (Join-Path $publishFolder 'Netstorm.deps.json')
    Add-TextItem -Items $items -Entry ($PackageRootName + '/licenses/THIRD_PARTY_NOTICES.txt') -Text $notices.Text
    # NuGet 패키지가 파일로 제공한 라이선스를 licenses 폴더에 넣는다.
    foreach ($licenseFile in $notices.FileItems) {
        Add-FileItem -Items $items -Entry $licenseFile.Entry -Source $licenseFile.Source
    }
    Add-FileItem -Items $items -Entry ($PackageRootName + '/licenses/Apache-2.0.txt') -Source $ApacheLicensePath
    # 글꼴 폴더에 라이선스 전문 후보 파일이 있으면 찾아서 넣는다.
    foreach ($candidate in $FontLicenseCandidates) {
        $candidatePath = Join-Path $RepoRoot (Join-Path 'fonts' $candidate)
        if (Test-Path -LiteralPath $candidatePath -PathType Leaf) {
            Add-FileItem -Items $items -Entry ($PackageRootName + '/licenses/' + $candidate) -Source $candidatePath
        }
        else {
            Write-Warning ('fonts 폴더에 ' + $candidate + ' 라이선스 전문이 없어 고지문만 넣습니다.')
        }
    }

    # 재빌드 로컬 서버와 그 Visual C++ 런타임을 실행 파일 옆에 둔다. 게임은 이 위치의 R.exe 로 서버를 연다.
    $serverItems = @()
    if (-not $WithoutServer) {
        $serverItems = @(Get-ServerItems -Source $ServerExe)
        # 로컬 서버 R.exe와 함께 필요한 파일을 배포 항목에 더한다.
        foreach ($serverItem in $serverItems) {
            Add-FileItem -Items $items -Entry ($PackageRootName + '/' + $serverItem.Name) -Source $serverItem.Source
        }
        # R.exe 가 길드·관리자·공지 메뉴에 답할 때 읽는 페이지다. 없으면 메뉴를 요청받은 서버가 끝난다. (2026-12-25 DN 2.461 추가)
        foreach ($serverPage in @('Admin.server', 'Update.server', 'Guild.server')) {
            $serverPagePath = Join-Path $RepoRoot ('cpppj\assets\server\' + $serverPage)
            if (-not (Test-Path -LiteralPath $serverPagePath -PathType Leaf)) { throw ('로컬 서버 페이지가 없습니다: ' + $serverPagePath) }
            Add-FileItem -Items $items -Entry ($PackageRootName + '/server/' + $serverPage) -Source $serverPagePath
        }
    }

    Add-ModdingItems -Items $items
    Add-TextItem -Items $items -Entry ($PackageRootName + '/README.txt') -Text (New-ReadmeText -EmbedRuntime ([bool]$SelfContained))
    $licensePath = Join-Path $RepoRoot 'LICENSE'
    if (Test-Path -LiteralPath $licensePath -PathType Leaf) {
        Add-FileItem -Items $items -Entry ($PackageRootName + '/LICENSE.txt') -Source $licensePath
    }

    # BUILD_INFO.txt 는 게시 결과의 파일 정보를 알아야 해서 항목을 모은 뒤 마지막에 만든다.
    $exePath = Join-Path $publishFolder $ExeName
    $dllPath = Join-Path $publishFolder 'Netstorm.dll'
    $exeInfo = Get-Item -LiteralPath $exePath
    $dllInfo = Get-Item -LiteralPath $dllPath
    $sdkText = '(알 수 없음)'
    $dotnetTool = Find-DotnetTool
    if ($dotnetTool) {
        # 게시할 때와 같은 폴더에서 물어야 실제로 쓴 SDK 가 나온다.
        Push-Location -LiteralPath $DotnetRoot
        try { $sdkText = ((& $dotnetTool --version) | Select-Object -First 1) } finally { Pop-Location }
    }
    $gameDataCount = 0
    # 게시 결과 중 game-data 아래 파일 수를 센다.
    foreach ($item in $publish.Items) {
        if ($item.Entry.StartsWith($PackageRootName + '/game-data/')) { $gameDataCount++ }
    }
    $infoLines = New-Object System.Collections.Generic.List[string]
    $infoLines.Add('NetStorm Reborn - dotnetpj distribution')
    $infoLines.Add(('Created      : {0:yyyy-MM-dd HH:mm:ss}' -f $startedAt))
    $infoLines.Add('Source commit: ' + (Get-GitSummary))
    $infoLines.Add('Target       : Release / ' + $RuntimeId + $(if ($SelfContained) { ' / self-contained' } else { ' / framework-dependent (.NET 10 runtime required)' }))
    $infoLines.Add('Graphics     : Vulkan (default, Vortice.Vulkan + shaderc) and DirectX 12 (D3D12/DXGI/D3DCompiler via Vortice) on Windows 10/11; OpenGL fallback')
    $infoLines.Add('DLSS         : ' + $(if ($DlssIncluded) { 'nvngx_dlss.dll 310.9.16  SHA256 ' + $DlssLibraryHash.ToUpperInvariant() } else { 'not bundled (-WithoutDlss)' }))
    $infoLines.Add('.NET SDK     : ' + $sdkText)
    $infoLines.Add(('Executable   : {0}  {1:N0} bytes  built {2:yyyy-MM-dd HH:mm:ss}' -f $ExeName, $exeInfo.Length, $exeInfo.LastWriteTime))
    $infoLines.Add('Executable SHA256: ' + (Get-FileHash -LiteralPath $exePath -Algorithm SHA256).Hash)
    $infoLines.Add(('Game library : Netstorm.dll  version {0}  SHA256 {1}' -f $dllInfo.VersionInfo.FileVersion, (Get-FileHash -LiteralPath $dllPath -Algorithm SHA256).Hash))
    # 함께 넣은 서버와 런타임의 버전·빌드 시각·해시를 적는다. 어느 서버가 들어갔는지 나중에 확인하기 위해서다. (2027-01-02)
    foreach ($serverItem in $serverItems) {
        $serverFile = Get-Item -LiteralPath $serverItem.Source
        $infoLines.Add(('Root server  : {0}  version {1}  built {2:yyyy-MM-dd HH:mm:ss}  SHA256 {3}' -f $serverItem.Name, $serverFile.VersionInfo.FileVersion, $serverFile.LastWriteTime, (Get-FileHash -LiteralPath $serverItem.Source -Algorithm SHA256).Hash))
    }
    if ($WithoutServer) { $infoLines.Add('Root server  : not bundled (-WithoutServer)') }
    $infoLines.Add(('Game data    : {0} files (managed game data and CD SMK)' -f $gameDataCount))
    # 실제 게시에 들어간 두 영상과 동적 디코더를 각각 추적하며 사용자 원천 경로는 기록하지 않는다.
    foreach ($movieName in @('englishintro2x.smk', 'germanintro2x.smk')) {
        $movieFile = Join-Path $publishFolder ('game-data/MOVIE/' + $movieName)
        $infoLines.Add(('Movie SHA256 : {0} {1}' -f $movieName, (Get-FileHash -LiteralPath $movieFile -Algorithm SHA256).Hash))
    }
    $infoLines.Add('Decoder SHA256: ' + (Get-FileHash -LiteralPath (Join-Path $publishFolder 'NetstormSmacker.dll') -Algorithm SHA256).Hash)
    $infoLines.Add('Script engine SHA256: ' + (Get-FileHash -LiteralPath (Join-Path $publishFolder 'NetstormScript.dll') -Algorithm SHA256).Hash)
    $infoLines.Add(('Published    : {0} files, {1:N0} bytes, {2} excluded (debug symbols)' -f $publish.Items.Count, $publishBytes, $publish.Skipped.Count))
    $infoLines.Add($(if ($publishedByScript) { 'Publish dir  : generated by this script (temporary)' } else { 'Publish dir  : supplied by -PublishDir' }))
    Add-TextItem -Items $items -Entry ($PackageRootName + '/BUILD_INFO.txt') -Text (($infoLines -join "`r`n") + "`r`n")

    $totalBytes = [long]0
    # 압축 전 전체 크기를 합산한다.
    foreach ($item in $items) { $totalBytes += $item.Length }

    # 5) 계획을 출력한다. DryRun(-PublishDir 지정) 이면 여기서 끝낸다.
    Write-Host ('게시 폴더      : ' + $publishFolder + $(if ($publishedByScript) { ' (임시)' } else { '' }))
    Write-Host ('항목 {0}개, 압축 전 {1}' -f $items.Count, (Format-Size $totalBytes))
    Write-Host ('제외한 파일 {0}개 (디버그 기호)' -f $publish.Skipped.Count)
    # 제외한 파일을 모두 보여 주면 길어서 앞 10개만 보여 준다.
    foreach ($skippedName in ($publish.Skipped | Select-Object -First 10)) {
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
    # 실패했거나 중단됐을 때 남은 임시 압축파일을 지운다.
    if ($partialPath -and (Test-Path -LiteralPath $partialPath)) {
        Remove-Item -LiteralPath $partialPath -Force -ErrorAction SilentlyContinue
    }
    # 스크립트가 만든 임시 게시 폴더만 지운다. 접두어로 시작하는 폴더인지 한 번 더 확인한다.
    if ($stagingDir -and (Test-Path -LiteralPath $stagingDir) -and (Split-Path -Leaf $stagingDir).StartsWith($StagingPrefix)) {
        # 재귀 삭제는 실제 절대 경로가 임시 루트의 전용 GUID 폴더 안일 때만 수행한다.
        $resolvedStaging = (Resolve-Path -LiteralPath $stagingDir).ProviderPath.TrimEnd('\', '/')
        $temporaryPrefix = [System.IO.Path]::GetFullPath([System.IO.Path]::GetTempPath()).TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
        if ($resolvedStaging.StartsWith($temporaryPrefix, [System.StringComparison]::OrdinalIgnoreCase) -and (Split-Path -Leaf $resolvedStaging) -match ('^' + [regex]::Escape($StagingPrefix) + '[0-9a-f]{32}$')) {
            Remove-Item -LiteralPath $resolvedStaging -Recurse -Force -ErrorAction SilentlyContinue
        } else { Write-Warning '전용 임시 게시 경로 검증에 실패하여 자동 삭제를 생략했습니다.' }
    }
}
exit $exitCode
