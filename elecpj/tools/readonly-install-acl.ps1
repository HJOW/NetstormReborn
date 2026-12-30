# 임시 복사본의 설치 폴더에만 현재 사용자의 쓰기를 거부하고 원래 DACL을 복원한다.
# 사용: smoke-readonly-install.mjs가 고유 fixture 경로와 Prepare/Restore를 전달한다. 실제 저장소 ACL은 건드리지 않는다.
param([Parameter(Mandatory)][ValidateSet('Prepare', 'Restore')][string]$Action,
      [Parameter(Mandatory)][string]$Fixture)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
# ACL 대상은 도구의 out/readonly-* 바로 아래 Install로 한정한다.
$outRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\out'))
$fixtureRoot = [IO.Path]::GetFullPath($Fixture)
if ([IO.Path]::GetDirectoryName($fixtureRoot) -ne $outRoot -or [IO.Path]::GetFileName($fixtureRoot) -notlike 'readonly-*') {
    throw '읽기 전용 검사 fixture가 elecpj/out 범위 밖입니다.'
}
$target = Join-Path $fixtureRoot 'Install'
if (-not (Test-Path -LiteralPath $target -PathType Container)) { throw '설치 복사본이 없습니다.' }
# 링크를 통한 원본 ACL 변경을 막기 위해 하위 항목 전체를 확인한다.
$entries = @(Get-Item -LiteralPath $target) + @(Get-ChildItem -LiteralPath $target -Force -Recurse)
# 설치 복사본에 링크가 섞이지 않았는지 확인한다. 링크가 있으면 권한 변경이 밖으로 번질 수 있다.
foreach ($entry in $entries) {
    if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw '설치 복사본에 링크가 있습니다.' }
}
$backup = Join-Path $fixtureRoot 'original-dacl.txt'
$acl = [IO.Directory]::GetAccessControl($target)
if ($Action -eq 'Prepare') {
    if (Test-Path -LiteralPath $backup) { throw '이미 ACL 백업이 있습니다.' }
    [IO.File]::WriteAllText($backup, $acl.GetSecurityDescriptorSddlForm([Security.AccessControl.AccessControlSections]::Access), [Text.UTF8Encoding]::new($false))
    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User
    $rights = [Security.AccessControl.FileSystemRights]::Write -bor [Security.AccessControl.FileSystemRights]::Delete -bor [Security.AccessControl.FileSystemRights]::DeleteSubdirectoriesAndFiles
    $inherit = [Security.AccessControl.InheritanceFlags]::ContainerInherit -bor [Security.AccessControl.InheritanceFlags]::ObjectInherit
    $rule = [Security.AccessControl.FileSystemAccessRule]::new($sid, $rights, $inherit, [Security.AccessControl.PropagationFlags]::None, [Security.AccessControl.AccessControlType]::Deny)
    $acl.AddAccessRule($rule)
} else {
    $acl.SetSecurityDescriptorSddlForm([IO.File]::ReadAllText($backup), [Security.AccessControl.AccessControlSections]::Access)
}
[IO.Directory]::SetAccessControl($target, $acl)
# Windows가 복원 때 자동 상속 AI 표지를 붙여도 ACE와 상속 보호 의미는 동일하다.
$actual = [IO.Directory]::GetAccessControl($target).GetSecurityDescriptorSddlForm([Security.AccessControl.AccessControlSections]::Access) -replace '^D:AI', 'D:'
$expected = [IO.File]::ReadAllText($backup) -replace '^D:AI', 'D:'
if ($Action -eq 'Restore' -and $actual -ne $expected) {
    throw '원래 설치 복사본 DACL과 복원 결과가 다릅니다.'
}
