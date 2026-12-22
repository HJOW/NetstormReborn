<#
.SYNOPSIS
    dotnetpj 빌드에 필요한 소스·에셋·문서만 담은 소스코드 배포 ZIP을 만든다.
.DESCRIPTION
    담을 항목은 같은 폴더의 source-package.list에서 읽는다. 실행 파일·라이브러리·빌드 산출물·
    기존 게임 설치 파일·개발 환경의 저장 게임·시험 프로젝트(cpppj의 고정 검사 자료를 읽는다)는 넣지 않는다.
    솔루션 파일에서는 시험 프로젝트 항목을 지운다. 이미 있는 파일은 덮어쓰지 않는다.
.EXAMPLE
    .\dotnetpj\package-source-dotnetpj.bat "D:\dist\NetstormReborn-dotnetpj-src.zip"
#>
[CmdletBinding()]
param(
    # 만들 ZIP 파일 경로다. 비우면 입력받고, 빈 값이면 취소한다.
    [Parameter(Position = 0)]
    [string] $OutputFile
)

# 정의되지 않은 변수나 파일 오류가 불완전한 ZIP을 성공으로 표시하지 못하게 한다.
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
# 한국어 안내를 UTF-8로 출력한다.
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
# 저장소 루트는 이 스크립트가 있는 dotnetpj의 부모다.
$RepoRoot = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot)).TrimEnd('\', '/')
# 어느 깊이에서도 담지 않는 빌드·캐시 폴더 이름이다.
$ExcludedDirectories = @('bin', 'obj', '__pycache__', 'TestResults', '.vs', '.idea')
# 담지 않는 실행 파일·빌드 산출물·압축 파일 확장자다.
$ExcludedExtensions = @('.exe', '.dll', '.pdb', '.so', '.dylib', '.lib', '.obj', '.o', '.pyc', '.zip', '.user', '.suo', '.log', '.dmp')
# 확장자 밖에서 따로 빼는 파일이다. 개발 중 플레이로 생긴 저장 게임은 설치본마다 같은 이름·Fort ID를 갖게 한다.
$ExcludedFiles = @('assets/game-data/d/MyOnlineGame.fort')
# 빌드에 필요하지만 관리 에셋에 없으면 CD 폴더에서 가져오는 인트로 영상이다.
$Movies = @('englishintro2x.smk', 'germanintro2x.smk')

# 저장 위치를 받는다. 빈 값은 취소다.
if (-not $OutputFile) { $OutputFile = Read-Host '소스코드 배포 ZIP을 저장할 파일 경로 (빈 값이면 취소)' }
if ([string]::IsNullOrWhiteSpace($OutputFile)) { Write-Host '취소했습니다.'; exit 0 }
$OutputFile = [Environment]::ExpandEnvironmentVariables($OutputFile.Trim().Trim('"'))
if (-not [IO.Path]::IsPathRooted($OutputFile)) { $OutputFile = Join-Path (Get-Location).ProviderPath $OutputFile }
$OutputFile = [IO.Path]::GetFullPath($OutputFile)
if (Test-Path -LiteralPath $OutputFile) { Write-Host "이미 있는 파일은 덮어쓰지 않습니다: $OutputFile"; exit 1 }

# 저장소 상대 경로(/ 구분)를 키로, 읽을 실제 파일을 값으로 모은다.
$entries = New-Object 'System.Collections.Generic.SortedDictionary[string,string]' ([StringComparer]::Ordinal)

# 파일 하나를 제외 규칙에 맞춰 목록에 넣는다.
function Add-Entry([string] $FullPath) {
    $relative = $FullPath.Substring($RepoRoot.Length + 1).Replace('\', '/')
    $parts = $relative.Split('/')
    # 경로의 폴더 이름마다 빌드·캐시 폴더인지 본다.
    for ($i = 0; $i -lt $parts.Length - 1; $i++) { if ($ExcludedDirectories -contains $parts[$i]) { return } }
    if ($ExcludedExtensions -contains [IO.Path]::GetExtension($relative).ToLowerInvariant()) { return }
    if ($ExcludedFiles -contains $relative) { return }
    $entries[$relative] = $FullPath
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

# 인트로 영상이 관리 에셋에 없으면 CD 폴더의 두 파일을 에셋 자리에 담는다(원본은 읽기만 한다).
foreach ($movie in $Movies) {
    $key = "assets/game-data/MOVIE/$movie"
    if ($entries.ContainsKey($key)) { continue }
    $source = Join-Path $RepoRoot "originalCD\MOVIE\$movie"
    if (-not (Test-Path -LiteralPath $source)) { throw "인트로 영상이 없습니다: assets/game-data/MOVIE 또는 originalCD/MOVIE 에 $movie 를 두세요." }
    $entries[$key] = $source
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
        # 모은 파일을 상대 경로 그대로 담는다. 솔루션은 시험 프로젝트를 지운 내용을 담는다.
        foreach ($pair in $entries.GetEnumerator()) {
            if ($pair.Key -eq 'dotnetpj/Netstorm.sln') {
                $lines = [IO.File]::ReadAllLines($pair.Value, [Text.Encoding]::UTF8)
                $testIds = @{}
                # 시험 프로젝트의 고유 번호를 먼저 모은다.
                foreach ($row in $lines) { if ($row -match '^Project\(.*"tests[\\\"].*"(\{[0-9A-Fa-f-]+\})"\s*$') { $testIds[$Matches[1]] = $true } }
                $kept = New-Object Collections.Generic.List[string]
                $skipping = $false
                # 시험 프로젝트 블록과 그 번호가 있는 설정 줄을 뺀다.
                foreach ($row in $lines) {
                    if ($skipping) { if ($row -eq 'EndProject') { $skipping = $false }; continue }
                    $hit = $false
                    foreach ($id in $testIds.Keys) { if ($row.Contains($id)) { $hit = $true } }
                    if ($hit) { if ($row.StartsWith('Project(')) { $skipping = $true }; continue }
                    $kept.Add($row)
                }
                $entry = $zip.CreateEntry($pair.Key)
                $writer = New-Object IO.StreamWriter($entry.Open(), (New-Object Text.UTF8Encoding($true)))
                try { foreach ($row in $kept) { $writer.Write($row + "`r`n") } } finally { $writer.Dispose() }
            }
            else {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $pair.Value, $pair.Key)
            }
        }
    }
    finally { $zip.Dispose() }
}
finally { $stream.Dispose() }
[IO.File]::Move($partial, $OutputFile)
Write-Host "소스코드 배포 ZIP을 만들었습니다: $OutputFile ($($entries.Count)개 파일)"
Write-Host '빌드: 압축을 풀고 dotnetpj 폴더에서 dotnet build Netstorm.sln -c Release'
