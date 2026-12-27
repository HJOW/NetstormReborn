using System.Runtime.InteropServices;
using System.Text;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // Windows10/11의 실제 CRT FILE을 Source 본체에 제공한다.

/// <summary>ClientColorMapFile의 FILE/키 소유자이며 실제 CRT 부분 반환과 long32를 유지한다.</summary>
public sealed class WindowsBaseFileDevice : IRawBaseFileReadDevice
{
    /// <summary>현재 실제 FILE/키와 부분 파일 필드다.</summary>
    public RawBaseFileState State { get; } = new();
    /// <summary>같은 FILE과 키를 사용하는 실제 플랫폼 장치다.</summary>
    public RawBaseFileIOHooks IO { get; }
    /// <summary>실제 CRT 부분 읽기를 누적하며 raw 암호 처리/미작성 꼬리 의미는 바꾸지 않는다.</summary>
    public bool ReadComplete { get; private set; } = true;
    /// <summary>이 FILE만 소유하는 실제 키 물리다.</summary>
    private byte[] _key = [];
    /// <summary>중복 scope 반납만 막는 호스트 표식이다.</summary>
    private bool _disposed;
    /// <summary>키 배열과 CRT 이름의 실제 UTF-8 경계다.</summary>
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    /// <summary>실제 wide CRT 열기다. 반환0만 실패다.</summary>
    [DllImport("ucrtbase.dll", CharSet = CharSet.Unicode, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    private static extern nint _wfopen(string name, string mode);
    /// <summary>실제 size_t 부분 읽기다.</summary>
    [DllImport("ucrtbase.dll", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    private static extern nuint fread(nint bytes, nuint size, nuint count, nint file);
    /// <summary>실제 size_t 부분 쓰기다.</summary>
    [DllImport("ucrtbase.dll", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    private static extern nuint fwrite(nint bytes, nuint size, nuint count, nint file);
    /// <summary>Windows long32 위치와 원문 origin이다.</summary>
    [DllImport("ucrtbase.dll", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    private static extern int fseek(nint file, int offset, int origin);
    /// <summary>Windows long32 결과이며 실패-1도 그대로 반환한다.</summary>
    [DllImport("ucrtbase.dll", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    private static extern int ftell(nint file);
    /// <summary>실제 fclose 반환은 원문처럼 무시한다.</summary>
    [DllImport("ucrtbase.dll", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    private static extern int fclose(nint file);
    /// <summary>실제 CRT EOF 상태다.</summary>
    [DllImport("ucrtbase.dll", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    private static extern int feof(nint file);
    /// <summary>현재 CLR 실제 배열을 pin하고 같은 BYTE/offset 주소만 CRT에 빌린다.</summary>
    private static void WithBytes(ReadOnlyMemory<byte> bytes, Action<nint> invoke)
    {
        if (!MemoryMarshal.TryGetArray(bytes, out ArraySegment<byte> array) || array.Array is null) throw new ArgumentException("CRT 실제 배열 물리 미연결", nameof(bytes));
        var pin = GCHandle.Alloc(array.Array, GCHandleType.Pinned); try { invoke(nint.Add(pin.AddrOfPinnedObject(), array.Offset)); } finally { pin.Free(); }
    }
    /// <summary>현재 Span/DWORD의 같은 주소를 호출 중에만 CRT에 빌린다. 부분 반환 뒤 이웃 BYTE를 건드리지 않는다.</summary>
    private unsafe void ReadSpan(nuint file, Span<byte> bytes, uint size, uint count)
    {
        if (size == 0 || count == 0) return;
        if ((ulong)size * count > (ulong)bytes.Length) throw new ArgumentOutOfRangeException(nameof(bytes));
        fixed (byte* pointer = bytes) { nuint actual = Native.Read((nint)pointer, size, count, unchecked((nint)file)); ReadComplete &= actual == count; }
    }
    /// <summary>완료된 key 할당의 같은 실제 범위를 빌린다.</summary>
    private Memory<byte> Key(nuint token, uint size) => token == 1 && size <= _key.Length ? _key.AsMemory(0, checked((int)size)) : throw new ArgumentOutOfRangeException(nameof(token), "CRT 키 토큰/물리 범위");
    /// <summary>원문 ColorMapFile처럼 상태를 구성하고 실제 CRT/키 장치를 준비한다.</summary>
    public WindowsBaseFileDevice()
    {
        RawBaseFileIO.ConstructBaseFile(State); IO = new RawBaseFileIOHooks
        {
            Open = (name, mode) => unchecked((nuint)Native.Open(Utf8.GetString(name.Span), mode)), Seek = (file, offset, origin) => { _ = Native.Seek(unchecked((nint)file), offset, origin); }, Tell = file => Native.Tell(unchecked((nint)file)), EofFlags = file => Native.Eof(unchecked((nint)file)) != 0 ? 0x10u : 0u,
            Close = file => { _ = Native.Close(unchecked((nint)file)); },
            Read = (file, bytes, size, count) => { if (size != 0 && count != 0) { if ((ulong)size * count > (ulong)bytes.Length) throw new ArgumentOutOfRangeException(nameof(bytes)); WithBytes(bytes, pointer => { nuint actual = Native.Read(pointer, size, count, unchecked((nint)file)); ReadComplete &= actual == count; }); } },
            ReadSpan = ReadSpan,
            Write = (file, bytes, size, count) => { if (size != 0 && count != 0) { if ((ulong)size * count > (ulong)bytes.Length) throw new ArgumentOutOfRangeException(nameof(bytes)); WithBytes(bytes, pointer => { _ = Native.Write(pointer, size, count, unchecked((nint)file)); }); } },
            AllocateKey = size => { _key = new byte[checked((int)size)]; return 1; }, MutableKey = Key, Key = (token, size) => Key(token, size), FreeKey = token => { if (token != 1) throw new ArgumentOutOfRangeException(nameof(token)); _key = []; },
            Assertion = line => throw new InvalidOperationException("색표 BaseFile 원문 진단 " + line)
        };
    }
    /// <summary>부분 열기/키 할당 실패에서도 현재 실제 FILE과 키를 원문 순서로 정리한다.</summary>
    public void Dispose() { if (_disposed) return; RawBaseFileIO.DestructBaseFile(State, IO); _disposed = true; }

    /// <summary>같은 호출을 Windows는 ucrtbase, 그 밖은 시스템 libc의 FILE 함수로 보낸다.</summary>
    /// <remarks>2026-12-27 R10-10(2.489)에서 추가했다. libc의 fseek·ftell은 long(64비트)을 쓴다.</remarks>
    private static class Native
    {
        /// <summary>파일을 연다. 없으면 0이다.</summary>
        [DllImport("libc", CharSet = CharSet.Ansi)] private static extern nint fopen([MarshalAs(UnmanagedType.LPUTF8Str)] string name, string mode);
        /// <summary>묶음 단위로 읽는다.</summary>
        [DllImport("libc", EntryPoint = "fread")] private static extern nuint ReadPosix(nint bytes, nuint size, nuint count, nint file);
        /// <summary>묶음 단위로 쓴다.</summary>
        [DllImport("libc", EntryPoint = "fwrite")] private static extern nuint WritePosix(nint bytes, nuint size, nuint count, nint file);
        /// <summary>위치를 옮긴다.</summary>
        [DllImport("libc", EntryPoint = "fseek")] private static extern int SeekPosix(nint file, nint offset, int origin);
        /// <summary>현재 위치를 읽는다.</summary>
        [DllImport("libc", EntryPoint = "ftell")] private static extern nint TellPosix(nint file);
        /// <summary>닫는다.</summary>
        [DllImport("libc", EntryPoint = "fclose")] private static extern int ClosePosix(nint file);
        /// <summary>파일 끝 표지를 읽는다.</summary>
        [DllImport("libc", EntryPoint = "feof")] private static extern int EofPosix(nint file);

        /// <summary>파일을 연다. 폴더는 Windows처럼 열리지 않는 것으로 본다.</summary>
        /// <param name="name">경로다.</param>
        /// <param name="mode">C 모드 문자열이다.</param>
        public static nint Open(string name, string mode)
        {
            if (OperatingSystem.IsWindows()) return _wfopen(name, mode);
            string path = Netstorm.Assets.PortablePath.Resolve(name); return Directory.Exists(path) ? 0 : fopen(path, mode);
        }
        /// <summary>읽은 묶음 수를 돌려준다.</summary>
        public static nuint Read(nint bytes, nuint size, nuint count, nint file) => OperatingSystem.IsWindows() ? fread(bytes, size, count, file) : ReadPosix(bytes, size, count, file);
        /// <summary>쓴 묶음 수를 돌려준다.</summary>
        public static nuint Write(nint bytes, nuint size, nuint count, nint file) => OperatingSystem.IsWindows() ? fwrite(bytes, size, count, file) : WritePosix(bytes, size, count, file);
        /// <summary>성공하면 0이다.</summary>
        public static int Seek(nint file, int offset, int origin) => OperatingSystem.IsWindows() ? fseek(file, offset, origin) : SeekPosix(file, offset, origin);
        /// <summary>현재 바이트 위치다.</summary>
        public static int Tell(nint file) => OperatingSystem.IsWindows() ? ftell(file) : unchecked((int)TellPosix(file));
        /// <summary>닫고 결과를 돌려준다.</summary>
        public static int Close(nint file) => OperatingSystem.IsWindows() ? fclose(file) : ClosePosix(file);
        /// <summary>끝이면 0이 아니다.</summary>
        public static int Eof(nint file) => OperatingSystem.IsWindows() ? feof(file) : EofPosix(file);
    }
}
