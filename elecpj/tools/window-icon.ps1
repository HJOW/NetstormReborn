# 자기 검사 게임 창의 실제 Windows 아이콘을 읽어 원본 ICO와 비교하고 창 화면을 보존한다.
# 사용: powershell -File window-icon.ps1 -TaskProcessId <검사 자식 PID> -OutputDirectory <새 결과 폴더> -SourceIcon <원본 ICO>
#Requires -Version 5.1
param([int]$TaskProcessId, [string]$OutputDirectory, [string]$SourceIcon)
$ErrorActionPreference = 'Stop' # 원본/창 조회 실패를 성공으로 숨기지 않는다.
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
// 자기 검사 프로세스가 소유한 창의 아이콘과 화면 좌표만 읽는다.
public static class NetstormIconProbe {
    // WM_GETICON으로 현재 창의 작은/큰 아이콘을 읽는다. 핸들은 창 소유이므로 파괴하지 않는다.
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    // 창에 별도 아이콘이 없으면 같은 창 클래스의 아이콘을 읽는다.
    [DllImport("user32.dll", EntryPoint="GetClassLongPtrW")] public static extern IntPtr GetClassLongPtr(IntPtr window, int index);
    // 제목 표시줄을 포함한 실제 창의 경계를 얻는다.
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Bounds bounds);
    // Win32의 창 경계이며 각 값은 물리 화면 좌표다.
    [StructLayout(LayoutKind.Sequential)] public struct Bounds {
        public int Left; // 왼쪽 끝 좌표다.
        public int Top; // 위쪽 끝 좌표다.
        public int Right; // 오른쪽 끝 좌표다.
        public int Bottom; // 아래쪽 끝 좌표다.
    }
}
'@
$TaskProcess = Get-Process -Id $TaskProcessId # 부모가 직접 실행한 검사 PID만 전달한다.
$TaskWindow = $TaskProcess.MainWindowHandle
if ($TaskWindow -eq [IntPtr]::Zero -or $TaskProcess.ProcessName -ne 'Netstorm') { throw '검사 Netstorm 창을 찾지 못했습니다.' }
[IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
$Results = @() # 각 실제 아이콘 크기와 원본 일치 결과를 보존한다.
foreach ($Kind in @(@{ Name='small'; Parameter=0; ClassIndex=-34 }, @{ Name='large'; Parameter=1; ClassIndex=-14 })) { # 두 Windows 아이콘 크기를 각각 검사한다.
    $Handle = [NetstormIconProbe]::SendMessage($TaskWindow, 0x7F, [IntPtr]$Kind.Parameter, [IntPtr]::Zero)
    if ($Handle -eq [IntPtr]::Zero) { $Handle = [NetstormIconProbe]::GetClassLongPtr($TaskWindow, $Kind.ClassIndex) }
    if ($Handle -eq [IntPtr]::Zero) { throw ('창 아이콘이 없습니다: ' + $Kind.Name) }
    $ActualIcon = [Drawing.Icon]::FromHandle($Handle) # 창 아이콘을 읽기만 하는 관리 래퍼다.
    $Actual = $ActualIcon.ToBitmap()
    $ExpectedIcon = [Drawing.Icon]::new($SourceIcon, $Actual.Size)
    $Expected = $ExpectedIcon.ToBitmap()
    try {
        $Different = 0
        for ($Y = 0; $Y -lt $Actual.Height; $Y++) { # 투명 픽셀의 보이지 않는 RGB는 제외하고 실제 RGBA를 비교한다.
            for ($X = 0; $X -lt $Actual.Width; $X++) { # 현재 행의 각 픽셀을 원본과 비교한다.
                $A = $Actual.GetPixel($X,$Y); $B = $Expected.GetPixel($X,$Y)
                if ($A.A -ne $B.A -or ($A.A -ne 0 -and $A.ToArgb() -ne $B.ToArgb())) { $Different++ }
            }
        }
        $Actual.Save((Join-Path $OutputDirectory ($Kind.Name + '.png')), [Drawing.Imaging.ImageFormat]::Png)
        $Results += @{ kind=$Kind.Name; width=$Actual.Width; height=$Actual.Height; differentPixels=$Different }
        if ($Different -ne 0) { throw ('실제 창 아이콘이 원본 ICO와 다릅니다: ' + $Kind.Name + ', ' + $Different) }
    } finally { $Actual.Dispose(); $Expected.Dispose(); $ExpectedIcon.Dispose(); $ActualIcon.Dispose() }
}
$Bounds = [NetstormIconProbe+Bounds]::new() # 실제 창 테두리와 제목 표시줄을 포함한 시각 확인 근거다.
if (-not [NetstormIconProbe]::GetWindowRect($TaskWindow, [ref]$Bounds)) { throw '창 좌표를 읽지 못했습니다.' }
$Bitmap = [Drawing.Bitmap]::new($Bounds.Right-$Bounds.Left, $Bounds.Bottom-$Bounds.Top)
$Graphics = [Drawing.Graphics]::FromImage($Bitmap)
try {
    $Graphics.CopyFromScreen($Bounds.Left,$Bounds.Top,0,0,$Bitmap.Size)
    $Bitmap.Save((Join-Path $OutputDirectory 'window.png'), [Drawing.Imaging.ImageFormat]::Png)
} finally { $Graphics.Dispose(); $Bitmap.Dispose() }
@{ processId=$TaskProcessId; icons=$Results } | ConvertTo-Json -Depth 5 -Compress
