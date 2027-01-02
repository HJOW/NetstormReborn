# Windows 배포 ZIP을 만든다. 매개변수가 없으면 저장 파일명을 묻고 빈 입력은 취소한다.
# 사용: powershell -File elecpj/tools/package-windows.ps1 -Architecture x64 [-OutputFile H:\배포\Netstorm.zip]
#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('x64', 'arm64')][string]$Architecture = 'x64', # 생성할 Electron 대상 아키텍처다.
    [AllowEmptyString()][string]$OutputFile # 사용자가 지정한 최종 ZIP 파일명이며 미지정 시에만 입력받는다.
)

[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false) # Windows PowerShell 5.1과 Node의 한글 출력을 UTF-8로 맞춘다.
$ErrorActionPreference = 'Stop' # 빌드/파일 게시 실패를 성공으로 보고하지 않는다.
$RepositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..')) # 원본을 쓰지 않고 이 저장소의 산출물만 만든다.
$TemporaryArchive = $null # 같은 출력 폴더의 이번 임시 파일만 실패 시 반납한다.
try {
    if (-not $PSBoundParameters.ContainsKey('OutputFile')) { Write-Host ('정해 둔 배포판 폴더: ' + [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\dist')) + ' (clean.bat이 비우는 곳)'); $OutputFile = Read-Host '배포 ZIP 저장 위치와 파일명 (빈 값: 취소)' }
    if ([string]::IsNullOrWhiteSpace($OutputFile)) { Write-Output '취소했습니다.'; exit 0 }
    $ArchivePath = $OutputFile.Trim().Trim('"') # 셸 명령 문자열로 해석하지 않는 실제 파일 경로다.
    # .NET의 현재 폴더는 PowerShell 위치와 다를 수 있으므로 상대 경로는 PowerShell 현재 위치에 붙인다. (2027-01-02)
    if (-not [IO.Path]::IsPathRooted($ArchivePath)) { $ArchivePath = Join-Path (Get-Location).ProviderPath $ArchivePath }
    $ArchivePath = [IO.Path]::GetFullPath($ArchivePath)
    if (Test-Path -LiteralPath $ArchivePath) { throw '같은 이름의 파일이 있습니다. 다른 저장 파일명을 지정하십시오.' }
    $ArchiveDirectory = [IO.Path]::GetDirectoryName($ArchivePath) # 임시 파일과 최종 파일이 같은 볼륨에 있어야 원자적으로 게시할 수 있다.
    [IO.Directory]::CreateDirectory($ArchiveDirectory) | Out-Null
    $NodeCommand = (Get-Command node -ErrorAction Stop).Source # PATH에서 찾은 개발 도구의 실제 파일명이다.
    $NpmCommand = (Get-Command npm.cmd -ErrorAction Stop).Source
    foreach ($Project in @('webpj', 'elecpj')) { # 공유 웹과 Electron 번들을 모두 현재 소스에서 만든다.
        & $NpmCommand --prefix (Join-Path $RepositoryRoot $Project) run build
        if ($LASTEXITCODE -ne 0) { throw ($Project + ' 빌드에 실패했습니다.') }
    }
    $PackageOutput = @(& $NodeCommand (Join-Path $PSScriptRoot 'package.mjs') --platform win32 --arch $Architecture) # 경로를 별도 인수로 전달한다.
    if ($LASTEXITCODE -ne 0) { throw 'Electron 패키징에 실패했습니다.' }
    $PackageInfo = $PackageOutput[-1] | ConvertFrom-Json # 고정 도구의 마지막 JSON 행이 완성된 실행 폴더를 가리킨다.
    $PackageDirectory = [IO.Path]::GetFullPath($PackageInfo.directory)
    $ExpectedPackagesRoot = [IO.Path]::GetFullPath((Join-Path $RepositoryRoot 'elecpj\out\packages')) + [IO.Path]::DirectorySeparatorChar
    if (-not $PackageDirectory.StartsWith($ExpectedPackagesRoot, [StringComparison]::OrdinalIgnoreCase)) { throw '패키징 출력이 허용된 폴더 밖입니다.' }
    $TemporaryArchive = Join-Path $ArchiveDirectory ('.netstorm-' + [guid]::NewGuid().ToString('N') + '.zip.tmp')
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($PackageDirectory, $TemporaryArchive, [IO.Compression.CompressionLevel]::Optimal, $false)
    [IO.File]::Move($TemporaryArchive, $ArchivePath) # 기존 파일을 덮지 않고 완성된 ZIP만 최종 이름으로 게시한다.
    $TemporaryArchive = $null
    Write-Output ('배포 ZIP: ' + $ArchivePath)
} catch {
    [Console]::Error.WriteLine($_.Exception.Message) # 사용자에게 원인을 한 줄로 알리고 실패 종료코드를 유지한다.
    exit 1
} finally {
    # 자신의 고유 임시 파일만 삭제한다. 폴더/기존 ZIP/사용자 저장 파일은 삭제하지 않는다.
    if ($TemporaryArchive -and (Test-Path -LiteralPath $TemporaryArchive -PathType Leaf)) { Remove-Item -LiteralPath $TemporaryArchive -Force }
}
