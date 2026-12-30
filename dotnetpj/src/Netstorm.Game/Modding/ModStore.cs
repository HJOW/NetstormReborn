// 설치한 모드를 사용자 폴더에 보관한다. 목록은 Saves\mods.json, 원문은 Mods\<id> 폴더이고 cpppj와 같은 형식이라 두 게임이 함께 쓴다.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModStoreException, ModStoreEntry, ModStore 등 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>모드를 저장하거나 읽지 못한 이유다. 관리 화면에 그대로 보인다.</summary>
/// <param name="message">이유다.</param>
public sealed class ModStoreException(string message) : IOException(message);

/// <summary>설치한 모드 하나다.</summary>
/// <param name="Package">검증한 원문이다.</param><param name="Enabled">다음 미션에서 실행할지다. 새로 설치하거나 바꾼 모드는 꺼진 채로 시작한다.</param>
/// <param name="LastError">마지막 실행 오류다. 켜거나 끄면 지운다.</param>
public sealed record ModStoreEntry(ModPackageResult Package, bool Enabled, string? LastError);

/// <summary>
/// 모드 설치 목록이다. 사용 순서: 생성 → <see cref="Load"/> → 조회와 변경 → <see cref="Dispose"/>. 생성만으로는 파일을 읽지 않는다.
/// 변경은 새 파일을 모두 준비한 뒤 한 번에 바꾸고, 실패하면 이전 상태로 되돌린다. 모드 코드는 실행하지 않는다.
/// </summary>
/// <param name="user">사용자 데이터 루트다.</param><param name="validator">패키지 검증기다.</param>
/// <remarks>2026-12-25 MOD-5a1(2.455)에서 cpppj <c>platform/ModStore</c>를 옮겼다.</remarks>
public sealed class ModStore(UserDataRoot user, ModPackageValidator validator) : IDisposable
{
    /// <summary>목록 파일의 상한이다. 원문을 JSON 문자열로 한 번 더 감쌌을 때의 최악을 기준으로 한다.</summary>
    private const long MaxStoreBytes = ModContract.MaxInstalledMods * (2L * ModContract.MaxPackageBytes + 8192);
    /// <summary>저장하는 오류의 UTF-16 길이 상한이다.</summary>
    private const int MaxErrorLength = 2048;
    /// <summary>작업 폴더 이름에 붙이는 번호다. 게임 난수를 쓰지 않는다.</summary>
    private static int s_transaction;
    /// <summary>읽기·변경·반납을 차례로 하게 한다.</summary>
    private readonly Lock _gate = new();
    /// <summary>마지막으로 확인한 목록이다. id 순서다.</summary>
    private List<ModStoreEntry> _entries = [];
    /// <summary>마지막으로 읽거나 쓴 목록 파일의 원문이다. 다른 창이 바꿨는지 비교한다. 파일이 없었으면 null이다.</summary>
    private string? _raw;
    /// <summary>목록을 읽는 데 성공했는지다.</summary>
    private bool _loaded;
    /// <summary>반납했는지다. 그 뒤에는 어떤 파일도 쓰지 않는다.</summary>
    private bool _disposed;

    /// <summary>모드 원문이 있는 폴더다.</summary>
    /// <param name="user">사용자 데이터 루트다.</param>
    public static string RootPath(UserDataRoot user) => Path.Combine(user.Root, ModFiles.Folder);
    /// <summary>목록 파일이다.</summary>
    /// <param name="user">사용자 데이터 루트다.</param>
    public static string StatePath(UserDataRoot user) => Path.Combine(user.Saves(), "mods.json");

    /// <summary>경로의 속성이다. 없으면 null이다.</summary>
    /// <param name="path">확인할 경로다.</param>
    private static FileAttributes? Attributes(string path)
    {
        try { return File.GetAttributes(path); }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return null; }
    }
    /// <summary>링크가 아닌 파일 또는 폴더인지 확인한다. 쓰기 전에 부른다.</summary>
    /// <param name="path">확인할 경로다.</param><param name="directory">폴더여야 하는지다.</param><param name="missing">없어도 되는지다.</param>
    private static void Check(string path, bool directory, bool missing = false)
    {
        FileAttributes? flags = Attributes(path);
        if (flags is null && missing) return;
        if (flags is not { } value || (value & FileAttributes.ReparsePoint) != 0 || (value & FileAttributes.Directory) != 0 != directory) throw new ModStoreException("모드 저장 경로가 링크이거나 종류가 다릅니다: " + path);
    }
    /// <summary>폴더 하나를 만들고 링크가 아닌지 확인한다.</summary>
    /// <param name="path">만들 폴더다.</param>
    private static void EnsureChild(string path) { Directory.CreateDirectory(path); Check(path, true); }

    /// <summary>변경하는 동안 폴더 이름과 링크가 바뀌지 않게 잡고, 다른 게임 창의 변경을 막는다.</summary>
    private sealed class LockedRoot : IDisposable
    {
        /// <summary>다른 창과 겹치지 않게 잡은 잠금 파일이다. 닫으면 지워진다.</summary>
        private readonly FileStream _lock;
        /// <summary>잡고 있는 폴더 핸들이다. Windows에서만 채운다.</summary>
        private readonly List<SafeFileHandle> _pins = [];
        /// <summary>Mods 폴더의 핸들이다. 전체 초기화만 먼저 놓는다.</summary>
        private readonly SafeFileHandle? _mods;

        /// <summary>폴더를 만들고 잠근다.</summary>
        /// <param name="user">사용자 데이터 루트다.</param>
        /// <exception cref="ModStoreException">다른 창이 쓰는 중이거나 폴더가 링크다.</exception>
        public LockedRoot(UserDataRoot user)
        {
            FileStream? opened = null;
            try
            {
                UserDataRoot.EnsureDirectory(user.Root);
                Pin(user.Root);
                EnsureChild(user.Saves()); Pin(user.Saves());
                string path = Path.Combine(user.Saves(), "mods.lock");
                Check(path, false, true);
                try { opened = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { throw new ModStoreException("다른 창이 모드 저장소를 사용 중이거나 잠금을 열 수 없습니다: " + error.Message); }
                _lock = opened;
                EnsureChild(RootPath(user)); _mods = Pin(RootPath(user));
                EnsureChild(user.Cache()); Pin(user.Cache());
            }
            catch { Release(); opened?.Dispose(); throw; }
        }
        /// <summary>폴더가 옮겨지거나 지워지지 않게 연다.</summary>
        /// <param name="path">폴더다.</param>
        private SafeFileHandle? Pin(string path)
        {
            Check(path, true);
            if (!OperatingSystem.IsWindows()) return null;
            SafeFileHandle handle = OpenDirectory(path);
            _pins.Add(handle);
            if ((File.GetAttributes(handle) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != FileAttributes.Directory) throw new ModStoreException("모드 저장 폴더가 링크로 바뀌었습니다: " + path);
            return handle;
        }
        /// <summary>링크를 따라가지 않고 삭제 공유 없이 폴더를 연다.</summary>
        [SupportedOSPlatform("windows")]
        private static SafeFileHandle OpenDirectory(string path)
        {
            SafeFileHandle handle = CreateFileW(Path.GetFullPath(path), 0x81, 3, 0, 3, 0x02200000, 0);
            if (!handle.IsInvalid) return handle;
            string reason = new Win32Exception(Marshal.GetLastPInvokeError()).Message;
            handle.Dispose();
            throw new ModStoreException("모드 저장 폴더를 열 수 없습니다: " + path + ": " + reason);
        }
        /// <summary>Mods 폴더 자체를 옮길 수 있게 먼저 놓는다.</summary>
        public void ReleaseMods() => _mods?.Dispose();
        /// <summary>폴더를 모두 놓는다.</summary>
        private void Release() { foreach (SafeFileHandle pin in _pins) pin.Dispose(); } // 이미 놓은 핸들은 다시 놓아도 된다.
        /// <summary>폴더를 먼저 놓고 다른 창에 차례를 넘긴다.</summary>
        public void Dispose() { Release(); _lock.Dispose(); }
        /// <summary>폴더 핸들을 여는 데 쓴다. .NET 파일 함수는 폴더를 열지 못한다.</summary>
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);
    }

    /// <summary>목록 파일의 원문을 읽는다. 없으면 null이다.</summary>
    private string? ReadState()
    {
        string path = StatePath(user);
        if (Attributes(path) is null) return null;
        Check(path, false);
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > MaxStoreBytes) throw new ModStoreException("모드 목록 파일이 너무 큽니다.");
        byte[] bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        return ModText.DecodeStrict(bytes) ?? throw new ModStoreException("모드 목록 파일의 UTF-8이 손상되었습니다.");
    }
    /// <summary>새 파일을 쓰고 디스크까지 내린다. 이미 있으면 실패한다.</summary>
    /// <param name="path">새 파일이다.</param><param name="text">내용이다.</param>
    private static void WriteNew(string path, string text)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        file.Write(Encoding.UTF8.GetBytes(text));
        file.Flush(true);
    }
    /// <summary>한 번의 변경에 쓸 새 작업 폴더를 Cache 아래에 만든다. 남아 있는 복구 폴더는 건드리지 않는다.</summary>
    /// <param name="user">사용자 데이터 루트다.</param>
    private static string Transaction(UserDataRoot user)
    {
        // 같은 이름이 있으면 다음 번호를 쓴다.
        for (int attempt = 0; attempt < 4096; attempt++)
        {
            string path = Path.Combine(user.Cache(), $"mod-txn-{Environment.ProcessId}-{Interlocked.Increment(ref s_transaction)}");
            if (Attributes(path) is not null) continue;
            Directory.CreateDirectory(path);
            return path;
        }
        throw new ModStoreException("모드 작업 폴더를 만들 수 없습니다.");
    }
    /// <summary>옮기거나 지울 폴더 안에 링크가 없는지 확인한다.</summary>
    /// <param name="root">폴더다.</param>
    private static void CheckTree(string root)
    {
        Check(root, true);
        var pending = new Stack<string>([root]);
        // 링크를 따라가지 않고 모든 항목의 속성을 본다.
        while (pending.TryPop(out string? path))
            // 폴더의 모든 항목을 돌며 링크가 있으면 거부한다.
            foreach (FileSystemInfo entry in new DirectoryInfo(path).EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
            {
                if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) throw new ModStoreException("모드 폴더 안에 링크가 있습니다: " + entry.FullName);
                if ((entry.Attributes & FileAttributes.Directory) != 0) pending.Push(entry.FullName);
            }
    }
    /// <summary>성공한 변경의 작업 폴더를 지운다. 지우지 못해도 변경은 유효하므로 기록만 남긴다.</summary>
    /// <param name="path">작업 폴더다.</param><param name="user">사용자 데이터 루트다.</param>
    private static void Collect(string path, UserDataRoot user)
    {
        try
        {
            string target = Path.GetFullPath(path);
            if (Path.GetDirectoryName(target) != Path.GetFullPath(user.Cache()) || !Path.GetFileName(target).StartsWith("mod-txn-", StringComparison.Ordinal)) throw new ModStoreException("모드 정리 대상이 작업 폴더가 아닙니다.");
            CheckTree(target);
            Directory.Delete(target, true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { ErrorLog.Record(LogLevel.Warning, "Mods", "모드 작업 폴더를 지우지 못함: " + path + ": " + error.Message); }
    }
    /// <summary>목록 파일을 새 내용으로 한 번에 바꾼다.</summary>
    /// <param name="user">사용자 데이터 루트다.</param><param name="transaction">작업 폴더다.</param><param name="raw">새 내용이다.</param>
    private static void WriteIndex(UserDataRoot user, string transaction, string raw)
    {
        string next = Path.Combine(transaction, "index-next.json"), previous = Path.Combine(transaction, "index-previous.json"), path = StatePath(user);
        WriteNew(next, raw);
        if (Attributes(path) is null) { File.Move(next, path); return; }
        Check(path, false);
        try { File.Replace(next, path, previous); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            if (Attributes(path) is null && Attributes(previous) is not null) File.Move(previous, path); // 드물게 이전 파일만 치워진 상태로 실패할 수 있다.
            throw new ModStoreException("모드 목록을 저장하지 못했습니다: " + error.Message);
        }
    }
    /// <summary>목록을 파일 형식으로 바꾼다.</summary>
    /// <param name="entries">id 순서의 목록이다.</param>
    private static string Encode(IEnumerable<ModStoreEntry> entries) => ModJson.Object().Set("version", 1)
        .Set("mods", ModJson.Array(entries.Select(entry => ModJson.Object().Set("package", entry.Package.Normalized).Set("enabled", entry.Enabled).Set("lastError", entry.LastError)))).Dump();
    /// <summary>오류를 저장 길이에 맞춘다. 보조 평면 글자를 반으로 자르지 않는다.</summary>
    /// <param name="error">원래 오류다.</param>
    private static string ErrorText(string error)
    {
        string text = ModText.EscapeSurrogates(error);
        if (text.Length <= MaxErrorLength) return text;
        return text[..(char.IsHighSurrogate(text[MaxErrorLength - 1]) ? MaxErrorLength - 1 : MaxErrorLength)];
    }

    /// <summary>변경할 수 있는 상태인지 확인한다.</summary>
    private void Ready()
    {
        if (_disposed) throw new ModStoreException("모드 저장소 수명이 끝났습니다");
        if (!_loaded) throw new ModStoreException("모드 저장소를 먼저 읽어야 합니다");
    }
    /// <summary>목록과 모든 설치 원문이 마지막으로 읽은 그대로인지 확인한다. 다른 창이나 사용자가 바꾼 내용을 덮지 않는다.</summary>
    private void Unchanged()
    {
        if (ReadState() != _raw) throw new ModStoreException("다른 창에서 모드 저장소가 바뀌었습니다. 다시 읽으십시오");
        foreach (ModStoreEntry entry in _entries) // 다른 모드까지 온전해야 목록 전체를 다시 쓸 수 있다.
            if (ModFiles.ReadDirectory(user, entry.Package.Id, validator) is not { Succeeded: true } current || current.Normalized != entry.Package.Normalized) throw new ModStoreException("설치 모드 원문이 바뀌었습니다. 다시 읽기/명시 교체가 필요합니다");
    }
    /// <summary>설치한 모드의 위치다.</summary>
    /// <param name="id">모드 id다.</param>
    private int Find(string id) => _entries.FindIndex(entry => entry.Package.Id == id) is >= 0 and int index ? index : throw new ModStoreException("설치되지 않은 모드 id");
    /// <summary>목록 파일을 바꾸고, 성공한 뒤에만 메모리의 목록을 바꾼다.</summary>
    /// <param name="next">새 목록이다.</param><param name="transaction">작업 폴더다.</param>
    private void Save(List<ModStoreEntry> next, string transaction)
    {
        next.Sort((left, right) => string.CompareOrdinal(left.Package.Id, right.Package.Id));
        string raw = Encode(next);
        if (ReadState() != _raw) throw new ModStoreException("모드 파일 준비 중 목록이 바뀌었습니다. 다시 읽으십시오");
        WriteIndex(user, transaction, raw);
        _entries = next; _raw = raw;
    }

    /// <summary>파일을 읽어 목록을 새로 만든다. 하나라도 손상되었으면 예외를 던지고 이전 목록을 유지한다.</summary>
    public void Load()
    {
        lock (_gate)
        {
            if (_disposed) throw new ModStoreException("모드 저장소 수명이 끝났습니다");
            if (Attributes(user.Root) is null) { _entries = []; _raw = null; _loaded = true; return; }
            using var root = new LockedRoot(user);
            string? raw = ReadState();
            var next = new List<ModStoreEntry>();
            if (raw is not null)
            {
                if (ModJson.Parse(raw) is not { IsObject: true } json || json.Members.Count != 2 || json["version"].AsDouble(-1) != 1 || !json["mods"].IsArray || json["mods"].Items.Count > ModContract.MaxInstalledMods) throw new ModStoreException("모드 목록 파일이 손상되었습니다.");
                // 목록에 적힌 원문과 실제 파일이 모두 같아야 한다.
                foreach (ModJson row in json["mods"].Items)
                {
                    ModJson error = row["lastError"];
                    if (row.Members.Count != 3 || !row["package"].IsString || !row["enabled"].IsBool || !(row.Has("lastError") && (error.IsNull || error.IsString))) throw new ModStoreException("모드 목록 항목 형식 오류");
                    ModPackageResult package = validator.Validate(row["package"].AsString());
                    if (!package.Succeeded) throw new ModStoreException(package.Message);
                    if (!ModFiles.IdAllowed(package.Id)) throw new ModStoreException("모드 디렉터리 id 오류");
                    if (next.Exists(entry => entry.Package.Id == package.Id)) throw new ModStoreException("중복된 저장 모드 id");
                    ModPackageResult actual = ModFiles.ReadDirectory(user, package.Id, validator);
                    if (!actual.Succeeded || actual.Normalized != package.Normalized) throw new ModStoreException("모드 설치 파일과 저장 원문 불일치");
                    if (error.IsString && ErrorText(error.AsString()) != error.AsString()) throw new ModStoreException("모드 마지막 오류 길이/UTF-8 오류");
                    next.Add(new(package, row["enabled"].AsBool(), error.IsNull ? null : error.AsString()));
                }
            }
            next.Sort((left, right) => string.CompareOrdinal(left.Package.Id, right.Package.Id));
            _entries = next; _raw = raw; _loaded = true;
        }
    }
    /// <summary>읽기에 성공했고 아직 반납하지 않았는지다.</summary>
    public bool Loaded { get { lock (_gate) return _loaded && !_disposed; } }
    /// <summary>설치한 모드의 목록이다. id 순서다.</summary>
    public IReadOnlyList<ModStoreEntry> List() { lock (_gate) return [.. _entries]; }
    /// <summary>켜진 모드의 원문이다. 다음 미션에 넘긴다.</summary>
    public IReadOnlyList<ModPackageResult> EnabledPackages() { lock (_gate) { Ready(); return [.. _entries.Where(entry => entry.Enabled).Select(entry => entry.Package)]; } }

    /// <summary>모드를 설치한다. 같은 id가 있으면 확인한 이전 원문을 함께 주어야 바꾼다. 어느 쪽이든 꺼진 상태로 시작한다.</summary>
    /// <param name="text">패키지 원문이다.</param><param name="expectedReplacement">바꿔도 된다고 확인한 이전 정규화 원문이다. 새로 설치할 때는 null이다.</param>
    public void Install(string text, string? expectedReplacement = null)
    {
        lock (_gate)
        {
            Ready();
            ModPackageResult package = validator.Validate(text);
            if (!package.Succeeded) throw new ModStoreException(package.Code + ": " + package.Message);
            string id = package.Id;
            if (!ModFiles.IdAllowed(id)) throw new ModStoreException("Windows에 저장할 수 없는 모드 id");
            using var root = new LockedRoot(user);
            Unchanged();
            List<ModStoreEntry> next = [.. _entries];
            int found = next.FindIndex(entry => entry.Package.Id == id);
            bool replacing = found >= 0;
            if (replacing && expectedReplacement != next[found].Package.Normalized) throw new ModStoreException("같은 id가 있습니다. 현재 모드를 확인하고 명시적으로 교체하십시오");
            if (!replacing && expectedReplacement is not null) throw new ModStoreException("교체를 확인한 모드가 삭제되었습니다. 다시 읽으십시오");
            if (!replacing && next.Count >= ModContract.MaxInstalledMods) throw new ModStoreException("모드 설치 개수 한도 초과");
            string target = Path.Combine(RootPath(user), id);
            if (!replacing && Attributes(target) is not null) throw new ModStoreException("관리되지 않은 같은 이름의 모드 폴더가 있습니다. 자동 덮어쓰지 않습니다");
            var installed = new ModStoreEntry(package, false, null);
            if (replacing) next[found] = installed; else next.Add(installed);
            string transaction = Transaction(user), staged = Path.Combine(transaction, ModFiles.Folder, id), previous = Path.Combine(transaction, "previous");
            Directory.CreateDirectory(staged);
            WriteNew(Path.Combine(staged, "manifest.json"), package.Package["manifest"].Dump());
            // 모듈 경로는 검증기가 폴더 안의 ASCII 상대 경로로 제한했다.
            foreach ((string name, ModJson source) in package.Package["modules"].Members)
            {
                string path = Path.Combine(staged, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                WriteNew(path, source.AsString());
            }
            ModPackageResult prepared = ModFiles.ReadDirectory(new UserDataRoot(transaction), id, validator);
            if (!prepared.Succeeded || prepared.Normalized != package.Normalized) throw new ModStoreException("준비한 모드 파일이 원문과 다릅니다. Windows 경로 별칭을 확인하십시오");
            bool movedOld = false, movedNew = false;
            try
            {
                if (replacing) { CheckTree(target); Directory.Move(target, previous); movedOld = true; }
                Directory.Move(staged, target); movedNew = true;
                Save(next, transaction);
            }
            catch { Restore(transaction, () => { if (movedNew) Directory.Move(target, staged); if (movedOld) Directory.Move(previous, target); }); throw; }
            Collect(transaction, user);
        }
    }
    /// <summary>실패한 변경을 되돌린다. 되돌리지도 못하면 작업 폴더를 남겨 두고 위치를 기록한다.</summary>
    /// <param name="transaction">작업 폴더다.</param><param name="undo">되돌리는 일이다.</param>
    private static void Restore(string transaction, Action undo)
    {
        try { undo(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { ErrorLog.Record(LogLevel.Error, "Mods", "모드 복구 폴더 보존: " + transaction + ": " + error.Message); }
    }
    /// <summary>항목 하나를 바꾸어 저장한다.</summary>
    /// <param name="id">모드 id다.</param><param name="change">새 항목을 만든다.</param>
    private void Update(string id, Func<ModStoreEntry, ModStoreEntry> change)
    {
        using var root = new LockedRoot(user);
        Unchanged();
        List<ModStoreEntry> next = [.. _entries];
        int index = Find(id);
        next[index] = change(next[index]);
        string transaction = Transaction(user);
        Save(next, transaction);
        Collect(transaction, user);
    }
    /// <summary>모드를 켜거나 끈다. 마지막 오류는 지운다.</summary>
    /// <param name="id">모드 id다.</param><param name="enabled">다음 미션에서 실행할지다.</param>
    public void SetEnabled(string id, bool enabled) { lock (_gate) { Ready(); Update(id, entry => entry with { Enabled = enabled, LastError = null }); } }
    /// <summary>모드를 지운다. 진행 중인 미션의 모드는 그 미션이 끝날 때까지 돈다.</summary>
    /// <param name="id">모드 id다.</param>
    public void Remove(string id)
    {
        lock (_gate)
        {
            Ready();
            using var root = new LockedRoot(user);
            Unchanged();
            List<ModStoreEntry> next = [.. _entries];
            next.RemoveAt(Find(id));
            string target = Path.Combine(RootPath(user), id);
            CheckTree(target);
            string transaction = Transaction(user), previous = Path.Combine(transaction, "previous");
            Directory.Move(target, previous);
            try { Save(next, transaction); }
            catch { Restore(transaction, () => Directory.Move(previous, target)); throw; }
            Collect(transaction, user);
        }
    }
    /// <summary>실행 중 오류가 난 모드를 끄고 오류를 남긴다. 그 사이 바뀌거나 지워진 모드는 건드리지 않는다.</summary>
    /// <param name="id">모드 id다.</param><param name="expectedPackage">오류를 낸 원문이다.</param><param name="error">오류다.</param>
    /// <returns>저장했으면 참이다.</returns>
    public bool DisableIfPackage(string id, string expectedPackage, string error)
    {
        lock (_gate)
        {
            if (_disposed) return false;
            Ready();
            if (!_entries.Exists(entry => entry.Package.Id == id && entry.Package.Normalized == expectedPackage)) return false;
            Update(id, entry => entry with { Enabled = false, LastError = ErrorText(error) });
            return true;
        }
    }
    /// <summary>저장소를 닫는다. 늦게 온 오류가 초기화한 자료를 되살리지 못한다.</summary>
    public void Dispose() { lock (_gate) { _disposed = true; _loaded = false; _entries = []; _raw = null; } }

    /// <summary>설정 초기화에서 모든 모드를 지운다. 목록이 손상되었어도 되고, 실패하면 이전 상태로 되돌린다. 맵·로그·진행 파일은 건드리지 않는다.</summary>
    /// <param name="user">사용자 데이터 루트다.</param>
    public static void ResetAll(UserDataRoot user)
    {
        if (Attributes(user.Root) is null) return;
        using var root = new LockedRoot(user);
        string mods = RootPath(user);
        CheckTree(mods);
        string transaction = Transaction(user), previous = Path.Combine(transaction, "previous");
        root.ReleaseMods();
        Directory.Move(mods, previous);
        try { EnsureChild(mods); WriteIndex(user, transaction, Encode([])); }
        catch { Restore(transaction, () => { if (Attributes(mods) is not null) Directory.Delete(mods); Directory.Move(previous, mods); }); throw; }
        Collect(transaction, user);
    }
}
