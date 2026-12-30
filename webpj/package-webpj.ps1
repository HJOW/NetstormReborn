# webpj 배포 ZIP을 만든다(정적 웹 배포용). 담는 것은 webpj/www 전체(또는 축소판)와 허가문·실행 안내뿐이며 elecpj 코드는 들어가지 않는다.
# 사용법: .\webpj\package-webpj.ps1 [-OutputFile D:\배포\NetstormWeb.zip] [-Mode full|slim]
# 저장 파일명을 생략하면 입력받고 빈 값이면 취소한다. 범위(전체/축소)를 생략해도 입력받으며 빈 값이면 취소한다.
# 축소판은 번들(www/dist)에 이미 묶인 낱개 JavaScript와 번들 없는 디버그 페이지 debug.html을 뺀다. 번들에 묶이지 않는 service-worker.js는 남긴다(2026-12-31 E3081). 2026-12-23 WB04-E2941(WB-ZIPPKG-1)
#Requires -Version 5.1
[CmdletBinding()]
param(
    [AllowEmptyString()][string]$OutputFile, # 최종 ZIP 파일 경로다. 생략하면 입력받는다.
    [AllowEmptyString()][string]$Mode # 'full'(전체) 또는 'slim'(축소)이다. 생략하면 입력받는다.
)

[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false) # Windows PowerShell 5.1의 한글 출력을 UTF-8로 맞춘다.
$ErrorActionPreference = 'Stop' # 빌드·압축·게시 실패를 성공으로 보고하지 않는다.
$Project = $PSScriptRoot # webpj 폴더다.
$RepositoryRoot = [IO.Path]::GetFullPath((Join-Path $Project '..')) # 루트 LICENSE를 읽는 저장소다.
$WebRoot = Join-Path $Project 'www' # 배포 대상 정적 폴더다.
$TemporaryArchive = $null # 이번 실행이 만든 임시 파일만 실패 시 지운다.

try {
    if (-not $PSBoundParameters.ContainsKey('OutputFile')) { Write-Host ('정해 둔 배포판 폴더: ' + [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\dist')) + ' (clean.bat이 비우는 곳)'); $OutputFile = Read-Host '배포 ZIP 저장 위치와 파일명 (빈 값: 취소)' }
    if ([string]::IsNullOrWhiteSpace($OutputFile)) { Write-Output '취소했습니다.'; exit 0 }
    if (-not $PSBoundParameters.ContainsKey('Mode')) { $Mode = Read-Host '배포 범위: 1) 전체  2) 축소(번들하지 않은 js와 debug.html 제외) (빈 값: 취소)' }
    if ([string]::IsNullOrWhiteSpace($Mode)) { Write-Output '취소했습니다.'; exit 0 }
    switch ($Mode.Trim().ToLowerInvariant()) {
        { $_ -in '1', 'full', '전체' } { $Slim = $false; break }
        { $_ -in '2', 'slim', '축소' } { $Slim = $true; break }
        default { throw ('배포 범위는 1(full, 전체) 또는 2(slim, 축소)입니다: ' + $Mode) }
    }

    # .NET의 현재 폴더는 PowerShell 위치와 다를 수 있으므로 상대 경로는 PowerShell 현재 위치에 붙인다.
    $ArchivePath = $OutputFile.Trim().Trim('"')
    if (-not [IO.Path]::IsPathRooted($ArchivePath)) { $ArchivePath = Join-Path (Get-Location).ProviderPath $ArchivePath }
    $ArchivePath = [IO.Path]::GetFullPath($ArchivePath)
    if (Test-Path -LiteralPath $ArchivePath) { throw '같은 이름의 파일이 있습니다. 다른 저장 파일명을 지정하십시오.' }

    # 번들이 낡았으면 다시 만든다. Node 또는 의존성이 없으면 저장소의 번들을 그대로 쓴다.
    $Node = Get-Command node -ErrorAction SilentlyContinue
    if ($Node -and (Test-Path -LiteralPath (Join-Path $Project 'node_modules'))) {
        & $Node.Source (Join-Path $Project 'tools\ensure-bundle.js')
        if ($LASTEXITCODE -ne 0) { throw '웹 번들 빌드에 실패했습니다.' }
    } else {
        Write-Output 'Node 또는 webpj/node_modules가 없어 저장소의 번들을 그대로 담습니다.'
    }
    if (-not (Test-Path -LiteralPath (Join-Path $WebRoot 'dist\netstorm.bundle.js'))) { throw 'www/dist/netstorm.bundle.js가 없습니다. webpj에서 npm run build를 먼저 실행하십시오.' }

    $ArchiveDirectory = [IO.Path]::GetDirectoryName($ArchivePath) # 임시 파일과 최종 파일이 같은 볼륨이어야 한 번에 게시할 수 있다.
    [IO.Directory]::CreateDirectory($ArchiveDirectory) | Out-Null
    $TemporaryArchive = Join-Path $ArchiveDirectory ('.netstorm-web-' + [guid]::NewGuid().ToString('N') + '.zip.tmp')
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem

    # 빌드 안내는 압축에 직접 넣는다(정적 파일이라 별도 설치가 없다).
    $Readme = @"
NetStorm 11.01 웹 판 ($(if ($Slim) { '축소' } else { '전체' }) 배포본)

이 폴더를 정적 웹 서버의 문서 루트로 삼고 index.html을 엽니다. 파일을 직접 더블클릭(file://)하면 자료를 읽지 못합니다.
예: 이 폴더에서  python -m http.server 9803  또는  npx http-server -p 9803  을 실행하고 http://localhost:9803/ 을 엽니다.
저장과 설정은 브라우저의 localStorage에 남습니다.
https:// 또는 localhost로 열면 앱으로 설치할 수 있고, 한 번 연 뒤에는 네트워크 없이도 실행됩니다. dist/homepage.js 말고 다른 파일은 고치지 마십시오.

Serve this folder with any static web server and open index.html (file:// does not work).
"@

    $Stream = [IO.File]::Open($TemporaryArchive, [IO.FileMode]::CreateNew)
    try {
        $Zip = [IO.Compression.ZipArchive]::new($Stream, [IO.Compression.ZipArchiveMode]::Create)
        try {
            $Count = 0
            # 현재 웹 루트의 일반 파일만 담는다. 링크는 배포 자료로 쓰지 않는다.
            foreach ($File in Get-ChildItem -LiteralPath $WebRoot -Recurse -File -Force) {
                if ($File.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw ('배포 자료에 링크 파일이 있습니다: ' + $File.FullName) }
                $Relative = $File.FullName.Substring($WebRoot.Length + 1).Replace('\', '/')
                if ($Slim -and ($Relative -eq 'debug.html' -or (($Relative -like '*.js' -or $Relative -like '*.mjs') -and -not $Relative.StartsWith('dist/') -and $Relative -ne 'service-worker.js'))) { continue }
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($Zip, $File.FullName, $Relative, [IO.Compression.CompressionLevel]::Optimal)
                $Count++
            }
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($Zip, (Join-Path $RepositoryRoot 'LICENSE'), 'LICENSE-Netstorm.txt', [IO.Compression.CompressionLevel]::Optimal)
            $Entry = $Zip.CreateEntry('README-배포.txt', [IO.Compression.CompressionLevel]::Optimal)
            $Writer = [IO.StreamWriter]::new($Entry.Open(), [Text.UTF8Encoding]::new($true))
            try { $Writer.Write($Readme) } finally { $Writer.Dispose() }
        } finally { $Zip.Dispose() }
    } finally { $Stream.Dispose() }

    [IO.File]::Move($TemporaryArchive, $ArchivePath) # 완성된 ZIP만 최종 이름으로 게시한다.
    $TemporaryArchive = $null
    Write-Output ('배포 ZIP: ' + $ArchivePath + '  (웹 파일 ' + $Count + '개)')
} catch {
    [Console]::Error.WriteLine($_.Exception.Message) # 원인을 한 줄로 알리고 실패 종료코드를 유지한다.
    exit 1
} finally {
    if ($TemporaryArchive -and (Test-Path -LiteralPath $TemporaryArchive -PathType Leaf)) { Remove-Item -LiteralPath $TemporaryArchive -Force }
}
