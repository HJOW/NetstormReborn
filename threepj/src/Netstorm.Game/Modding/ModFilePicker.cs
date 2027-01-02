// Windows의 파일 열기 창으로 모드 파일을 고른다.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModFilePicker, OpenFileName 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>모드 파일을 고르는 운영체제 창이다. 창이 닫힐 때까지 돌아오지 않으므로 부르는 쪽이 게임 시계를 멈춘다.</summary>
/// <remarks>2026-12-25 MOD-5a2(2.456)에서 cpppj <c>PickClientModFile</c>을 옮겼다.</remarks>
internal static partial class ModFilePicker
{
    /// <summary>고른 경로를 받는 버퍼의 글자 수다. 긴 경로도 받는다.</summary>
    private const int PathCapacity = 32768;
    /// <summary>파일과 경로가 있어야 하고, 현재 폴더와 최근 문서를 바꾸지 않는다.</summary>
    private const uint Flags = 0x00001000 | 0x00000800 | 0x00000008 | 0x02000000;

    /// <summary>Win32 <c>OPENFILENAMEW</c>다. 쓰지 않는 칸은 0이다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct OpenFileName
    {
        /// <summary>구조체 크기다.</summary>
        public int Size;
        /// <summary>부모 창과 쓰지 않는 인스턴스다.</summary>
        public nint Owner, Instance;
        /// <summary>파일 종류 목록과 쓰지 않는 사용자 목록이다.</summary>
        public nint Filter, CustomFilter;
        /// <summary>사용자 목록 길이와 고른 종류의 번호다.</summary>
        public int CustomFilterLength, FilterIndex;
        /// <summary>경로 버퍼다.</summary>
        public nint File;
        /// <summary>경로 버퍼의 글자 수다.</summary>
        public int FileLength;
        /// <summary>쓰지 않는 이름 버퍼다.</summary>
        public nint FileTitle;
        /// <summary>쓰지 않는 이름 버퍼의 글자 수다.</summary>
        public int FileTitleLength;
        /// <summary>시작 폴더와 제목이다. 0이면 기본값이다.</summary>
        public nint InitialDirectory, Title;
        /// <summary>동작 표시다.</summary>
        public uint Options;
        /// <summary>경로 안의 이름·확장자 위치다.</summary>
        public ushort FileOffset, ExtensionOffset;
        /// <summary>쓰지 않는 확장자·사용자 값·처리기·틀이다.</summary>
        public nint DefaultExtension, CustomData, Hook, Template;
        /// <summary>쓰지 않는 예약 칸이다.</summary>
        public nint Reserved;
        /// <summary>쓰지 않는 예약 칸과 추가 표시다.</summary>
        public uint ReservedValue, ExtendedOptions;
    }

    /// <summary>파일 열기 창을 띄운다. 취소와 실패는 0이다.</summary>
    [LibraryImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW")]
    private static partial int GetOpenFileName(ref OpenFileName options);
    /// <summary>직전 실패의 이유다. 취소는 0이다.</summary>
    [LibraryImport("comdlg32.dll")]
    private static partial uint CommDlgExtendedError();

    /// <summary>파일을 고른다. 취소하면 null이다.</summary>
    /// <param name="owner">게임 창의 HWND다.</param>
    [SupportedOSPlatform("windows")]
    public static unsafe string? Pick(nint owner)
    {
        char[] path = new char[PathCapacity];
        fixed (char* buffer = path)
        fixed (char* filter = "NetStorm Mod (*.nsmod.json)\0*.nsmod.json\0JSON (*.json)\0*.json\0\0")
        {
            var options = new OpenFileName { Size = Marshal.SizeOf<OpenFileName>(), Owner = owner, Filter = (nint)filter, File = (nint)buffer, FileLength = path.Length, Options = Flags };
            if (GetOpenFileName(ref options) != 0) return new string(buffer);
        }
        uint error = CommDlgExtendedError();
        return error == 0 ? null : throw new IOException("Mod file dialog failed: " + error);
    }

    /// <summary>Windows가 아닌 곳에서 데스크톱의 zenity나 kdialog로 파일을 고른다. 취소하면 null이다.</summary>
    /// <returns>고른 경로 또는 null이다. 두 프로그램이 모두 없으면 예외를 던진다.</returns>
    /// <remarks>2026-12-27 R10-03(2.489)에서 추가했다.</remarks>
    public static string? PickPortable()
    {
        (string Program, string[] Arguments)[] choices =
        [
            ("zenity", ["--file-selection", "--title=NetStorm Mod", "--file-filter=NetStorm Mod | *.nsmod.json *.json"]),
            ("kdialog", ["--getopenfilename", ".", "*.nsmod.json *.json"]),
        ];
        // 설치된 첫 프로그램을 쓴다.
        foreach (var (program, arguments) in choices)
        {
            try
            {
                using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(program, arguments) { RedirectStandardOutput = true, UseShellExecute = false })!;
                string path = process.StandardOutput.ReadToEnd().TrimEnd('\n'); process.WaitForExit();
                return process.ExitCode == 0 && path.Length != 0 ? path : null;
            }
            catch (System.ComponentModel.Win32Exception) { /* 설치되지 않았으면 다음 프로그램을 찾는다. */ }
        }
        throw new IOException("Mod file dialog needs zenity or kdialog");
    }
}
