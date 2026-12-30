<#
.SYNOPSIS
    elecpj 빌드에 필요한 소스(공유하는 webpj 소스 포함)·에셋·문서만 담은 소스코드 배포 ZIP을 만든다.
.DESCRIPTION
    담을 항목은 같은 폴더의 source-package.list에서 읽는다. 실행 파일·라이브러리·빌드 산출물·의존성 폴더·
    기존 게임 설치 폴더·시험과 복원 도구는 넣지 않는다. 빌드에 필요한 원본 지도와 서버 목록만
    assets/original-maps/d 에 담는다(개발 중 플레이로 생긴 MyOnlineGame.fort는 뺀다). 이미 있는 파일은 덮어쓰지 않는다.
    2026-12-23 WB04-E2942(EL-SRCPKG-1)
.EXAMPLE
    .\elecpj\package-source-elecpj.bat "D:\dist\NetstormReborn-elecpj-src.zip"
#>
[CmdletBinding()]
param(
    # 만들 ZIP 파일 경로다. 생략하면 입력받고, 빈 값이면 취소한다.
    [Parameter(Position = 0)]
    [string] $OutputFile
)

# 정의되지 않은 변수나 파일 오류가 불완전한 ZIP을 성공으로 표시하지 못하게 한다.
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
# 한국어 안내를 UTF-8로 출력한다.
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
# 저장소 루트는 이 스크립트가 있는 elecpj의 부모다.
$RepoRoot = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot)).TrimEnd('\', '/')
# 어느 깊이에서도 담지 않는 의존성·빌드·검사 결과 폴더 이름이다.
$ExcludedDirectories = @('node_modules', 'dist', 'out', '__pycache__', 'test-results', 'playwright-report', '.vs', '.idea')
# 담지 않는 실행 파일·빌드 산출물·압축 파일 확장자다.
$ExcludedExtensions = @('.exe', '.dll', '.pdb', '.so', '.dylib', '.lib', '.obj', '.o', '.pyc', '.zip', '.user', '.suo', '.log', '.dmp')
# 확장자 밖에서 따로 빼는 파일이다. 웹 판 전용 페이지와, 개발 중 플레이로 생긴 저장 게임이다.
$ExcludedFiles = @('webpj/www/index.html', 'webpj/www/debug.html', 'webpj/www/app.webmanifest', 'webpj/www/service-worker.js', 'webpj/www/icons/netstorm-192.png', 'webpj/www/icons/netstorm-512.png', 'webpj/www/icons/netstorm-maskable-512.png', 'webpj/www/icons/netstorm-apple-180.png', 'assets/original-maps/d/MyOnlineGame.fort')
# 원본 지도 폴더에서 담는 확장자다. 패키징 도구(tools/package.mjs)가 편집용 자료로 읽는 것과 같다.
$MapExtensions = @('.fort', '.english', '.korean', '.japanese', '.german', '.french', '.spanish')

# 저장 위치를 받는다. 빈 값은 취소다.
if (-not $PSBoundParameters.ContainsKey('OutputFile')) { Write-Host ('정해 둔 배포판 폴더: ' + [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\dist')) + ' (clean.bat이 비우는 곳)'); $OutputFile = Read-Host '소스코드 배포 ZIP을 저장할 파일 경로 (빈 값이면 취소)' }
if ([string]::IsNullOrWhiteSpace($OutputFile)) { Write-Host '취소했습니다.'; exit 0 }
$OutputFile = [Environment]::ExpandEnvironmentVariables($OutputFile.Trim().Trim('"'))
if (-not [IO.Path]::IsPathRooted($OutputFile)) { $OutputFile = Join-Path (Get-Location).ProviderPath $OutputFile }
$OutputFile = [IO.Path]::GetFullPath($OutputFile)
if (Test-Path -LiteralPath $OutputFile) { Write-Host "이미 있는 파일은 덮어쓰지 않습니다: $OutputFile"; exit 1 }

# 저장소 상대 경로(/ 구분)를 키로, 읽을 실제 파일을 값으로 모은다.
$entries = New-Object 'System.Collections.Generic.SortedDictionary[string,string]' ([StringComparer]::Ordinal)

# 파일 하나를 제외 규칙에 맞춰 지정한 상대 경로로 목록에 넣는다.
function Add-Entry([string] $FullPath, [string] $Relative) {
    if (-not $Relative) { $Relative = $FullPath.Substring($RepoRoot.Length + 1).Replace('\', '/') }
    $parts = $Relative.Split('/')
    # 경로의 폴더 이름마다 의존성·빌드 폴더인지 본다.
    for ($i = 0; $i -lt $parts.Length - 1; $i++) { if ($ExcludedDirectories -contains $parts[$i]) { return } }
    if ($ExcludedExtensions -contains [IO.Path]::GetExtension($Relative).ToLowerInvariant()) { return }
    if ($ExcludedFiles -contains $Relative) { return }
    $entries[$Relative] = $FullPath
}

# 목록 파일의 항목을 차례로 모은다. 지정한 것이 없으면 불완전한 배포본이므로 멈춘다.
foreach ($line in Get-Content -LiteralPath (Join-Path $PSScriptRoot 'source-package.list') -Encoding UTF8) {
    $text = $line.Trim()
    if (-not $text -or $text.StartsWith('#')) { continue }
    $fields = $text -split '\s+'
    $path = Join-Path $RepoRoot $fields[1].Replace('/', '\')
    if (-not (Test-Path -LiteralPath $path)) { throw "목록의 항목이 저장소에 없습니다: $($fields[1])" }
    switch ($fields[0]) {
        'file' { Add-Entry $path }
        'dir' { foreach ($file in Get-ChildItem -LiteralPath $path -Recurse -File -Force) { Add-Entry $file.FullName } }
        'match' { foreach ($file in Get-ChildItem -LiteralPath $path -File -Filter $fields[2]) { Add-Entry $file.FullName } }
        default { throw "알 수 없는 목록 종류입니다: $text" }
    }
}

# 원본 지도·서버 목록의 사본을 같은 자리에 담는다. 사본이 없을 때만 원본 폴더를 읽는다(원본은 읽기만 한다).
$MapRoot = Join-Path $RepoRoot 'assets\original-maps\d'
if (-not (Test-Path -LiteralPath $MapRoot)) { $MapRoot = Join-Path $RepoRoot 'originals\d' }
if (-not (Test-Path -LiteralPath (Join-Path $MapRoot '!rootservers.dat'))) { throw '원본 지도 폴더가 없습니다: assets/original-maps/d 에 !rootservers.dat와 지도를 두세요.' }
# 폴더 바로 아래의 지도·언어 파일과 서버 목록만 고른다.
foreach ($file in Get-ChildItem -LiteralPath $MapRoot -File) {
    if ($file.Name -ne '!rootservers.dat' -and $MapExtensions -notcontains $file.Extension.ToLowerInvariant()) { continue }
    Add-Entry $file.FullName ('assets/original-maps/d/' + $file.Name)
}

# 임시 파일에 먼저 만들고 끝까지 성공한 때에만 지정한 이름으로 옮긴다.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$parent = Split-Path -Parent $OutputFile
if (-not (Test-Path -LiteralPath $parent)) { [void](New-Item -ItemType Directory -Force -Path $parent) }
$partial = "$OutputFile.partial"
$stream = [IO.File]::Open($partial, [IO.FileMode]::Create)
try {
    $zip = New-Object IO.Compression.ZipArchive($stream, [IO.Compression.ZipArchiveMode]::Create, $false, [Text.Encoding]::UTF8)
    try {
        # 모은 파일을 상대 경로 그대로 담는다.
        foreach ($pair in $entries.GetEnumerator()) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $pair.Value, $pair.Key) }
    }
    finally { $zip.Dispose() }
}
finally { $stream.Dispose() }
[IO.File]::Move($partial, $OutputFile)
Write-Host "소스코드 배포 ZIP을 만들었습니다: $OutputFile ($($entries.Count)개 파일)"
Write-Host '빌드: 압축을 풀고  npm --prefix webpj ci  →  npm --prefix elecpj ci  →  npm --prefix elecpj run build'
Write-Host '배포판: elecpj\package-windows-x64.bat (리눅스·맥은 elecpj/package-*.sh)'
