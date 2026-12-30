using System.Runtime.InteropServices;
using System.Text;

// 원본 실행 파일을 제외하고 재빌드된 로컬 서버의 실제 식별과 실행을 담당한다.
namespace Netstorm.Client.Host;

/// <summary>Windows 로컬 서버의 버전 리소스 확인과 숨긴 자식 실행 경계다.</summary>
public static class WindowsLocalServerProcess
{
    /// <summary>Windows 버전 리소스의 고정 파일 정보 물리다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct FixedVersion
    {
        /// <summary>고정 정보 서명이다.</summary>
        public uint Signature;
        /// <summary>정보 구조체 버전이다.</summary>
        public uint StructureVersion;
        /// <summary>파일 버전의 앞 두 WORD다.</summary>
        public uint FileVersionHigh;
        /// <summary>파일 버전의 뒤 두 WORD다.</summary>
        public uint FileVersionLow;
        /// <summary>제품 버전의 앞 두 WORD다.</summary>
        public uint ProductVersionHigh;
        /// <summary>제품 버전의 뒤 두 WORD다.</summary>
        public uint ProductVersionLow;
        /// <summary>유효 파일 플래그 마스크다.</summary>
        public uint FileFlagsMask;
        /// <summary>파일 플래그다.</summary>
        public uint FileFlags;
        /// <summary>대상 OS 식별자다.</summary>
        public uint FileOs;
        /// <summary>실행 파일 종류다.</summary>
        public uint FileType;
        /// <summary>파일 하위 종류다.</summary>
        public uint FileSubtype;
        /// <summary>파일 날짜 상위 DWORD다.</summary>
        public uint FileDateHigh;
        /// <summary>파일 날짜 하위 DWORD다.</summary>
        public uint FileDateLow;
    }

    /// <summary>숨긴 새 콘솔 실행에 필요한 Windows 시작 정보다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        /// <summary>구조체의 실제 바이트 크기다.</summary>
        public uint Size;
        /// <summary>예약 포인터다.</summary>
        public IntPtr Reserved;
        /// <summary>기본 데스크톱 이름 포인터다.</summary>
        public IntPtr Desktop;
        /// <summary>기본 창 제목 포인터다.</summary>
        public IntPtr Title;
        /// <summary>선택하지 않은 창의 X 좌표다.</summary>
        public uint X;
        /// <summary>선택하지 않은 창의 Y 좌표다.</summary>
        public uint Y;
        /// <summary>선택하지 않은 창의 너비다.</summary>
        public uint Width;
        /// <summary>선택하지 않은 창의 높이다.</summary>
        public uint Height;
        /// <summary>선택하지 않은 콘솔 열 수다.</summary>
        public uint CountX;
        /// <summary>선택하지 않은 콘솔 행 수다.</summary>
        public uint CountY;
        /// <summary>선택하지 않은 문자 속성이다.</summary>
        public uint FillAttribute;
        /// <summary>창 표시값 사용 비트다.</summary>
        public uint Flags;
        /// <summary>최초 숨김 표시값이다.</summary>
        public ushort ShowWindow;
        /// <summary>예약 바이트 수다.</summary>
        public ushort ReservedLength;
        /// <summary>예약 포인터다.</summary>
        public IntPtr ReservedBytes;
        /// <summary>상속하지 않는 표준 입력 핸들이다.</summary>
        public IntPtr StandardInput;
        /// <summary>상속하지 않는 표준 출력 핸들이다.</summary>
        public IntPtr StandardOutput;
        /// <summary>상속하지 않는 표준 오류 핸들이다.</summary>
        public IntPtr StandardError;
    }

    /// <summary>생성 성공 뒤 부모가 반납하는 실제 프로세스·스레드 핸들이다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        /// <summary>자식 프로세스 핸들이다.</summary>
        public IntPtr Process;
        /// <summary>자식 최초 스레드 핸들이다.</summary>
        public IntPtr Thread;
        /// <summary>자식 프로세스 식별자다.</summary>
        public uint ProcessId;
        /// <summary>자식 최초 스레드 식별자다.</summary>
        public uint ThreadId;
    }

    /// <summary>실제 파일의 버전 리소스 크기를 조회한다.</summary>
    [DllImport("version.dll", EntryPoint = "GetFileVersionInfoSizeW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint VersionSize(string filename, out uint ignored);
    /// <summary>선택한 파일의 버전 리소스를 현재 버퍼에 읽는다.</summary>
    [DllImport("version.dll", EntryPoint = "GetFileVersionInfoW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool VersionInfo(string filename, uint ignored, uint size, [Out] byte[] bytes);
    /// <summary>고정 리소스 또는 실제 문자열의 포인터와 길이를 조회한다.</summary>
    [DllImport("version.dll", EntryPoint = "VerQueryValueW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryVersion(IntPtr block, string section, out IntPtr value, out uint length);
    /// <summary>별도 숨김 콘솔을 가진 실제 Windows 자식을 비동기로 생성한다.</summary>
    [DllImport("kernel32.dll", EntryPoint = "CreateProcessW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcess(string application, StringBuilder command, IntPtr processAttributes, IntPtr threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, IntPtr environment, string directory, ref StartupInfo startup, out ProcessInformation process);
    /// <summary>부모가 더 이상 소유하지 않는 Windows 핸들을 반납한다.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
    /// <summary>최상위 창 하나의 실제 핸들과 호출자 인자를 받는다.</summary>
    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool EnumWindowCallback(IntPtr window, IntPtr argument);
    /// <summary>Windows 최상위 창들을 실제 순서로 열거한다.</summary>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowCallback callback, IntPtr argument);
    /// <summary>현재 창 제목을 지정 길이의 Unicode 버퍼에 읽는다.</summary>
    [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int capacity);

    /// <summary>지정한 현재 최상위 창 제목의 부분 문자열을 실제 창 목록에서 찾는다.</summary>
    public static bool WindowTitleExists(string fragment)
    {
        ArgumentException.ThrowIfNullOrEmpty(fragment);
        if (!OperatingSystem.IsWindows()) return false;
        bool found = false;
        // 각 실제 창의 제목을 읽고 발견 이후에도 원문처럼 열거를 계속한다.
        EnumWindowCallback callback = (window, _) =>
        {
            var title = new StringBuilder(256); _ = GetWindowText(window, title, title.Capacity);
            if (title.ToString().Contains(fragment, StringComparison.Ordinal)) found = true;
            return true;
        };
        _ = EnumWindows(callback, IntPtr.Zero); GC.KeepAlive(callback); return found;
    }

    /// <summary>원문 서버 제목을 현재 최상위 창 목록에서 찾는다.</summary>
    public static bool RootServerWindowExists() => WindowTitleExists("Netstorm Root Server");

    /// <summary>실제 파일의 11.01 고정 버전·실행 파일 종류·원래 R.exe 이름을 확인한다.</summary>
    public static bool IsRebuilt(string program)
    {
        ArgumentNullException.ThrowIfNull(program);
        int terminator = program.IndexOf('\0'); if (terminator >= 0) program = program[..terminator];
        if (!OperatingSystem.IsWindows() || program.Length == 0 || !File.Exists(program)) return false;
        uint size = VersionSize(program, out _); if (size == 0) return false;
        byte[] bytes = new byte[checked((int)size)]; if (!VersionInfo(program, 0, size, bytes)) return false;
        GCHandle pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            IntPtr block = pin.AddrOfPinnedObject();
            if (!QueryVersion(block, "\\", out IntPtr raw, out uint length) || length < Marshal.SizeOf<FixedVersion>()) return false;
            // 재빌드한 서버 실행 파일이 가져야 하는 파일 버전(11.1)이다.
            FixedVersion fixedInfo = Marshal.PtrToStructure<FixedVersion>(raw); const uint version = (11u << 16) | 1u;
            if (fixedInfo.Signature != 0xfeef04bdu || fixedInfo.FileType != 1 || fixedInfo.FileVersionHigh != version || fixedInfo.FileVersionLow != 0
                || fixedInfo.ProductVersionHigh != version || fixedInfo.ProductVersionLow != 0) return false;
            if (!QueryVersion(block, @"\StringFileInfo\040904b0\OriginalFilename", out raw, out length) || length != 6) return false;
            return string.Equals(Marshal.PtrToStringUni(raw, 5), "R.exe", StringComparison.OrdinalIgnoreCase) && Marshal.ReadInt16(raw, 10) == 0;
        }
        finally { pin.Free(); }
    }

    /// <summary>검증된 서버만 lan 인자로 숨겨 시작하고 실제 프로세스 핸들을 반납한다.</summary>
    public static bool Start(string program, string arguments, uint wait, string workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(arguments); ArgumentNullException.ThrowIfNull(workingDirectory);
        int terminator = arguments.IndexOf('\0'); if (terminator >= 0) arguments = arguments[..terminator];
        if (arguments != "lan" || wait != 0) throw new ArgumentException("로컬 서버의 실제 lan과 대기0 계약");
        if (!IsRebuilt(program)) return false;
        int programEnd = program.IndexOf('\0'); if (programEnd >= 0) program = program[..programEnd];
        string path = Path.GetFullPath(program), directory = Path.GetFullPath(workingDirectory);
        var command = new StringBuilder('"' + path + "\" lan");
        if (command.Length >= 32767) throw new ArgumentOutOfRangeException(nameof(program), "로컬 서버 Windows 명령줄 길이 초과");
        var startup = new StartupInfo { Size = (uint)Marshal.SizeOf<StartupInfo>(), Flags = 1, ShowWindow = 0 };
        if (!CreateProcess(path, command, IntPtr.Zero, IntPtr.Zero, false, 0x10, IntPtr.Zero, directory, ref startup, out ProcessInformation process)) return false;
        _ = CloseHandle(process.Thread); _ = CloseHandle(process.Process); return true;
    }
}
