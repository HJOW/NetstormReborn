<#
.SYNOPSIS
    흩어져 있는 예전 배포판과 빌드 산출물을 찾아 크기를 보여 주고, 확인을 받아 지운다. 보통은 저장소 루트의 clean.bat이 부른다.

.DESCRIPTION
    이름이 아니라 내용으로 판정한다.
    - dist: 배포판 폴더 dist의 모든 파일. 여기서는 보여 주고 확인만 받으며, 지우는 일은 clean.bat이 한다.
    - old: 게임 배포판(실행 파일과 배포 전용 파일이 함께 있는 폴더·압축 파일), 웹 배포판, 소스 배포판, elecpj\out\packages의 패키징 결과.
    - artifacts: extracted 안의 .NET 산출물 폴더에 있는 bin과 obj. 같은 폴더의 로그·기록은 남긴다.
    - build: 개발용 빌드(cpppj\build, cpppj\build-*, cpppj\out, dotnetpj 프로젝트의 bin과 obj, elecpj\app\dist).
    지우지 않는 것: Git이 관리하는 파일이 든 폴더, 보존 자료(extracted의 evidence·refined·webpj-oracle·dotnet-oracle-data), 원본 게임, 연결 폴더(정션)의 너머.
    실행 중인 프로그램이 든 폴더는 건너뛴다. 지우는 동작은 되돌릴 수 없다. (2026-12-30 신규)

.PARAMETER Target
    list(목록만), dist, old, artifacts, build, all(dist·old·artifacts) 가운데 하나다. 생략하면 메뉴에서 고른다.
    dist-result는 clean.bat이 dist를 지운 뒤 결과를 확인할 때만 쓴다.

.PARAMETER Option
    /y를 주면 확인 질문을 건너뛴다. dist-result에서는 앞 단계의 종료 코드다.

.OUTPUTS
    종료 코드 0 완료·취소, 1 실패, 10 dist 삭제 승인, 11 dist 삭제 승인(다른 묶음에는 지우지 못한 것이 있음).

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\clean-outputs.ps1 list
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Position = 0)][string]$Target, # 지울 묶음이다. 비어 있으면 메뉴를 보인다.
    [Parameter(Position = 1)][string]$Option # /y 또는 dist-result의 앞 단계 종료 코드다.
)

[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false) # Windows PowerShell 5.1의 한글 출력을 UTF-8로 맞춘다.
$ErrorActionPreference = 'Stop' # 조사 실패를 '지울 것이 없음'으로 보고하지 않는다.
$Root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')).TrimEnd('\') # 저장소 루트다. 이 밖은 지우지 않는다.
# 흩어진 산출물을 찾을 폴더다. 모두 Git에서 제외된 곳이다.
$SearchRoots = @('extracted', 'elecpj\out', 'elecpj\extracted', 'webpj\extracted')
# 근거·비교 자료라 안쪽을 보지도 지우지도 않는 폴더다. 새 보존 폴더가 생기면 여기에 더한다.
$Protected = @('extracted\evidence', 'extracted\refined', 'extracted\webpj-oracle', 'extracted\dotnet-oracle-data')
$Dist = Join-Path $Root 'dist' # 앞으로 만드는 배포판을 두는 폴더다. Git에서 제외된다.
# 묶음 이름과 설명이다. 화면에 이 순서로 보여 준다.
$Titles = [ordered]@{ old = '예전 배포판'; artifacts = '시험용 .NET 빌드 산출물'; build = '개발용 빌드(지우면 다시 빌드해야 함)' }

# clean.bat이 dist를 지운 뒤의 확인이다. 남은 것이 있으면 이름을 알리고 실패로 끝낸다.
if ($Target -eq 'dist-result') {
    $left = @(Get-ChildItem -LiteralPath $Dist -Force -ErrorAction SilentlyContinue)
    if ($left.Count) { Write-Host '배포판 폴더에 지우지 못한 파일이 있습니다. 실행 중인 게임이나 열어 둔 파일을 닫고 다시 실행하십시오.'; $left | ForEach-Object { Write-Host ('  ' + $_.FullName) }; exit 1 }
    Write-Host ('배포판 폴더를 비웠습니다: ' + $Dist)
    if ($Option -eq '11') { exit 1 } # 다른 묶음의 실패를 숨기지 않는다.
    exit 0
}

if ([string]::IsNullOrWhiteSpace($Target)) { # 인자가 없으면 번호로 고르게 한다.
    Write-Host ''
    Write-Host ' 지울 대상을 고르십시오. 원본 게임과 소스는 지우지 않습니다.'
    Write-Host '   1. 배포판 폴더 비우기      dist'
    Write-Host '   2. 예전 배포판             extracted, elecpj\out 등에 흩어진 것'
    Write-Host '   3. 시험용 빌드 산출물      extracted 안의 .NET bin, obj'
    Write-Host '   4. 개발용 빌드             cpppj\build 등. 지우면 다시 빌드해야 함'
    Write-Host '   5. 1, 2, 3을 모두'
    Write-Host '   6. 지우지 않고 목록만 보기'
    Write-Host ''
    $choice = Read-Host '번호 (빈 값: 취소)'
    if ([string]::IsNullOrWhiteSpace($choice)) { Write-Host '취소했습니다.'; exit 0 }
    $Target = @{ '1' = 'dist'; '2' = 'old'; '3' = 'artifacts'; '4' = 'build'; '5' = 'all'; '6' = 'list' }[$choice.Trim()]
    if (-not $Target) { Write-Host '1부터 6까지의 번호를 입력하십시오.'; exit 1 }
}
if (@('list', 'dist', 'old', 'artifacts', 'build', 'all') -notcontains $Target) { Write-Host '알 수 없는 대상입니다. list, dist, old, artifacts, build, all 가운데 하나를 쓰십시오.'; exit 1 }
if ($Option -and $Option -ne '/y') { Write-Host ('알 수 없는 옵션입니다: ' + $Option); exit 1 }
$Yes = $Option -eq '/y' # 확인 질문을 건너뛸지다.

# 파일 수십만 개를 빨리 훑는 조사기다. 연결 폴더는 따라가지 않으며 아무것도 쓰거나 지우지 않는다.
Add-Type -ReferencedAssemblies 'System.IO.Compression', 'System.IO.Compression.FileSystem', 'System.Core' -TypeDefinition @'
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// 지울 후보 하나다. Kind는 묶음 이름, Path는 전체 경로, Size는 바이트 크기다.
public sealed class CleanItem { public string Kind; public string Path; public bool IsDirectory; public long Size; }

// 폴더를 훑어 배포판과 .NET 산출물을 찾는 조사기다. Find로 찾고 Measure로 폴더 크기를 잰다.
public static class CleanScanner {
    // 긴 경로도 열 수 있는 형태로 바꾼다.
    static string Long(string path) { return path.StartsWith(@"\\") ? path : @"\\?\" + path; }
    // 긴 경로 표시를 뗀 보통 경로로 되돌린다.
    static string Plain(string path) { return path.StartsWith(@"\\?\") ? path.Substring(4) : path; }
    // 한 폴더의 항목을 읽는다. 읽을 수 없는 폴더는 빈 목록으로 본다(지우지 않는다).
    static FileSystemInfo[] Entries(string path) { try { return new DirectoryInfo(Long(path)).GetFileSystemInfos(); } catch (IOException) { return new FileSystemInfo[0]; } catch (UnauthorizedAccessException) { return new FileSystemInfo[0]; } }
    // 연결 폴더(정션·심볼릭 링크)인지 본다.
    static bool IsLink(FileSystemInfo entry) { return (entry.Attributes & FileAttributes.ReparsePoint) != 0; }

    // 배포판 루트의 파일·폴더 이름(소문자, / 구분)으로 종류를 판정한다. has는 상대 경로가 있는지 묻는다.
    static bool IsDistribution(Func<string, bool> has) {
        bool game = has("netstorm.exe") || has("netstorm");
        if (game && has("build_info.txt") && has("licenses") | has("license.txt") | has("fonts")) return true; // cpppj·dotnetpj
        if (game && has("resources.pak") && has("license-netstorm.txt") && has("resources/app")) return true; // elecpj
        if (has("index.html") && has("license-netstorm.txt") && has("dist/netstorm.bundle.js")) return true; // webpj
        return false;
    }
    // 압축 파일 안의 이름만 읽어 배포판인지 본다. 읽을 수 없으면 배포판으로 보지 않는다.
    static bool IsDistributionArchive(string path) {
        try {
            if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) {
                var names = new HashSet<string>();
                using (var stream = new FileStream(Long(path), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Read)) {
                    // 각 항목과 그 상위 폴더 이름을 모두 등록한다.
                    foreach (var entry in zip.Entries) { var name = entry.FullName.Replace('\\', '/').Trim('/').ToLowerInvariant(); while (name.Length > 0 && names.Add(name)) { int cut = name.LastIndexOf('/'); if (cut < 0) break; name = name.Substring(0, cut); } }
                }
                var tops = names.Where(name => name.IndexOf('/') < 0).ToList(); string prefix = tops.Count == 1 ? tops[0] + "/" : ""; // 전체를 감싼 폴더 하나는 벗겨서 본다.
                Func<string, bool> has = name => names.Contains(prefix + name);
                if (IsDistribution(has)) return true;
                return has("agents.md") && (has("dotnetpj/package-source-dotnetpj.ps1") || has("elecpj/package-source-elecpj.ps1")); // 소스 배포판
            }
            // dotnetpj의 Linux 배포판(tar.gz)은 첫 항목이 NetstormReborn 폴더다.
            using (var stream = new FileStream(Long(path), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var gzip = new GZipStream(stream, CompressionMode.Decompress)) { var head = new byte[100]; int read = gzip.Read(head, 0, head.Length); var first = Encoding.ASCII.GetString(head, 0, Math.Max(read, 0)); return first.StartsWith("NetstormReborn/") || first.StartsWith("./NetstormReborn/"); }
        } catch (InvalidDataException) { return false; } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
    }

    // roots 아래를 훑어 후보를 모은다. excluded는 들어가지 않는 폴더다. 찾은 폴더의 안쪽은 다시 보지 않는다.
    public static CleanItem[] Find(string[] roots, string[] excluded, string packages) {
        var skip = new HashSet<string>(excluded, StringComparer.OrdinalIgnoreCase); var found = new ConcurrentBag<CleanItem>();
        var queue = new BlockingCollection<string>(); int open = 0;
        foreach (var root in roots) { if (Directory.Exists(root) && (File.GetAttributes(root) & FileAttributes.ReparsePoint) == 0) { Interlocked.Increment(ref open); queue.Add(root); } } // 시작 폴더를 넣는다.
        if (open == 0) return new CleanItem[0];
        // 여러 작업자가 폴더를 하나씩 꺼내 판정하고 하위 폴더를 다시 넣는다.
        Parallel.For(0, Math.Min(8, Math.Max(2, Environment.ProcessorCount)), worker => {
            foreach (var path in queue.GetConsumingEnumerable()) {
                try {
                    var entries = Entries(path); var names = new HashSet<string>(entries.Select(entry => entry.Name.ToLowerInvariant()));
                    Func<string, bool> has = name => { int cut = name.IndexOf('/'); return cut < 0 ? names.Contains(name) : names.Contains(name.Substring(0, cut)) && (File.Exists(Long(Path.Combine(path, name.Replace('/', '\\')))) || Directory.Exists(Long(Path.Combine(path, name.Replace('/', '\\'))))); };
                    bool root = roots.Contains(path, StringComparer.OrdinalIgnoreCase);
                    if (!root && IsDistribution(has)) { found.Add(new CleanItem { Kind = "old", Path = path, IsDirectory = true }); continue; }
                    // .NET 산출물: bin이나 obj 안에 이 프로젝트의 이름이 있거나, 프로젝트 파일 옆의 bin·obj다.
                    bool project = names.Any(name => name.EndsWith(".csproj")) && has("obj/project.assets.json"); var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    bool output = false;
                    foreach (var name in new[] { "bin", "obj" }) if (names.Contains(name) && !output) output = Entries(Path.Combine(path, name)).Any(entry => entry is DirectoryInfo && entry.Name.StartsWith("Netstorm.", StringComparison.OrdinalIgnoreCase));
                    if (project || output) foreach (var entry in entries) { var lower = entry.Name.ToLowerInvariant(); if (entry is DirectoryInfo && !IsLink(entry) && (lower == "bin" || lower == "obj")) { taken.Add(entry.Name); found.Add(new CleanItem { Kind = "artifacts", Path = Plain(entry.FullName), IsDirectory = true }); } }
                    // 나머지 항목을 살핀다: 압축 파일은 내용을 보고, 하위 폴더는 뒤에 다시 판정한다.
                    foreach (var entry in entries) {
                        var full = Plain(entry.FullName); if (IsLink(entry) || taken.Contains(entry.Name)) continue;
                        var file = entry as FileInfo;
                        if (file != null) { var lower = file.Name.ToLowerInvariant(); if ((lower.EndsWith(".zip") || lower.EndsWith(".tar.gz")) && file.Length > 1000000 && IsDistributionArchive(full)) found.Add(new CleanItem { Kind = "old", Path = full, Size = file.Length }); continue; }
                        if (skip.Contains(full) || entry.Name == ".git" || entry.Name == "node_modules") continue;
                        if (path.Equals(packages, StringComparison.OrdinalIgnoreCase) && entry.Name.StartsWith("build-")) { found.Add(new CleanItem { Kind = "old", Path = full, IsDirectory = true }); continue; }
                        Interlocked.Increment(ref open); queue.Add(full);
                    }
                } finally { if (Interlocked.Decrement(ref open) == 0) queue.CompleteAdding(); }
            }
        });
        return found.OrderBy(item => item.Path, StringComparer.OrdinalIgnoreCase).ToArray();
    }
    // 폴더 후보의 크기를 잰다. 연결 폴더의 너머는 세지 않는다.
    public static void Measure(CleanItem[] items) {
        Parallel.ForEach(items.Where(item => item.IsDirectory), new ParallelOptions { MaxDegreeOfParallelism = 8 }, item => {
            long size = 0; var stack = new Stack<string>(); stack.Push(item.Path);
            // 하위 폴더를 차례로 열어 파일 크기를 더한다.
            while (stack.Count > 0) foreach (var entry in Entries(stack.Pop())) { if (IsLink(entry)) continue; var file = entry as FileInfo; if (file != null) size += file.Length; else stack.Push(Plain(entry.FullName)); }
            item.Size = size;
        });
    }
}
'@

# 바이트 수를 읽기 쉬운 단위로 바꾼다.
function Format-Size([long]$Bytes) { if ($Bytes -ge 1GB) { return '{0:N1} GB' -f ($Bytes / 1GB) } return '{0:N1} MB' -f ($Bytes / 1MB) }

# 개발용 빌드 폴더를 후보로 만든다. 정해진 위치만 보며 .NET 프로젝트는 프로젝트 파일 옆의 bin·obj만 고른다.
function Get-BuildItems {
    $paths = New-Object System.Collections.Generic.List[string]
    foreach ($relative in @('cpppj\build', 'cpppj\out', 'elecpj\app\dist')) { $paths.Add((Join-Path $Root $relative)) }
    Get-ChildItem -LiteralPath (Join-Path $Root 'cpppj') -Directory -Filter 'build-*' -ErrorAction SilentlyContinue | ForEach-Object { $paths.Add($_.FullName) }
    $dotnet = Join-Path $Root 'dotnetpj'
    # 프로젝트마다 옆에 있는 두 산출물 폴더를 더한다. 산출물 안에 복사된 프로젝트 파일은 보지 않는다.
    if (Test-Path -LiteralPath $dotnet) { Get-ChildItem -LiteralPath $dotnet -Recurse -Filter '*.csproj' -File | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } | ForEach-Object { foreach ($name in @('bin', 'obj')) { $paths.Add((Join-Path $_.DirectoryName $name)) } } }
    foreach ($path in ($paths | Sort-Object -Unique)) { # 실제로 있고 연결 폴더가 아닌 것만 남긴다.
        $entry = Get-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        if ($entry -and $entry.PSIsContainer -and -not ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)) { New-Object CleanItem -Property @{ Kind = 'build'; Path = $path; IsDirectory = $true } }
    }
}

# Git이 관리하는 파일이 든 후보를 뺀다. 저장소가 있는데 목록을 얻지 못하면 안전하게 멈춘다.
function Select-Untracked([object[]]$Items) {
    if (-not (Test-Path -LiteralPath (Join-Path $Root '.git'))) { return $Items }
    $tracked = @(& git -C $Root -c core.quotepath=off ls-files -- extracted elecpj/out elecpj/extracted elecpj/app webpj/extracted cpppj/build 'cpppj/build-*' cpppj/out ':(glob)dotnetpj/**/bin/**' ':(glob)dotnetpj/**/obj/**')
    if ($LASTEXITCODE -ne 0) { throw 'Git 관리 파일을 확인하지 못해 멈춥니다.' }
    if ($tracked.Count -eq 0) { return $Items }
    $files = @($tracked | ForEach-Object { Join-Path $Root $_.Replace('/', '\') })
    return @($Items | Where-Object { $item = $_; $inside = $item.Path + '\'; -not ($files | Where-Object { $_ -eq $item.Path -or $_.StartsWith($inside, [StringComparison]::OrdinalIgnoreCase) } | Select-Object -First 1) })
}

# 후보 하나를 지우고 성공했는지 돌려준다. 루트 밖이거나 보존 폴더면 거부한다. rd는 연결 폴더를 따라가지 않는다.
function Remove-CleanItem([object]$Item) {
    $full = [IO.Path]::GetFullPath($Item.Path)
    if (-not $full.StartsWith($Root + '\', [StringComparison]::OrdinalIgnoreCase)) { throw ('저장소 밖의 경로입니다: ' + $full) }
    foreach ($relative in $Protected) { $keep = Join-Path $Root $relative; if ($full -eq $keep -or $full.StartsWith($keep + '\', [StringComparison]::OrdinalIgnoreCase) -or $keep.StartsWith($full + '\', [StringComparison]::OrdinalIgnoreCase)) { throw ('보존 자료입니다: ' + $full) } }
    if ($Item.IsDirectory) { & "$env:SystemRoot\System32\cmd.exe" /d /c rd /s /q "\\?\$full" 2>$null | Out-Null; return -not (Test-Path -LiteralPath $full) }
    try { [IO.File]::SetAttributes($full, [IO.FileAttributes]::Normal); [IO.File]::Delete($full); return $true } catch { return $false }
}

try {
    $kinds = switch ($Target) { 'list' { @('old', 'artifacts', 'build') } 'all' { @('old', 'artifacts') } 'dist' { @() } default { @($Target) } } # 이번에 볼 묶음이다.
    $kinds = @($kinds); $withDist = @('list', 'dist', 'all') -contains $Target # dist도 이번 대상인지다.
    if (-not (Test-Path -LiteralPath $Dist)) { [IO.Directory]::CreateDirectory($Dist) | Out-Null }
    if ($kinds.Count) { Write-Host '지울 수 있는 파일을 찾는 중입니다. 파일이 많으면 1분 넘게 걸릴 수 있습니다.' }
    $items = @()
    if ($kinds -contains 'old' -or $kinds -contains 'artifacts') {
        $items += [CleanScanner]::Find([string[]]@($SearchRoots | ForEach-Object { Join-Path $Root $_ }), [string[]]@($Protected | ForEach-Object { Join-Path $Root $_ }), (Join-Path $Root 'elecpj\out\packages'))
    }
    if ($kinds -contains 'build') { $items += @(Get-BuildItems) }
    $items = @(Select-Untracked @($items | Where-Object { $kinds -contains $_.Kind }))
    # 실행 중인 프로그램이 든 폴더는 일부만 지워져 망가질 수 있으므로 통째로 건너뛴다.
    $running = @(Get-Process -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Path } catch { } } | Where-Object { $_ -and $_.StartsWith($Root + '\', [StringComparison]::OrdinalIgnoreCase) } | Sort-Object -Unique)
    $busy = @($items | Where-Object { $prefix = $_.Path + '\'; $running | Where-Object { $_.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase) } })
    $items = @($items | Where-Object { $busy -notcontains $_ })
    [CleanScanner]::Measure([CleanItem[]]$items)
    foreach ($item in $busy) { Write-Host ('  실행 중이라 건너뜁니다: ' + $item.Path.Substring($Root.Length + 1)) }

    $distEntries = @(); $distSize = [long]0
    if ($withDist) { # 배포판 폴더는 이름과 크기를 모두 보여 준다.
        $distEntries = @(Get-ChildItem -LiteralPath $Dist -Force); $folder = New-Object CleanItem -Property @{ Kind = 'dist'; Path = $Dist; IsDirectory = $true }; [CleanScanner]::Measure([CleanItem[]]@($folder)); $distSize = $folder.Size
        Write-Host ''; Write-Host ('[배포판 폴더] {0}: {1}개, {2}' -f $Dist, $distEntries.Count, (Format-Size $distSize)); $distEntries | ForEach-Object { Write-Host ('  ' + $_.Name) }
    }
    foreach ($kind in $kinds) { # 묶음마다 개수·크기와 경로를 큰 것부터 보여 준다.
        $group = @($items | Where-Object Kind -eq $kind | Sort-Object Size -Descending); $total = ($group | Measure-Object Size -Sum).Sum
        Write-Host ''; Write-Host ('[{0}] {1}곳, {2}' -f $Titles[$kind], $group.Count, (Format-Size ([long]$total)))
        $shown = if ($Target -eq 'list') { $group.Count } else { 20 } # 지울 때는 큰 것 20곳만 보이고, 전체는 list로 본다.
        foreach ($item in ($group | Select-Object -First $shown)) { Write-Host ('  {0,10}  {1}' -f (Format-Size $item.Size), $item.Path.Substring($Root.Length + 1)) }
        if ($group.Count -gt $shown) { Write-Host ('  … 그 밖에 {0}곳. 전체 목록은 clean.bat list 로 볼 수 있습니다.' -f ($group.Count - $shown)) }
    }
    if ($Target -eq 'list') { exit 0 }
    if ($items.Count + $distEntries.Count -eq 0) { Write-Host ''; Write-Host '지울 것이 없습니다.'; exit 0 }

    $sum = $distSize + [long](($items | Measure-Object Size -Sum).Sum)
    Write-Host ''; Write-Host '시험이나 빌드가 도는 중이면 끝난 뒤에 실행하십시오.'
    if (-not $Yes) {
        $answer = Read-Host ('위 {0}곳({1})을 완전히 지울까요? 되돌릴 수 없습니다 (y/N)' -f ($items.Count + $distEntries.Count), (Format-Size $sum))
        # 정확히 y를 받았을 때만 지운다. 입력이 끊기면 Read-Host가 빈 문자열도 null도 아닌 값을 돌려주므로 문자열로 바꿔 비교한다.
        $agreed = ([string]$answer).Trim() -eq 'y'
        if (-not $agreed) { Write-Host '지우지 않았습니다.'; exit 0 }
    }
    $freed = [long]0; $failed = @(); $index = 0
    foreach ($item in $items) { # 하나씩 지우고 실패는 모아 마지막에 알린다.
        $index++; Write-Host ('  ({0}/{1}) {2}' -f $index, $items.Count, $item.Path.Substring($Root.Length + 1))
        if (Remove-CleanItem $item) { $freed += $item.Size } else { $failed += $item }
    }
    if ($items.Count) { Write-Host '' } # 다른 묶음을 지운 결과만 여기서 알린다.
    if ($items.Count) { Write-Host ('{0}곳을 지워 {1}를 확보했습니다.' -f ($items.Count - $failed.Count), (Format-Size $freed)) }
    if ($failed.Count) { Write-Host '다음은 다 지우지 못했습니다. 사용 중인 파일을 닫고 다시 실행하십시오.'; $failed | ForEach-Object { Write-Host ('  ' + $_.Path) } }
    if ($distEntries.Count) { if ($failed.Count) { exit 11 } exit 10 } # clean.bat에 dist 삭제가 승인됐음을 알린다.
    if ($failed.Count) { exit 1 }
    exit 0
} catch {
    [Console]::Error.WriteLine($_.Exception.Message) # 원인을 한 줄로 알리고 실패 종료코드를 유지한다.
    exit 1
}
