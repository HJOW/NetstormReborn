// NetstormScript.dll(QuickJS-ng 0.18.0)을 C#에서 쓰는 좁은 경계다. 엔진 포인터와 JSValue는 이 파일 밖으로 나가지 않는다.
using System.Buffers;
using System.Runtime.InteropServices;
using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ScriptEngineLimits, ScriptEvaluation, ScriptModule 등 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>엔진 하나에 거는 자원 한도다. 기본값은 모드 계약의 한도와 같다.</summary>
/// <param name="MemoryBytes">엔진 힙 한도다.</param><param name="StackBytes">JS 스택 한도다.</param>
/// <param name="TimeLimitMilliseconds">실행 한 번의 시간 한도다.</param><param name="JsonBytes">JSON 입출력의 UTF-8 바이트 한도다.</param>
public sealed record ScriptEngineLimits(
    int MemoryBytes = ModContract.QuickJsMemoryBytes,
    int StackBytes = ModContract.QuickJsStackBytes,
    uint TimeLimitMilliseconds = ModContract.TimeLimitMilliseconds,
    int JsonBytes = ModContract.MaxMessageBytes);

/// <summary>실행 한 번의 결과다.</summary>
/// <param name="Succeeded">예외와 한도 초과 없이 끝났는지다.</param><param name="Text">성공이면 결과, 실패면 오류와 JS 스택이다.</param>
/// <param name="Code">실패의 공통 오류 코드다. 일반 평가의 실패에는 비어 있을 수 있다.</param>
/// <param name="MemoryLimitReached">힙 한도로 할당을 거절했는지다.</param><param name="TimeLimitReached">시간 한도로 끊었는지다.</param>
public sealed record ScriptEvaluation(bool Succeeded, string Text, string Code, bool MemoryLimitReached, bool TimeLimitReached);

/// <summary>엔진에 메모리로 넘기는 ES 모듈 하나다. 파일이나 URL을 읽는 기능은 엔진에 없다.</summary>
/// <param name="Name">패키지 상대 경로 또는 호스트 전용 이름이다.</param><param name="Source">모듈 원문이다.</param>
public sealed record ScriptModule(string Name, string Source);

/// <summary>엔진 자체 검사 한 항목의 결과다.</summary>
/// <param name="Name">항목 이름이다.</param><param name="Passed">기대와 같은지다.</param><param name="Expected">기대 문자열이다.</param><param name="Actual">실제 문자열(실패 항목은 첫 줄)이다.</param>
public sealed record ScriptSelfCheckItem(string Name, bool Passed, string Expected, string Actual);

/// <summary>
/// QuickJS 런타임과 컨텍스트 한 쌍을 소유한다. 한 객체는 한 번에 한 스레드에서만 쓰고 끝나면 <see cref="Dispose"/>한다.
/// 사용법: <c>using var engine = new ScriptEngine(); engine.Load(modules, "main.js", json); engine.Invoke(json);</c>
/// </summary>
/// <remarks>2026-12-25 MOD-2a(2.454)에서 추가했다. 실행 규칙은 cpppj <c>platform/ScriptEngine</c>을 같은 소스로 컴파일한 DLL이 맡는다.</remarks>
public sealed unsafe class ScriptEngine : IDisposable
{
    /// <summary>네이티브 라이브러리 이름이다. Windows에서는 실행 파일 옆의 NetstormScript.dll이다.</summary>
    private const string Library = "NetstormScript";
    /// <summary>네이티브 핸들이다. 0이면 반납했다.</summary>
    private nint _handle;

    /// <summary>엔진을 만든다.</summary>
    /// <param name="limits">자원 한도다. 생략하면 모드 계약의 한도다.</param>
    /// <exception cref="InvalidOperationException">엔진이 메모리를 얻지 못했다.</exception>
    /// <exception cref="DllNotFoundException">배포본에 엔진 DLL이 없다.</exception>
    public ScriptEngine(ScriptEngineLimits? limits = null)
    {
        limits ??= new ScriptEngineLimits();
        byte* error = stackalloc byte[512];
        _handle = ns_script_create((ulong)limits.MemoryBytes, (ulong)limits.StackBytes, limits.TimeLimitMilliseconds, (ulong)limits.JsonBytes, error, 512);
        if (_handle == 0) throw new InvalidOperationException(Marshal.PtrToStringUTF8((nint)error));
    }

    /// <summary>탑재한 엔진 이름과 버전이다.</summary>
    public static string EngineVersion
    {
        get
        {
            byte* text = stackalloc byte[128];
            _ = ns_script_version(text, 128);
            return Marshal.PtrToStringUTF8((nint)text) ?? "";
        }
    }

    /// <summary>엔진이 지금 잡고 있는 힙 바이트 수다. 반납한 뒤에는 0이다.</summary>
    public long MemoryUsedBytes => _handle == 0 ? 0 : (long)ns_script_memory_used(_handle);

    /// <summary>짧은 전역 코드를 엄격 모드로 평가한다. 자체 검사용이며 모드 원문에는 쓰지 않는다.</summary>
    /// <param name="source">JavaScript 원문이다.</param><param name="fileName">오류 스택에 보일 이름이다.</param>
    public ScriptEvaluation Evaluate(string source, string fileName = "<netstorm>")
    {
        ObjectDisposedException.ThrowIf(_handle == 0, this);
        byte[] code = Encoding.UTF8.GetBytes(source), name = Encoding.UTF8.GetBytes(fileName);
        fixed (byte* codeBytes = code, nameBytes = name) _ = ns_script_evaluate(_handle, new NativeText(codeBytes, code.Length), new NativeText(nameBytes, name.Length));
        return Result();
    }

    /// <summary>모듈 묶음을 한 번 적재하고 entry의 default 함수를 보관한다. input이 있으면 같은 시간 예산 안에서 첫 호출까지 한다.</summary>
    /// <param name="modules">모듈 전체다.</param><param name="entry">진입 모듈 이름이다.</param><param name="input">첫 호출에 넘길 JSON이다. 비어 있으면 적재만 한다.</param>
    public ScriptEvaluation Load(IReadOnlyList<ScriptModule> modules, string entry, string input = "")
    {
        ObjectDisposedException.ThrowIf(_handle == 0, this);
        var pins = new List<MemoryHandle>();
        try
        {
            // 관리 힙의 배열을 호출이 끝날 때까지 고정한다. 네이티브 쪽은 받은 즉시 복사한다.
            NativeText Pin(string text)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                MemoryHandle pin = bytes.AsMemory().Pin();
                pins.Add(pin);
                return new NativeText((byte*)pin.Pointer, bytes.Length);
            }
            var names = new NativeText[modules.Count];
            var sources = new NativeText[modules.Count];
            // 이름과 원문을 같은 순서로 놓는다.
            for (int index = 0; index < modules.Count; index++)
            {
                names[index] = Pin(modules[index].Name);
                sources[index] = Pin(modules[index].Source);
            }
            fixed (NativeText* nameList = names, sourceList = sources) _ = ns_script_load(_handle, nameList, sourceList, modules.Count, Pin(entry), Pin(input));
            return Result();
        }
        finally
        {
            // 실패해도 고정한 배열을 모두 풀어 준다.
            foreach (MemoryHandle pin in pins) pin.Dispose();
        }
    }

    /// <summary>보관한 함수에 JSON 하나를 넘기고 JSON 결과를 받는다. Promise와 대기 작업은 거절한다.</summary>
    /// <param name="input">JSON 입력이다.</param>
    public ScriptEvaluation Invoke(string input)
    {
        ObjectDisposedException.ThrowIf(_handle == 0, this);
        byte[] bytes = Encoding.UTF8.GetBytes(input);
        fixed (byte* pointer = bytes) _ = ns_script_invoke(_handle, new NativeText(pointer, bytes.Length));
        return Result();
    }

    /// <summary>네이티브가 빌려 준 직전 결과를 바로 관리 문자열로 복사한다.</summary>
    private ScriptEvaluation Result()
    {
        NativeResult view = default;
        ns_script_result(_handle, &view);
        return new ScriptEvaluation(view.Succeeded != 0, ModText.DecodeScript(new ReadOnlySpan<byte>(view.Text, view.TextLength)), ModText.DecodeScript(new ReadOnlySpan<byte>(view.Code, view.CodeLength)), view.MemoryLimitReached != 0, view.TimeLimitReached != 0);
    }

    /// <summary>엔진과 JS 힙을 반납한다. 여러 번 불러도 된다.</summary>
    public void Dispose()
    {
        nint handle = Interlocked.Exchange(ref _handle, 0);
        if (handle != 0) ns_script_destroy(handle);
        GC.SuppressFinalize(this);
    }
    /// <summary>반납을 빠뜨린 엔진도 네이티브 힙을 남기지 않게 한다.</summary>
    ~ScriptEngine() => Dispose();

    /// <summary>
    /// 고정한 짧은 식 6개로 엔진이 실제로 동작하고 외부 장치가 없는지 확인한다(cpppj <c>--quickjs-selftest</c>와 같은 항목).
    /// </summary>
    /// <returns>항목별 결과다. 엔진을 만들지 못하면 예외가 그대로 나간다.</returns>
    public static IReadOnlyList<ScriptSelfCheckItem> SelfCheck()
    {
        (string Name, string Source, bool Succeeds, string Expected)[] cases =
        [
            ("expression", "[1, 2, 3].map((x) => x * 2).join(',')", true, "2,4,6"),
            ("json", "JSON.stringify({ unit: 'Priest', cost: 25 })", true, "{\"unit\":\"Priest\",\"cost\":25}"),
            ("utf8-korean", "'사제·신전'.length + ':' + '사제·신전'", true, "5:사제·신전"),
            ("bigint", "(2n ** 64n).toString()", true, "18446744073709551616"),
            ("exception", "throw new RangeError('selfcheck')", false, "RangeError: selfcheck"),
            ("no-host-access", "[typeof std, typeof os, typeof require, typeof fetch, typeof XMLHttpRequest, typeof WebSocket].join(',')", true, "undefined,undefined,undefined,undefined,undefined,undefined"),
        ];
        using var engine = new ScriptEngine();
        var items = new List<ScriptSelfCheckItem>();
        // 한 엔진에서 차례로 평가해 예외 뒤에도 계속 쓸 수 있음을 함께 확인한다.
        foreach ((string name, string source, bool succeeds, string expected) in cases)
        {
            ScriptEvaluation result = engine.Evaluate(source, "<selfcheck>");
            string actual = result.Succeeded ? result.Text : result.Text.Split('\n')[0];
            items.Add(new ScriptSelfCheckItem(name, result.Succeeded == succeeds && actual == expected, expected, actual));
        }
        return items;
    }

    /// <summary>널 종단이 필요 없는 UTF-8 구간이다. 네이티브 ScriptText와 배치가 같다.</summary>
    /// <param name="bytes">첫 바이트 주소다.</param><param name="length">바이트 수다.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativeText(byte* bytes, int length)
    {
        /// <summary>첫 바이트 주소다.</summary>
        private readonly byte* _bytes = bytes;
        /// <summary>바이트 수다.</summary>
        private readonly int _length = length;
    }

    /// <summary>직전 결과의 고정 배치다. 네이티브 ScriptResultView와 같다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeResult
    {
        /// <summary>1이면 성공이다.</summary>
        public int Succeeded;
        /// <summary>1이면 힙 한도에 닿았다.</summary>
        public int MemoryLimitReached;
        /// <summary>1이면 시간 한도에 닿았다.</summary>
        public int TimeLimitReached;
        /// <summary>결과 문자열의 바이트 수다.</summary>
        public int TextLength;
        /// <summary>결과 문자열이다.</summary>
        public byte* Text;
        /// <summary>오류 코드의 바이트 수다.</summary>
        public int CodeLength;
        /// <summary>정렬용 0이다.</summary>
        public int Reserved;
        /// <summary>오류 코드다.</summary>
        public byte* Code;
    }

    /// <summary>엔진을 만든다. 실패하면 0이다.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern nint ns_script_create(ulong memoryBytes, ulong stackBytes, uint timeLimitMilliseconds, ulong jsonBytes, byte* error, int errorCapacity);
    /// <summary>엔진을 반납한다.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern void ns_script_destroy(nint handle);
    /// <summary>전역 코드를 평가한다.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern int ns_script_evaluate(nint handle, NativeText source, NativeText fileName);
    /// <summary>모듈 묶음을 적재한다.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern int ns_script_load(nint handle, NativeText* names, NativeText* sources, int count, NativeText entry, NativeText input);
    /// <summary>보관한 함수를 부른다.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern int ns_script_invoke(nint handle, NativeText input);
    /// <summary>직전 결과를 빌린다.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern void ns_script_result(nint handle, NativeResult* view);
    /// <summary>힙 사용량을 읽는다.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern ulong ns_script_memory_used(nint handle);
    /// <summary>엔진 이름과 버전을 쓴다.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern int ns_script_version(byte* buffer, int capacity);
}
