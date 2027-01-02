// !state.dat 옆의 !state.dat.lan 기록이다. 저장한 전투가 완전한지, 어느 LAN 전투·모드의 것인지 확인한다.
using System.Buffers.Binary;
using System.Security.Cryptography;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 LanRecoveryException, LanRecoveryReadKind, LanRecoveryRead 등 형식이 있다.
namespace Netstorm.Client;

/// <summary>복구 기록이 손상됐거나 짝이 맞지 않는다.</summary>
/// <param name="message">원인이다.</param>
public sealed class LanRecoveryException(string message) : IOException(message);

/// <summary>저장한 전투를 읽었을 때의 분류다.</summary>
public enum LanRecoveryReadKind
{
    /// <summary>저장이 없다.</summary>
    Absent,
    /// <summary>기록 없이 원본 저장만 있다. 이전 판이 만든 파일이다.</summary>
    Legacy,
    /// <summary>LAN 대기실에서 시작하지 않은 전투다.</summary>
    Ordinary,
    /// <summary>모드 없는 LAN 전투다.</summary>
    LanEmpty,
    /// <summary>모드가 있는 LAN 전투다.</summary>
    LanMods,
    /// <summary>손상됐거나 저장이 끝나지 않아 쓰지 않는다.</summary>
    Blocked,
}

/// <summary>검증한 저장의 사본이다.</summary>
/// <param name="Kind">분류다.</param><param name="NativeImage">기록과 해시가 같은 976바이트다. Legacy·Absent·Blocked면 비어 있다.</param>
/// <param name="Capsule">LAN 전투의 내부 자료다. 내용 검증은 부르는 쪽이 한다.</param><param name="Error">Blocked의 원인이다.</param>
public sealed record LanRecoveryRead(LanRecoveryReadKind Kind, byte[] NativeImage, byte[] Capsule, string Error);

/// <summary>한 번의 저장에 붙일 LAN 전투 자료다.</summary>
/// <param name="Capsule">직렬화한 내부 자료다.</param><param name="Identity">오류 목록을 뺀 같은 자료다. 같은 Session에서 전투가 바뀌지 않았는지 본다.</param>
/// <param name="Faulted">오류로 꺼진 모드 id다.</param><param name="HasMods">모드가 있는 전투인지다.</param>
public sealed record LanRecoveryPayload(byte[] Capsule, byte[] Identity, IReadOnlyCollection<string> Faulted, bool HasMods);

/// <summary>저장 파일 곁의 기록을 읽고 쓰고 지운다. cpppj·elecpj와 같은 형식이라 세 게임이 같은 저장을 이어 쓸 수 있다.</summary>
/// <remarks>
/// 사용 순서: 전투마다 <see cref="NewSession"/> → 저장할 때 <see cref="LanRecoverySession"/>을 저장 장치의 관문으로 준다 → 다시 들어올 때 <see cref="Read"/>.
/// 근거는 cpppj <c>client/LanRecoveryStore</c>다. DN은 한 스레드에서만 저장하므로 메모리 잠금은 두지 않는다. 2026-12-25 DN 2.458(MOD-5b4)에서 추가했다.
/// </remarks>
public sealed class LanRecoveryStore : IDisposable
{
    /// <summary>내부 자료의 상한이다. 모드 8개의 원문과 구성·경로를 담는다.</summary>
    public const int MaxCapsuleBytes = 8 * 1048576 + 8192;
    /// <summary>기록 전체의 상한이다. 머리 72바이트와 SHA-256 32바이트를 더한다.</summary>
    private const int MaxRecordBytes = MaxCapsuleBytes + 104;
    /// <summary>원본 저장의 고정 길이다.</summary>
    private const int NativeBytes = 976;
    /// <summary>기록 파일과 교체 중에만 있는 파일의 이름 꼬리다.</summary>
    private static readonly string[] Suffixes = [".lan", ".lan.next", ".lan.prev"];
    /// <summary>반납했는지다.</summary>
    private bool _disposed;
    /// <summary>지금 저장할 수 있는 Session이다. 새 전투가 시작되면 이전 것은 저장하지 못한다.</summary>
    private LanRecoverySession? _current;

    /// <summary>저장 파일 위치만 기억한다. 파일은 만들지 않는다.</summary>
    /// <param name="nativeFile">!state.dat의 절대 경로다.</param>
    public LanRecoveryStore(string nativeFile)
    {
        if (!Path.IsPathFullyQualified(nativeFile) || Path.GetFileName(nativeFile).Length == 0) throw new ArgumentException("복구 저장의 절대 경로가 필요합니다", nameof(nativeFile));
        NativeFile = Path.GetFullPath(nativeFile);
    }
    /// <summary>원본 저장 파일이다.</summary>
    public string NativeFile { get; }
    /// <summary>마지막 저장 실패의 원인이다. 성공하면 비운다.</summary>
    public string LastFailure { get; private set; } = "";
    /// <summary>실패를 로그에 남길 장치다.</summary>
    public Action<string>? Failed { get; set; }

    /// <summary>새 전투의 저장 권한을 만든다. 이전 전투는 더 저장하지 못한다.</summary>
    /// <param name="capture">저장할 때마다 LAN 전투 자료를 주는 장치다. null을 돌려주면 일반 저장이다. 준비가 안 됐으면 예외를 던져 저장을 막는다.</param>
    public LanRecoverySession NewSession(Func<LanRecoveryPayload?>? capture = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _current = new LanRecoverySession(this, capture);
    }
    /// <summary>이 Session이 아직 저장할 수 있는지다.</summary>
    internal bool Owns(LanRecoverySession session) => !_disposed && ReferenceEquals(_current, session);
    /// <summary>실패를 기억하고 알린다.</summary>
    internal void Fail(string message) { LastFailure = message; Failed?.Invoke(message); }
    /// <summary>성공 뒤 이전 실패를 지운다.</summary>
    internal void Succeed() => LastFailure = "";
    /// <summary>이후의 저장을 막는다. 파일은 지우지 않는다.</summary>
    public void Dispose() { _disposed = true; _current = null; }

    /// <summary>기록과 원본 저장이 짝이 맞는지 확인해 읽는다. 예외를 던지지 않고 Blocked로 돌려준다.</summary>
    public LanRecoveryRead Read()
    {
        if (_disposed) return new(LanRecoveryReadKind.Blocked, [], [], "반납한 복구 저장소");
        try
        {
            bool native = FileExists(NativeFile);
            if (!native && !FileExists(NativeFile + ".lan") && !HasArtifacts(NativeFile)) return new(LanRecoveryReadKind.Absent, [], [], "");
            using FileStream disk = Lock(NativeFile);
            if (HasArtifacts(NativeFile)) throw new LanRecoveryException("복구 기록 교체가 끝나지 않았습니다");
            if (!FileExists(NativeFile + ".lan")) return new(native ? LanRecoveryReadKind.Legacy : LanRecoveryReadKind.Absent, [], [], "");
            Record record = Decode(ReadBytes(NativeFile + ".lan", MaxRecordBytes));
            if (record.Kind == RecordKind.Pending) throw new LanRecoveryException("저장이 끝나기 전에 멈춘 전투입니다");
            byte[] image = ReadBytes(NativeFile, NativeBytes);
            CheckNative(image);
            if (!SHA256.HashData(image).AsSpan().SequenceEqual(record.NativeHash)) throw new LanRecoveryException("저장 파일과 복구 기록의 해시가 다릅니다");
            if (record.Kind == RecordKind.Ordinary) return new(LanRecoveryReadKind.Ordinary, image, [], "");
            // 모드 검증기를 준비하기 전에 표식과 모드 유무만 본다.
            byte[] capsule = record.Capsule;
            if (capsule.Length < 60 || !SHA256.HashData(capsule.AsSpan(0, capsule.Length - 32)).AsSpan().SequenceEqual(capsule.AsSpan(capsule.Length - 32))) throw new LanRecoveryException("복구 내부 자료의 해시가 다릅니다");
            uint mods = Number(capsule, 16);
            if (!capsule.AsSpan(0, 8).SequenceEqual("NSLCAP01"u8) || Number(capsule, 8) != 1 || Number(capsule, 12) == 0 || mods > 1 || mods != (record.Kind == RecordKind.LanMods ? 1u : 0u)) throw new LanRecoveryException("복구 내부 자료의 머리 오류");
            return new(mods != 0 ? LanRecoveryReadKind.LanMods : LanRecoveryReadKind.LanEmpty, image, capsule, "");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return new(LanRecoveryReadKind.Blocked, [], [], error.Message); }
    }

    /// <summary>원본 저장을 지우고, 실제로 없어졌으면 기록도 지운다. 저장 중인 다른 게임이 있으면 지우지 않는다.</summary>
    /// <param name="nativeFile">!state.dat의 절대 경로다.</param><param name="deleteNative">원본 삭제 본체다.</param>
    /// <returns>원본 삭제의 결과다. 잠그지 못하면 -1이다.</returns>
    public static int DeleteCheckpoint(string nativeFile, Func<int> deleteNative)
    {
        ArgumentNullException.ThrowIfNull(deleteNative);
        try
        {
            if (!Directory.Exists(Path.GetDirectoryName(nativeFile))) return deleteNative();
            using FileStream disk = Lock(nativeFile);
            // 원본을 지우기 전에 기록의 종류를 모두 확인한다.
            foreach (string suffix in Suffixes) _ = FileExists(nativeFile + suffix);
            int result = deleteNative();
            // 원본 저장 파일이 지워졌으면 딸린 복구 파일들도 함께 지운다.
            if (!FileExists(nativeFile)) foreach (string suffix in Suffixes) Remove(nativeFile + suffix);
            return result;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return -1; }
    }

    /// <summary>기록의 상태다. Pending은 원본 저장을 열기 전에 쓰는 무효 표시다.</summary>
    internal enum RecordKind : uint { Pending = 0, Ordinary = 1, LanEmpty = 2, LanMods = 3 }
    /// <summary>한 번의 저장에 대한 기록이다.</summary>
    /// <param name="Kind">상태다.</param><param name="Nonce">저장마다 다른 16바이트다.</param><param name="NativeHash">원본 저장의 SHA-256이다.</param><param name="Capsule">LAN 전투 자료다.</param>
    internal sealed record Record(RecordKind Kind, byte[] Nonce, byte[] NativeHash, byte[] Capsule)
    {
        /// <summary>새 세대의 무효 표시를 만든다. 게임 난수는 쓰지 않는다.</summary>
        public static Record Pending() => new(RecordKind.Pending, RandomNumberGenerator.GetBytes(16), new byte[32], []);
    }
    /// <summary>기록을 고정 바이트로 만든다.</summary>
    internal static byte[] Encode(Record record)
    {
        var bytes = new byte[104 + record.Capsule.Length];
        "NSLREC01"u8.CopyTo(bytes);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(8), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(12), (uint)record.Kind);
        record.Nonce.CopyTo(bytes, 16);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(32), record.Kind == RecordKind.Pending ? 0u : NativeBytes);
        record.NativeHash.CopyTo(bytes, 36);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(68), (uint)record.Capsule.Length);
        record.Capsule.CopyTo(bytes, 72);
        SHA256.HashData(bytes.AsSpan(0, bytes.Length - 32)).CopyTo(bytes, bytes.Length - 32);
        return bytes;
    }
    /// <summary>해시·버전·필드 조합을 모두 확인해 기록을 읽는다.</summary>
    internal static Record Decode(byte[] bytes)
    {
        if (bytes.Length is < 104 or > MaxRecordBytes) throw new LanRecoveryException("복구 기록의 길이 오류");
        if (!SHA256.HashData(bytes.AsSpan(0, bytes.Length - 32)).AsSpan().SequenceEqual(bytes.AsSpan(bytes.Length - 32))) throw new LanRecoveryException("복구 기록의 해시가 다릅니다");
        uint kind = Number(bytes, 12), native = Number(bytes, 32), length = Number(bytes, 68);
        byte[] hash = bytes[36..68];
        if (!bytes.AsSpan(0, 8).SequenceEqual("NSLREC01"u8) || Number(bytes, 8) != 1 || kind > 3) throw new LanRecoveryException("지원하지 않는 복구 기록");
        if (length != bytes.Length - 104 || (kind == 0 ? native != 0 || length != 0 || hash.AsSpan().ContainsAnyExcept((byte)0) : native != NativeBytes) || (kind == 1 && length != 0) || (kind >= 2 && length == 0))
            throw new LanRecoveryException("복구 기록의 필드 조합 오류");
        return new((RecordKind)kind, bytes[16..32], hash, bytes[72..^32]);
    }
    /// <summary>원본 저장이 버전·소유자·이름·여덟 행의 기본 형식을 갖췄는지 본다.</summary>
    internal static void CheckNative(byte[] bytes)
    {
        if (bytes.Length != NativeBytes || Number(bytes, 0) != 0xa004e || Number(bytes, 260) is < 1 or > 8 || !bytes.AsSpan(4, 256).Contains((byte)0)) throw new LanRecoveryException("복구할 저장 파일의 형식 오류");
        // 여덟 참가자 행의 번호가 차례대로인지 본다.
        for (int owner = 1; owner <= 8; owner++) if (Number(bytes, 272 + (owner - 1) * 86) != owner) throw new LanRecoveryException("복구할 저장 파일의 참가자 순서 오류");
    }
    /// <summary>작은 끝 정수를 읽는다.</summary>
    private static uint Number(byte[] bytes, int at) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at));

    /// <summary>일반 파일이 있는지 본다. 링크나 폴더면 예외다.</summary>
    private static bool FileExists(string path)
    {
        FileAttributes flags;
        try { flags = File.GetAttributes(path); }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return false; }
        if ((flags & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) throw new IOException("복구 파일이 일반 파일이 아닙니다: " + path);
        return true;
    }
    /// <summary>교체 도중에 멈춘 파일이 남았는지다. 남았으면 저장을 믿지 않는다.</summary>
    internal static bool HasArtifacts(string native) => FileExists(native + ".lan.next") || FileExists(native + ".lan.prev");
    /// <summary>있으면 지운다.</summary>
    private static void Remove(string path) { if (FileExists(path)) File.Delete(path); }
    /// <summary>길이를 확인한 뒤 전부 읽는다.</summary>
    internal static byte[] ReadBytes(string path, int limit)
    {
        if (!FileExists(path)) throw new FileNotFoundException("복구 파일이 없습니다: " + path, path);
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > limit) throw new LanRecoveryException("복구 파일이 너무 큽니다: " + path);
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        return bytes;
    }
    /// <summary>기록 파일을 읽는다.</summary>
    internal static Record ReadRecord(string native) => Decode(ReadBytes(native + ".lan", MaxRecordBytes));
    /// <summary>다른 게임의 저장과 겹치지 않게 잠근다. 닫으면 잠금 파일도 없어진다.</summary>
    /// <param name="native">원본 저장 파일이다.</param>
    internal static FileStream Lock(string native)
    {
        string path = native + ".lan.lock";
        _ = FileExists(path);
        return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
    }
    /// <summary>새 기록을 다 쓴 뒤에 바꿔 놓는다. 중간에 멈추면 .next나 .prev가 남아 다음 읽기가 막힌다.</summary>
    internal static void WriteRecord(string native, Record record)
    {
        string main = native + ".lan", next = native + ".lan.next", previous = native + ".lan.prev";
        bool exists = FileExists(main); _ = HasArtifacts(native);
        byte[] bytes = Encode(record);
        using (var file = new FileStream(next, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough)) { file.Write(bytes); file.Flush(flushToDisk: true); }
        Remove(previous);
        if (exists) File.Replace(next, main, previous); else File.Move(next, main);
        if (!ReadBytes(main, MaxRecordBytes).AsSpan().SequenceEqual(bytes)) throw new IOException("복구 기록을 다시 읽은 내용이 다릅니다");
        Remove(previous);
    }
}

/// <summary>한 전투의 저장 권한이다. 원본 저장을 열기 전에 무효 표시를 쓰고, 끝까지 저장됐을 때만 완료 기록으로 바꾼다.</summary>
/// <remarks>2026-12-25 DN 2.458(MOD-5b4)에서 cpppj <c>LanRecoverySession</c>을 옮겼다.</remarks>
public sealed class LanRecoverySession : ISavedStateWriteGuard
{
    /// <summary>같은 저장 파일의 소유자다.</summary>
    private readonly LanRecoveryStore _store;
    /// <summary>LAN 전투 자료 공급자다.</summary>
    private readonly Func<LanRecoveryPayload?>? _capture;
    /// <summary>저장하는 동안 잡는 잠금이다.</summary>
    private FileStream? _disk;
    /// <summary>이번 저장의 무효 표시와 자료다.</summary>
    private (LanRecoveryStore.Record Record, LanRecoveryPayload? Payload)? _pending;
    /// <summary>마지막으로 완료한 기록과 자료다.</summary>
    private (LanRecoveryStore.Record Record, LanRecoveryPayload? Payload)? _last;
    /// <summary>권한을 반납했는지다.</summary>
    private bool _retired;

    /// <summary>저장소가 새 전투마다 만든다.</summary>
    internal LanRecoverySession(LanRecoveryStore store, Func<LanRecoveryPayload?>? capture) { _store = store; _capture = capture; }
    /// <summary>이 전투의 저장을 끝낸다. 전투를 떠나거나 저장을 지울 때 부른다.</summary>
    public void Retire() => _retired = true;
    /// <summary>지금 저장해도 되는지다.</summary>
    private bool Active => !_retired && _store.Owns(this);

    /// <inheritdoc/>
    public bool BeforeOpen(string path)
    {
        if (!Active || _disk is not null) return false;
        try
        {
            if (!string.Equals(Path.GetFullPath(path), _store.NativeFile, StringComparison.OrdinalIgnoreCase)) throw new IOException("저장 파일의 경로가 다릅니다");
            LanRecoveryPayload? payload = _capture?.Invoke();
            if (_last is { } last) CheckContinuity(last.Payload, payload);
            Directory.CreateDirectory(Path.GetDirectoryName(_store.NativeFile)!);
            _disk = LanRecoveryStore.Lock(_store.NativeFile);
            var pending = LanRecoveryStore.Record.Pending();
            LanRecoveryStore.WriteRecord(_store.NativeFile, pending);
            _pending = (pending, payload);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            Release();
            _store.Fail("전투 저장을 시작하지 못했습니다: " + error.Message);
            return false;
        }
    }
    /// <inheritdoc/>
    public void Finished(bool completed)
    {
        if (_disk is null) return;
        try
        {
            if (!Active || _pending is not { } pending) return;
            if (!completed) { _store.Fail("전투 저장이 끝나지 않아 이 저장으로는 복구하지 않습니다"); return; }
            if (LanRecoveryStore.HasArtifacts(_store.NativeFile) || !LanRecoveryStore.ReadRecord(_store.NativeFile).Nonce.AsSpan().SequenceEqual(pending.Record.Nonce)) throw new IOException("저장하는 동안 복구 기록이 바뀌었습니다");
            byte[] native = LanRecoveryStore.ReadBytes(_store.NativeFile, 976);
            LanRecoveryStore.CheckNative(native);
            var kind = pending.Payload is null ? LanRecoveryStore.RecordKind.Ordinary : pending.Payload.HasMods ? LanRecoveryStore.RecordKind.LanMods : LanRecoveryStore.RecordKind.LanEmpty;
            var record = pending.Record with { Kind = kind, NativeHash = SHA256.HashData(native), Capsule = pending.Payload?.Capsule ?? [] };
            LanRecoveryStore.WriteRecord(_store.NativeFile, record);
            _last = (record, pending.Payload);
            _store.Succeed();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { _store.Fail("전투 저장의 복구 기록을 마치지 못했습니다: " + error.Message); }
        finally { Release(); }
    }
    /// <summary>모드가 오류로 꺼졌을 때, 원본 저장은 그대로 두고 기록의 오류 목록만 늘린다.</summary>
    /// <returns>기록이 최신이면 참이다. 아직 저장한 적이 없으면 거짓이며 다음 저장에 함께 담긴다.</returns>
    public bool Refresh()
    {
        if (!Active || _disk is not null || _last is not { Payload: { } before } last) return false;
        try
        {
            LanRecoveryPayload fresh = _capture?.Invoke() ?? throw new InvalidOperationException("LAN 전투 자료가 없습니다");
            CheckContinuity(before, fresh);
            if (fresh.Faulted.Count == before.Faulted.Count) return true;
            using FileStream disk = LanRecoveryStore.Lock(_store.NativeFile);
            LanRecoveryStore.Record current = LanRecoveryStore.ReadRecord(_store.NativeFile);
            byte[] native = LanRecoveryStore.ReadBytes(_store.NativeFile, 976);
            if (LanRecoveryStore.HasArtifacts(_store.NativeFile) || !current.Nonce.AsSpan().SequenceEqual(last.Record.Nonce) || !SHA256.HashData(native).AsSpan().SequenceEqual(current.NativeHash)) throw new IOException("다른 저장으로 바뀌었습니다");
            var pending = LanRecoveryStore.Record.Pending();
            LanRecoveryStore.WriteRecord(_store.NativeFile, pending);
            var record = current with { Nonce = pending.Nonce, Capsule = fresh.Capsule };
            LanRecoveryStore.WriteRecord(_store.NativeFile, record);
            _last = (record, fresh);
            _store.Succeed();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            _store.Fail("모드 오류를 복구 기록에 적지 못했습니다: " + error.Message);
            return false;
        }
    }
    /// <summary>같은 전투에서는 오류로 꺼진 모드가 늘어나는 것만 허용한다.</summary>
    private static void CheckContinuity(LanRecoveryPayload? before, LanRecoveryPayload? after)
    {
        if (before is null && after is null) return;
        if (before is null || after is null || !before.Identity.AsSpan().SequenceEqual(after.Identity) || before.Faulted.Any(id => !after.Faulted.Contains(id))) throw new InvalidOperationException("같은 전투에서 LAN 구성이 바뀌었습니다");
    }
    /// <summary>잠금과 이번 저장의 자료를 놓는다.</summary>
    private void Release() { _pending = null; _disk?.Dispose(); _disk = null; }
}
