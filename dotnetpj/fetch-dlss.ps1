<#
.SYNOPSIS
    DLSS를 넣어 빌드하는 데 필요한 NVIDIA DLSS SDK 310.9.16의 파일 11개를 공식 GitHub에서 받는다.

.DESCRIPTION
    받은 파일은 dotnetpj/third_party/nvidia-dlss 에 둔다. 다음 빌드부터 DLSS가 자동으로 들어간다.
    SDK를 따로 설치할 필요가 없고, 빌드만 할 때는 NVIDIA 그래픽 카드도 필요 없다.
    실행하면 NVIDIA RTX SDKs License에 동의하는 것이 되므로, 빌드나 배포 스크립트가 대신 부르지 않는다.
    PC마다 한 번만 직접 실행한다. 인터넷이 없는 PC에는 받아 둔 폴더를 복사하고 -Check 로 확인한다.

    - 태그가 옮겨져도 같은 파일을 받도록 커밋 번호로 주소를 고정한다.
    - 모든 파일의 SHA-256이 맞을 때만 폴더에 넣는다. 하나라도 실패하면 폴더를 바꾸지 않는다.
    - 이미 맞는 파일은 다시 받지 않는다. 내용이 다른 파일이 있으면 멈추며, 바꾸려면 -Force 를 준다.
    (2027-01-03 신규. SDK가 없는 PC에서도 DLSS가 든 배포본을 만들 수 있게 하려고 추가)

.PARAMETER Check
    받지 않고 지금 있는 파일만 확인한다. 모두 맞으면 종료 코드 0, 아니면 1이다.

.PARAMETER Force
    내용이 다른 파일을 정해진 판으로 바꾼다.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File dotnetpj\fetch-dlss.ps1

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File dotnetpj\fetch-dlss.ps1 -Check
#>
[CmdletBinding()]
param(
    # 켜면 네트워크를 쓰지 않고 파일의 유무와 해시만 본다.
    [switch] $Check,
    # 켜면 해시가 다른 기존 파일을 덮어쓴다.
    [switch] $Force
)

# 정의되지 않은 변수와 모든 오류에서 멈춰 불완전한 SDK를 남기지 않는다.
Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'
# Windows PowerShell 5.1은 진행 막대를 그리느라 내려받기가 크게 느려져 끈다.
$ProgressPreference = 'SilentlyContinue'

# SDK를 두는 폴더다. Netstorm.Game.csproj와 native/dlss/CMakeLists.txt가 이 자리를 읽는다.
$SdkRoot = Join-Path $PSScriptRoot 'third_party\nvidia-dlss'
# 태그 v310.9.16이 가리키는 커밋이다.
$Commit = '9981c6350dc58c0ce21f024fd65e31e851c31689'
# 파일을 받는 공식 저장소의 주소다.
$BaseUrl = "https://raw.githubusercontent.com/NVIDIA/DLSS/$Commit"
# 받을 파일이다. Name은 둘 이름, Path는 저장소의 위치, Hash는 SHA-256이다. 판을 바꿀 때는 README.ko.md와 함께 고친다.
$Files = @(
    @{ Name = 'LICENSE.txt'; Path = 'LICENSE.txt'; Hash = 'd4216e39ebef5f9b50a6712ebb37beeb5379862a67733a9999c651f21592aaf0' },
    @{ Name = 'nvsdk_ngx_s.lib'; Path = 'lib/Windows_x86_64/x64/nvsdk_ngx_s.lib'; Hash = '7b9a5239c1145af5f645ab472aa066f9ea79db36ac819562312aae69d65f3765' },
    @{ Name = 'nvngx_dlss.dll'; Path = 'lib/Windows_x86_64/rel/nvngx_dlss.dll'; Hash = 'd00b5b0ab29c3ca101b70c3a5ecb3a01b7ef33766a3383a28a18623083e6123e' },
    @{ Name = 'include/nvsdk_ngx.h'; Path = 'include/nvsdk_ngx.h'; Hash = 'dc38e7467cf415379c9d12ae1b6e4a494c453ed92720fb53e92aecb523e7b848' },
    @{ Name = 'include/nvsdk_ngx_defs.h'; Path = 'include/nvsdk_ngx_defs.h'; Hash = 'ea23f33497cd274860d1c25a97644fce807dcb0037c594547203343103fad03e' },
    @{ Name = 'include/nvsdk_ngx_defs_vk.h'; Path = 'include/nvsdk_ngx_defs_vk.h'; Hash = '0a24d0861ace7d6b9362a67b7f08bea1b33ea123c5ce730b19133de8a891d031' },
    @{ Name = 'include/nvsdk_ngx_helpers.h'; Path = 'include/nvsdk_ngx_helpers.h'; Hash = '5bcbadfe7478b802cf6d3aca4dc5ddd7d0889b99726e69c63f9e9bd555f44471' },
    @{ Name = 'include/nvsdk_ngx_helpers_d3d.h'; Path = 'include/nvsdk_ngx_helpers_d3d.h'; Hash = 'ec75224f36ed6580baaf250fa83620405ad81a1d98c2c436654a0c9cf6a6b8ba' },
    @{ Name = 'include/nvsdk_ngx_helpers_vk.h'; Path = 'include/nvsdk_ngx_helpers_vk.h'; Hash = 'c192bff72138f12f770db48e12c1d8f712dfc81ea0e8e055ebb27d8dd1b31623' },
    @{ Name = 'include/nvsdk_ngx_params.h'; Path = 'include/nvsdk_ngx_params.h'; Hash = '943bc8cc5cdae03b6303016fbad3183636f2335ae27a2d18776798c3b4efabbc' },
    @{ Name = 'include/nvsdk_ngx_vk.h'; Path = 'include/nvsdk_ngx_vk.h'; Hash = '2d364ce7132881eb669e9498fd570d74cba563b1fbebc82c235f8e1ad2dd8b6d' }
)

# 파일 하나의 상태를 '없음', '다름', '정상' 중 하나로 돌려준다.
function Get-FileState {
    param([string] $Path, [string] $Hash) # 검사할 경로와 기대하는 SHA-256이다.
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return '없음' }
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ine $Hash) { return '다름' }
    return '정상'
}

# 최종 종료 코드다. 성공은 0, 실패는 1이다.
$exitCode = 0
# 받는 동안 쓰는 임시 폴더다. 끝나면 지운다.
$temporary = $null
try {
    $pending = @()
    # 파일마다 지금 상태를 보고 맞지 않는 것만 모은다.
    foreach ($file in $Files) {
        $state = Get-FileState -Path (Join-Path $SdkRoot $file.Name) -Hash $file.Hash
        if ($state -ne '정상') { $pending += [pscustomobject]@{ File = $file; State = $state } }
    }
    if ($pending.Count -eq 0) {
        Write-Host ("DLSS SDK 310.9.16의 파일 {0}개가 모두 맞습니다: {1}" -f $Files.Count, $SdkRoot)
        exit 0
    }
    if ($Check) {
        # 맞지 않는 파일을 모두 알려 준다.
        foreach ($item in $pending) { Write-Host ('  {0}: {1}' -f $item.State, $item.File.Name) }
        throw 'DLSS SDK 파일이 빠졌거나 정해진 판과 다릅니다.'
    }
    $different = @($pending | Where-Object { $_.State -eq '다름' } | ForEach-Object { $_.File.Name })
    if ($different.Count -gt 0 -and -not $Force) {
        throw ('내용이 다른 파일이 이미 있어 멈췄습니다. 310.9.16으로 바꾸려면 -Force 를 주세요: ' + ($different -join ', '))
    }

    Write-Host "NVIDIA DLSS SDK 310.9.16을 받습니다. 받으면 다음 라이선스에 동의하는 것이 됩니다."
    Write-Host "  https://github.com/NVIDIA/DLSS/blob/$Commit/LICENSE.txt"
    # Windows PowerShell 5.1의 기본값에는 TLS 1.2가 빠져 있을 수 있다.
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $temporary = Join-Path ([IO.Path]::GetTempPath()) ('netstorm-dlss-' + [Guid]::NewGuid().ToString('N'))
    # 필요한 파일을 임시 폴더에 받고 하나씩 해시를 확인한다.
    foreach ($item in $pending) {
        $target = Join-Path $temporary $item.File.Name
        New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
        Write-Host ('  받는 중: ' + $item.File.Name)
        Invoke-WebRequest -Uri "$BaseUrl/$($item.File.Path)" -OutFile $target -UseBasicParsing
        if ((Get-FileState -Path $target -Hash $item.File.Hash) -ne '정상') { throw "받은 파일의 SHA-256이 다릅니다: $($item.File.Name)" }
    }
    # 모두 확인한 뒤에만 SDK 폴더로 옮긴다.
    foreach ($item in $pending) {
        $target = Join-Path $SdkRoot $item.File.Name
        New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
        Move-Item -LiteralPath (Join-Path $temporary $item.File.Name) -Destination $target -Force
    }
    Write-Host ("완료: 파일 {0}개를 넣었습니다. 다음 빌드부터 DLSS가 들어갑니다: {1}" -f $pending.Count, $SdkRoot) -ForegroundColor Green
} catch {
    Write-Host ('오류: ' + $_.Exception.Message) -ForegroundColor Red
    $exitCode = 1
} finally {
    # 이 스크립트가 만든 임시 폴더만 지운다.
    if ($temporary -and (Test-Path -LiteralPath $temporary)) { Remove-Item -LiteralPath $temporary -Recurse -Force -ErrorAction SilentlyContinue }
}
exit $exitCode
