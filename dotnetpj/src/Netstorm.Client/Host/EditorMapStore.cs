using Netstorm.Core.Original;

// 편집기의 맵을 nsmap으로 읽고 저장하는 저장소다. 기존 편집 코드가 쓰는 .fort 경로를 그대로 받아 실제 파일만 바꾼다.
// 근거: cpppj client/EditorMapStore.cpp.
namespace Netstorm.Client.Host;

/// <summary>이름 하나의 맵을 열어 두고 저장을 맡는다. 목록 조회와 미션 읽기는 맵을 열지 않아도 쓸 수 있다.</summary>
/// <remarks>
/// 사용법: <see cref="Open"/> → 편집 코드의 지도 저장(<see cref="EditorFiles.Overlay"/>가 이리로 넘긴다) → <see cref="FinishOpening"/> → <see cref="Save"/>다.
/// 실제 쓰기는 모두 사용자 맵 폴더의 원자적 저장을 거친다. 2026-12-31 2.518에서 추가했다.
/// </remarks>
public sealed class EditorMapStore
{
    /// <summary>새 포맷의 확장자다.</summary>
    private const string Extension = ".nsmap";

    /// <summary>실제 파일과 이관 장부다.</summary>
    private readonly EditorCatalogWorkspace _workspace;
    /// <summary>경로 설정을 읽는다.</summary>
    private readonly ConfigInterface _config;
    /// <summary>열어 둔 맵이다. 없으면 null이다.</summary>
    private Session? _session;

    /// <summary>열어 둔 맵 하나의 상태다.</summary>
    private sealed record Session
    {
        /// <summary>맵 이름, 비교용 <c>.fort</c> 경로, nsmap 설정 경로다.</summary>
        public required string Name, Key, Target;
        /// <summary>마지막으로 저장했거나 처음 읽은 문서다.</summary>
        public required NsmapDocument Document;
        /// <summary>기존 맵을 합치지 못한 구역이다. 한 번 알리면 비운다.</summary>
        public IReadOnlyList<NsmapMergeIssue> Issues = [];
        /// <summary>마지막으로 본 nsmap 파일 바이트다. 다른 프로그램이 바꿨는지 볼 때 쓴다.</summary>
        public byte[]? Disk;
        /// <summary>편집 코드가 마지막으로 저장하려던 지도와, 연 직후의 지도다.</summary>
        public byte[] Latest = [], Baseline = [];
        /// <summary>새로 만든 맵인지, 여는 중인지, 다른 이름으로 저장하는 중인지다.</summary>
        public bool Fresh, Opening = true, Renaming;
        /// <summary>다른 이름으로 저장하는 동안의 원래 <c>.fort</c> 경로다.</summary>
        public string Previous = "";
        /// <summary>지도 저장 요청 안에서 생긴 오류다.</summary>
        public Exception? Failure;
    }

    /// <summary>작업 공간과 설정을 빌리고 그 파일 장치에 연결한다. 생성만으로 파일을 읽지 않는다.</summary>
    /// <param name="workspace">사용자 맵 폴더와 이관 장부다. 저장소보다 오래 살아야 한다.</param>
    /// <param name="config">경로 설정이다.</param>
    public EditorMapStore(EditorCatalogWorkspace workspace, ConfigInterface config)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        workspace.Files.Overlay = new EditorMapOverlay
        {
            Read = path => Mine(path) && _session!.Disk is not null ? (byte[])_session.Document.Fort.Clone() : null,
            Target = path => Mine(path) && _session!.Disk is not null ? _workspace.Resolve(_session.Target) : null,
            Write = Write,
            Remove = Keeps,
        };
    }

    /// <summary>지금 편집 화면이면 참이다. Test Battle 중에는 거짓이며 그동안의 지도 저장 요청은 무시한다.</summary>
    public Func<bool> Editing { get; set; } = () => true;
    /// <summary>기존 맵을 처음 저장할 때 합치지 못한 구역이 있으면 한 번 부른다.</summary>
    public Action<IReadOnlyList<NsmapMergeIssue>>? Merged { get; set; }
    /// <summary>새 파일이 생겨 맵 목록을 다시 만들어야 할 때 부른다.</summary>
    public Action? Changed { get; set; }
    /// <summary>읽기 실패 이유를 진단 기록에 남긴다.</summary>
    public Action<string>? Log { get; set; }

    /// <summary>경로의 마지막 확장자를 바꾼다. 폴더 이름의 점은 건드리지 않는다.</summary>
    private static string WithExtension(string path, string extension)
    {
        int slash = path.LastIndexOfAny(['\\', '/']), dot = path.LastIndexOf('.');
        return (dot > slash ? path[..dot] : path) + extension;
    }

    /// <summary>경로의 소문자 확장자다. 점은 빼고, 없으면 비어 있다.</summary>
    private static string ExtensionOf(string path)
    {
        int slash = path.LastIndexOfAny(['\\', '/']), dot = path.LastIndexOf('.');
        return dot > slash ? path[(dot + 1)..].ToLowerInvariant() : "";
    }

    /// <summary>열거한 경로의 맵 이름을 비교할 글자다. 원본 목록처럼 첫 점 앞까지이며 Windows의 폴더 순서처럼 영문을 대문자로 본다.</summary>
    private static string Order(string path)
    {
        string leaf = path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
        int dot = leaf.IndexOf('.', StringComparison.Ordinal);
        return (dot < 0 ? leaf : leaf[..dot]).ToUpperInvariant();
    }

    /// <summary><c>.fort</c>를 이름이 있는 구역으로 나눈다. 잘못된 뒤쪽은 버린다.</summary>
    private static List<byte[]> Sections(byte[] fort)
    {
        var result = new List<byte[]>();
        // 구역 길이를 따라간다.
        for (int at = 2; at + 2 <= fort.Length && result.Count < NsmapDocument.FortSections;)
        {
            int length = fort[at] | fort[at + 1] << 8;
            if (length < 2 || at + length > fort.Length) break;
            result.Add(fort[(at + 2)..(at + length)]);
            at += length;
        }

        return result;
    }

    /// <summary>nsmap을 읽고, 게임이 읽을 이름 있는 구역이 모두 있는지도 본다. 모자라면 손상된 지도다.</summary>
    private static NsmapDocument DecodeMap(byte[] bytes)
    {
        NsmapDocument document = NsmapDocument.Decode(bytes);
        return Sections(document.Fort).Count < NsmapDocument.FortSections ? throw new NsmapException("badMap", "지도의 구역이 모자랍니다") : document;
    }

    /// <summary>사용자가 고치는 내용이 달라졌는지 본다. 저장할 때마다 바뀌는 자금 난수·상태·소유자 구역은 보지 않는다.</summary>
    private static bool MapChanged(byte[] left, byte[] right)
    {
        List<byte[]> first = Sections(left), second = Sections(right);
        // 지도·배지·영역·타입·기술·덱과 15번부터의 영역별 구역이다.
        return first.Count != second.Count || Enumerable.Range(0, first.Count).Any(index => index is 4 or 5 or 6 or 7 or 9 or 11 or >= 15 && !first[index].AsSpan().SequenceEqual(second[index]));
    }

    /// <summary>이름의 <c>.fort</c> 설정 경로다.</summary>
    private string FortPath(string name) => _config.PathSpec("fortSpec", name);
    /// <summary>이름의 nsmap 설정 경로다.</summary>
    private string TargetOf(string name) => WithExtension(FortPath(name), Extension);
    /// <summary>같은 파일인지 비교할 소문자 실제 경로다.</summary>
    private string KeyOf(string path) => _workspace.Resolve(path).ToLowerInvariant();
    /// <summary>열어 둔 맵의 <c>.fort</c> 경로인지 본다. 멀티플레이 요새는 여기에 맞지 않는다.</summary>
    private bool Mine(string path) => _session is { } session && ExtensionOf(path) == "fort" && KeyOf(path) == session.Key;
    /// <summary>편집 코드의 삭제 요청을 막아야 하는지 본다. 다른 이름으로 저장하는 동안에는 원래 맵도 지킨다.</summary>
    private bool Keeps(string path) => _session is { } session && ExtensionOf(path) == "fort" && KeyOf(path) is var key &&
        ((key == session.Key && (session.Disk is not null || session.Renaming)) || (session.Renaming && key == session.Previous));
    /// <summary>열어 둔 맵을 준다. 없으면 오류다.</summary>
    private Session Opened => _session ?? throw new InvalidOperationException("열어 둔 편집 맵이 없습니다");

    /// <summary>지금 게임 언어의 시나리오 확장자다. 여섯 언어가 아니면 english다.</summary>
    public string Language => ExtensionOf(_config.PathSpec("missionSpec", "x")) is var name && NsmapDocument.KnownLanguages.Contains(name) ? name : "english";

    /// <summary>Edit 목록에 쓸 경로다. 기존 목록의 순서를 지키고 nsmap만 있는 이름을 이름순 자리에 <c>.fort</c> 경로로 끼워 넣는다.</summary>
    /// <param name="fortPattern"><c>.fort</c> 목록 패턴이다.</param>
    /// <returns>같은 이름은 한 번만 들어 있는 경로다.</returns>
    public IReadOnlyList<string> Enumerate(string fortPattern)
    {
        List<string> result = [.. _workspace.Enumerate(fortPattern)];
        // 같은 이름의 기존 맵이 있으면 그 줄을 함께 쓴다.
        foreach (string path in _workspace.Enumerate(WithExtension(fortPattern, Extension)))
        {
            string name = Order(path);
            if (name.Length == 0 || result.Any(other => Order(other) == name)) continue;
            int at = result.FindIndex(other => string.CompareOrdinal(Order(other), name) > 0);
            result.Insert(at < 0 ? result.Count : at, WithExtension(path, ".fort"));
        }

        return result;
    }

    /// <summary>목록이 종류와 상태를 읽을 지도 바이트다. nsmap이 있으면 같은 이름의 기존 지도를 대신 읽지 않는다.</summary>
    /// <param name="fortPath"><c>.fort</c> 경로다.</param>
    /// <returns>손상된 nsmap은 손상 표시가 나는 빈 지도로 준다. 둘 다 없으면 null이다.</returns>
    public byte[]? ReadForList(string fortPath)
    {
        if (_workspace.Peek(WithExtension(fortPath, Extension)) is not byte[] bytes) return _workspace.Read(fortPath);
        try { return DecodeMap(bytes).Fort; }
        catch (NsmapException error) { Log?.Invoke(fortPath + ": " + error.Message); return NsmapDocument.DamagedFort(); }
    }

    /// <summary>이름의 nsmap 파일이 있는지다. 내용은 확인하지 않는다.</summary>
    /// <param name="name">맵 이름이다.</param>
    /// <returns>있으면 참이다.</returns>
    public bool HasMission(string name) => _workspace.Peek(TargetOf(name)) is not null;

    /// <summary>새 이름으로 쓸 수 없으면 참이다. nsmap이나 기존 <c>.fort</c>가 있는지 본다.</summary>
    /// <param name="name">맵 이름이다.</param>
    /// <returns>이미 있으면 참이다.</returns>
    public bool Taken(string name) => HasMission(name) || _workspace.Peek(FortPath(name)) is not null;

    /// <summary>nsmap이 있으면 열 수 있는지 확인한다. 없으면 아무 일도 하지 않는다.</summary>
    /// <param name="name">맵 이름이다.</param>
    /// <exception cref="NsmapException">열 수 없으면 던진다.</exception>
    public void Check(string name)
    {
        if (_workspace.Peek(TargetOf(name)) is not byte[] bytes) return;
        try { _ = DecodeMap(bytes); }
        catch (NsmapException error) { Log?.Invoke(name + Extension + ": " + error.Message); throw; }
    }

    /// <summary>새 맵과 대본이 없는 맵의 기본 시나리오다.</summary>
    private static Dictionary<string, string> DefaultScript(string name) => new(StringComparer.Ordinal) { ["english"] = NsmapDocument.NormalizeNewlines(ScenarioDocument.CreateDefault(name).Text) };

    /// <summary>기존 <c>.fort</c>와 언어별 파일을 읽어 합친다. 사용자 폴더를 먼저, 없으면 게임 폴더를 보며 복사하지 않는다.</summary>
    /// <returns><c>.fort</c>가 없으면 null이다.</returns>
    private NsmapConversion? Legacy(string name)
    {
        string path = FortPath(name);
        if (_workspace.Peek(path) is not byte[] fort) return null;
        var scripts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string language in NsmapDocument.KnownLanguages) if (_workspace.Peek(WithExtension(path, "." + language)) is byte[] bytes) scripts[language] = NsmapDocument.LegacyScript(bytes); // 있는 언어만 모은다.
        return NsmapDocument.Merge(fort, scripts.Count == 0 ? DefaultScript(name) : scripts, Language);
    }

    /// <summary>편집할 맵을 연다. 파일은 만들지 않는다. <see cref="FinishOpening"/> 전의 지도 저장 요청은 비교 기준으로만 쓴다.</summary>
    /// <param name="name">맵 이름이다. 같은 맵을 여는 중에 다시 부르면 그대로 둔다.</param>
    /// <exception cref="NsmapException">nsmap이 손상되면 던지고, 열어 둔 맵은 그대로 둔다.</exception>
    public void Open(string name)
    {
        string path = FortPath(name), key = KeyOf(path), target = WithExtension(path, Extension);
        if (_session is { Opening: true } opening && opening.Key == key) return;
        byte[]? disk = _workspace.Read(target); // 게임 폴더에 든 nsmap은 이때 사용자 폴더로 한 번 복사된다.
        if (disk is not null) { _session = new() { Name = name, Key = key, Target = target, Disk = disk, Document = DecodeMap(disk) }; return; }
        if (Legacy(name) is { } legacy) { _session = new() { Name = name, Key = key, Target = target, Document = legacy.Document, Issues = legacy.Issues }; return; }
        NsmapDocument document = NsmapDocument.Merge(NsmapDocument.DamagedFort(), DefaultScript(name)).Document;
        document.Fort = []; // 지도는 편집 코드가 새로 만들어 보낸다.
        _session = new() { Name = name, Key = key, Target = target, Document = document, Fresh = true };
    }

    /// <summary>편집 화면이 다 열렸음을 알린다. 새로 만든 맵이면 이때 처음 저장한다.</summary>
    public void FinishOpening()
    {
        if (_session is not { Opening: true } session) return;
        session.Opening = false;
        session.Baseline = session.Latest;
        if (session.Fresh) Persist();
    }

    /// <summary>편집을 끝낸다. 저장하지 않은 내용은 버린다.</summary>
    public void Close() => _session = null;
    /// <summary>열어 둔 맵이 있는지다.</summary>
    public bool Active => _session is not null;
    /// <summary>열어 둔 맵의 이름이다.</summary>
    public string Name => Opened.Name;
    /// <summary>열어 둔 맵이 nsmap 파일로 있는지다. 기존 맵을 아직 저장하지 않았으면 거짓이다.</summary>
    public bool Stored => _session?.Disk is not null;
    /// <summary>열어 둔 맵의 문서다. 기존 맵이면 변환한 결과다.</summary>
    public NsmapDocument Document => Opened.Document;

    /// <summary>편집 코드의 지도 저장 요청을 받는다. 편집 코드는 저장 실패를 처리하지 못하므로 오류를 적어 두고 <see cref="ThrowFailure"/>에서 던진다.</summary>
    /// <returns>처리했거나 무시했으면 참이다.</returns>
    private bool Write(string path, byte[] bytes)
    {
        if (_session is not { } session || ExtensionOf(path) != "fort") return false;
        string key = KeyOf(path);
        if (session.Renaming && key == session.Previous) return true; // 다른 이름으로 저장할 때 원래 맵은 바꾸지 않는다.
        if (key != session.Key) return false;
        if (!Editing()) return true; // Test Battle의 지도는 저장하지 않는다.
        session.Latest = bytes;
        if (session.Opening || session.Renaming || !MapChanged(session.Baseline, bytes)) return true;
        try { Persist(); }
        catch (Exception error) when (error is NsmapException or IOException or UnauthorizedAccessException) { session.Failure = error; }
        return true;
    }

    /// <summary>지도 저장 요청 안에서 생긴 오류가 있으면 여기서 던진다. 저장을 시킨 쪽이 끝난 뒤에 부른다.</summary>
    public void ThrowFailure()
    {
        if (_session?.Failure is not { } failure) return;
        _session.Failure = null;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failure);
    }

    /// <summary>검사하고 파일을 바꾼다. 오류가 있는 문서는 저장하지 않고, 여는 동안 다른 곳에서 바뀐 파일은 덮어쓰지 않는다.</summary>
    private void Persist()
    {
        Session session = Opened;
        NsmapDocument next = session.Document.Clone();
        if (session.Latest.Length != 0) next.Fort = session.Latest;
        NsmapDocument.CheckFort(next.Fort);
        if (next.Inspect().Find(item => item.Error) is { } problem) throw new NsmapException(problem.Code, problem.Language + "/" + problem.Where); // 첫 오류의 자리를 알린다.
        byte[] bytes = next.Encode();
        if (bytes.Length > NsmapDocument.MaximumBytes) throw new NsmapException("tooLarge", "파일이 4MB를 넘습니다");
        string file = _workspace.Resolve(session.Target);
        byte[]? actual = _workspace.Files.TryRead(file);
        if (actual is null != session.Disk is null || (actual is not null && !actual.AsSpan().SequenceEqual(session.Disk))) throw new NsmapException("changedOutside", "편집하는 동안 다른 곳에서 파일이 바뀌었습니다");
        if (actual is null || !bytes.AsSpan().SequenceEqual(actual)) _workspace.Files.WriteAtomic(file, bytes);
        IReadOnlyList<NsmapMergeIssue> issues = session.Issues;
        session.Document = next; session.Disk = bytes; session.Baseline = session.Latest; session.Fresh = false; session.Failure = null; session.Issues = [];
        if (actual is null) Changed?.Invoke();
        if (issues.Count != 0) Merged?.Invoke(issues);
    }

    /// <summary>지금 지도와 시나리오를 저장한다. 바뀐 것이 없어도 nsmap 파일이 없으면 만든다.</summary>
    public void Save() => Persist();

    /// <summary>시나리오와 문구를 바꾸고 지금 지도와 함께 저장한다. 저장하지 못하면 문서를 되돌려 화면의 보류 내용과 어긋나지 않게 한다.</summary>
    /// <param name="document">고친 문서다. 지도는 쓰지 않는다.</param>
    public void SaveScenario(NsmapDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Session session = Opened;
        NsmapDocument previous = session.Document;
        session.Document = document.Clone();
        session.Document.Fort = previous.Fort;
        try { Persist(); }
        catch { session.Document = previous; throw; }
    }

    /// <summary>새 이름으로 저장한다. 원래 파일은 그대로 둔다.</summary>
    /// <param name="name">새 이름이다.</param>
    /// <param name="scenario">함께 저장할 보류 문서다. 없으면 null이다.</param>
    /// <param name="rename">게임 안의 이름과 지도 상태를 바꾸는 기존 동작이다. 실패하면 원래 맵으로 되돌린다.</param>
    public void SaveAs(string name, NsmapDocument? scenario, Action rename)
    {
        ArgumentNullException.ThrowIfNull(rename);
        Session session = Opened;
        if (Taken(name)) throw new NsmapException("nameTaken", "같은 이름의 맵이 이미 있습니다");
        Session old = session with { };
        string path = FortPath(name);
        if (scenario is not null) { session.Document = scenario.Clone(); session.Document.Fort = old.Document.Fort; }
        // 이름을 바꾸는 동안 두 경로의 쓰기와 지우기를 모두 받아 둔다.
        session.Previous = session.Key; session.Name = name; session.Key = KeyOf(path); session.Target = WithExtension(path, Extension); session.Disk = null; session.Renaming = true;
        try { rename(); }
        catch { _session = old; throw; }
        session.Renaming = false;
        session.Previous = "";
        Persist(); // 새 파일을 쓰지 못하면 다음 저장에서 다시 시도한다.
    }

    /// <summary>미션이 쓸 파일 읽기다. 같은 이름의 nsmap이 있으면 지도와 대본을 그 파일에서 준다.</summary>
    /// <param name="fallback">nsmap이 없는 파일을 읽는 함수다.</param>
    /// <returns>이름마다 처음 찾은 결과를 끝까지 쓰는 읽기 함수다. 미션 도중 파일이 바뀌어도 지도와 대본이 섞이지 않는다.</returns>
    public Func<string, byte[]?> MissionReader(Func<string, byte[]?> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        var cache = new Dictionary<string, NsmapDocument?>(StringComparer.Ordinal);
        return path =>
        {
            string extension = ExtensionOf(path);
            if (extension != "fort" && !NsmapDocument.KnownLanguages.Contains(extension)) return fallback(path); // 그림·음악·설정은 nsmap과 관계없다.
            string key = WithExtension(path, "").ToLowerInvariant().Replace('\\', '/');
            if (!cache.TryGetValue(key, out NsmapDocument? found))
            {
                try { found = _workspace.Peek(WithExtension(path, Extension)) is byte[] bytes ? DecodeMap(bytes) : null; }
                catch (NsmapException error) { Log?.Invoke(path + ": " + error.Message); throw; } // 손상된 파일 대신 기존 맵을 쓰지 않는다.
                cache[key] = found;
            }

            return found is null ? fallback(path) : extension == "fort" ? (byte[])found.Fort.Clone() : found.ScriptBytes(extension);
        };
    }

    /// <summary>Test Battle용 읽기다. nsmap이 없는 이름은 사용자 맵 폴더의 기존 파일을 읽고, 없는 언어는 영어 대본으로 대신한다.</summary>
    /// <returns>미션 읽기 함수다.</returns>
    public Func<string, byte[]?> TestReader() => MissionReader(path => _workspace.Read(path) ?? (NsmapDocument.KnownLanguages.Contains(ExtensionOf(path)) ? _workspace.Read(WithExtension(path, ".english")) : null));
}
