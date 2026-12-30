// 한 미션 동안 켜진 모드들을 실행하고, 사건을 보내는 순서와 명령을 넣는 때를 정한다.
namespace Netstorm.Client.Host.Modding;

/// <summary>실행기가 게임에서 빌리는 장치다. 모드에는 드러내지 않는다.</summary>
public sealed class ModSessionHost
{
    /// <summary>지금의 조회 사본이다.</summary>
    public required Func<ModJson> Snapshot { get; init; }
    /// <summary>미션이 시작될 때의 난수 값 사본이다. 게임 난수를 소비하지 않아야 한다.</summary>
    public required Func<uint> SessionSeed { get; init; }
    /// <summary>입력 단계가 시작될 때 커서 위치를 준비한다.</summary>
    public required Action BeginInput { get; init; }
    /// <summary>출력·사건 번호·미션 번호를 받아 큐에 넣고 결과 목록을 돌려준다.</summary>
    public required Func<ModJson, long, string, ModJson> Commit { get; init; }
    /// <summary>스크립트가 도는 동안 게임 시계를 멈춘다.</summary>
    public required Action HoldClock { get; init; }
    /// <summary>멈춘 시계를 한 번 푼다.</summary>
    public required Action ReleaseClock { get; init; }
    /// <summary>오류로 꺼진 모드의 id·실행한 패키지 원문·설명을 받는다.</summary>
    public Action<string, string, string>? Fault { get; init; }
}

/// <summary>
/// 모드의 미션 수명이다. 매 프레임 원래 입력 처리 직전에 <see cref="BeforeInput"/>, 그리기까지 끝난 뒤 <see cref="AfterFrame"/>을 부르고
/// 미션이 끝나면 <see cref="End"/>를 부른다. 사건 순서는 시작 → 직전 명령의 결과 → tick → 종료이고, 같은 종류 안에서는 모드 id 순서다.
/// </summary>
/// <remarks>2026-12-25 MOD-4a·4b(2.455)에서 cpppj <c>client/ModSessionRunner</c>를 옮겼다. 게임 스레드에서만 쓴다.</remarks>
public sealed class ModSessionRunner : IDisposable
{
    /// <summary>미션에서 도는 모드 하나다.</summary>
    /// <param name="id">모드 id다.</param><param name="package">실행한 패키지 원문이다.</param>
    private sealed class Item(string id, string package)
    {
        /// <summary>모드 id다.</summary>
        public string Id { get; } = id;
        /// <summary>실행한 원문이다. 그 사이 다른 판으로 바꿨어도 오류는 이 원문에 붙는다.</summary>
        public string Package { get; } = package;
        /// <summary>이 모드의 엔진이다. 꺼지면 null이다.</summary>
        public ModRuntime? Runtime { get; set; }
        /// <summary>이 모드가 받은 마지막 사건 번호다.</summary>
        public long Sequence { get; set; }
        /// <summary>다음 사건으로 알려 줄 명령 결과다.</summary>
        public ModJson Results { get; set; } = ModJson.Array();
        /// <summary>오류로 꺼졌는지다.</summary>
        public bool Disabled { get; set; }
    }

    /// <summary>게임 장치다. 반납하면 null이다.</summary>
    private ModSessionHost? _host;
    /// <summary>검사 실행이라 모드를 아예 돌리지 않는지다.</summary>
    private readonly bool _forcedOff;
    /// <summary>다음 미션에 쓸 모드다.</summary>
    private ModPackageResult[] _nextPackages = [];
    /// <summary>다음 미션에 쓸 신뢰 원문이다.</summary>
    private ModTrustedSources? _nextSources;
    /// <summary>특정 미션 하나에만 쓸 모드다. LAN처럼 참가자끼리 미리 맞춘 경우에 쓴다.</summary>
    private (string Id, ModPackageResult[] Packages, ModTrustedSources? Sources)? _sessionSettings;
    /// <summary>현재 미션에서 모드를 호출할 때마다 쓰는 마지막 조회 사본이다.</summary>
    private ModJson _snapshot = new();
    /// <summary>다음 tick의 게임 시각이다.</summary>
    private double _nextTick;
    /// <summary>현재 미션의 모드다. id 순서다.</summary>
    private readonly List<Item> _items = [];
    /// <summary>다음 입력 단계를 기다리는 출력이다.</summary>
    private List<(Item Item, ModJson Output)> _staged = [];

    /// <summary>장치를 받는다. 모드는 아직 실행하지 않는다.</summary>
    /// <param name="host">게임 장치다.</param><param name="forcedOff">검사 실행이라 끌지다.</param>
    public ModSessionRunner(ModSessionHost host, bool forcedOff = false)
    {
        ArgumentNullException.ThrowIfNull(host);
        _host = host; _forcedOff = forcedOff;
    }

    /// <summary>현재 미션 번호다. 없으면 빈 문자열이다.</summary>
    public string SessionId { get; private set; } = "";
    /// <summary>살아 있는 모드 수다.</summary>
    public int ActiveCount => _items.Count(item => item is { Disabled: false, Runtime: not null });
    /// <summary>마지막 조회 사본의 사본이다. 게임을 다시 읽지 않는다.</summary>
    public ModJson SnapshotCopy() => _snapshot.Clone();

    /// <summary>검증된 패키지인지, id가 겹치지 않는지 확인하고 id 순서로 늘어놓는다.</summary>
    /// <param name="packages">받은 패키지다.</param>
    private static ModPackageResult[] Prepare(IReadOnlyList<ModPackageResult> packages)
    {
        if (packages.Count > ModContract.MaxInstalledMods) throw new ArgumentException("설치 모드 수 한도 초과", nameof(packages));
        // 검증한 뒤 내용이 바뀐 패키지는 받지 않는다.
        foreach (ModPackageResult package in packages)
            if (!package.Succeeded || ModJson.Parse(package.Normalized) is not { } normalized || normalized.Dump() != package.Package.Dump()) throw new ArgumentException("검증되지 않았거나 변경된 모드 설정", nameof(packages));
        ModPackageResult[] sorted = [.. packages.OrderBy(package => package.Id, StringComparer.Ordinal)];
        // 정렬했으므로 이웃만 보면 된다.
        for (int index = 1; index < sorted.Length; index++) if (sorted[index - 1].Id == sorted[index].Id) throw new ArgumentException("중복 모드 id", nameof(packages));
        return sorted;
    }

    /// <summary>다음 미션부터 쓸 모드를 정한다. 진행 중인 미션은 그대로 둔다.</summary>
    /// <param name="packages">검증한 패키지다.</param><param name="sources">신뢰 원문이다. 패키지가 없으면 null이어도 된다.</param>
    public void SetNextPackages(IReadOnlyList<ModPackageResult> packages, ModTrustedSources? sources)
    {
        ObjectDisposedException.ThrowIf(_host is null, this);
        _nextPackages = Prepare(packages); _nextSources = sources;
    }
    /// <summary>번호가 <paramref name="sessionId"/>인 미션에만 쓸 모드를 정한다. <see cref="SetNextPackages"/>의 설정은 바뀌지 않는다.</summary>
    /// <param name="sessionId">곧 시작할 미션 번호다.</param><param name="packages">검증한 패키지다. 비어 있으면 모드 없이 시작한다.</param><param name="sources">신뢰 원문이다.</param>
    public void SetSessionPackages(string sessionId, IReadOnlyList<ModPackageResult> packages, ModTrustedSources? sources)
    {
        ObjectDisposedException.ThrowIf(_host is null, this);
        ArgumentException.ThrowIfNullOrEmpty(sessionId);
        _sessionSettings = (sessionId, Prepare(packages), sources);
    }

    /// <summary>게임 시계를 멈추고 <paramref name="body"/>를 실행한다. 예외가 나도 푼다.</summary>
    /// <param name="body">모드를 부르는 일이다.</param>
    private void WhileHeld(Action body)
    {
        ModSessionHost host = _host!;
        host.HoldClock();
        try { body(); } finally { host.ReleaseClock(); }
    }
    /// <summary>모드 하나를 끄고 알린다. 다른 모드는 계속 돈다.</summary>
    /// <param name="item">끌 모드다.</param><param name="message">원인이다.</param>
    private void Fault(Item item, string message)
    {
        item.Disabled = true; item.Runtime?.Dispose(); item.Runtime = null; item.Results = ModJson.Array();
        string detail = $"event={item.Sequence}: {message}";
        ErrorLog.Record(LogLevel.Error, "mod " + item.Id, detail);
        if (_closing || _host?.Fault is not { } fault) return;
        try { fault(item.Id, item.Package, detail); }
        catch (Exception error) { ErrorLog.Record(LogLevel.Error, "mod storage " + item.Id, error.Message); }
    }
    /// <summary>반납을 시작했는지다. 이 뒤의 오류는 저장하지 않는다.</summary>
    private bool _closing;
    /// <summary>등록·사건의 출력을 확인하고 명령이 있으면 다음 입력 단계로 미룬다.</summary>
    /// <param name="item">모드다.</param><param name="result">실행 결과다.</param><param name="ending">미션이 끝나는 중이라 명령을 버릴지다.</param>
    private void Accept(Item item, ModExecution result, bool ending = false)
    {
        if (!result.Succeeded) { Fault(item, result.Code + ": " + result.Message); return; }
        try
        {
            ModJson output = ModInputBoundary.ValidateOutput(result.Output, item.Sequence, SessionId);
            if (!ending && output["commands"].Items.Count != 0) _staged.Add((item, output));
        }
        catch (ModBoundaryException error) { Fault(item, error.Message); }
    }
    /// <summary>살아 있는 모드에 사건 하나를 보낸다.</summary>
    /// <param name="item">모드다.</param><param name="name">사건 이름이다.</param><param name="key">덧붙일 필드 이름이다.</param><param name="value">덧붙일 값이다.</param>
    private void Dispatch(Item item, string name, string? key = null, ModJson? value = null)
    {
        if (item.Disabled || item.Runtime is not { } runtime) return;
        ModJson gameEvent = ModJson.Object().Set("name", name).Set("sequence", ++item.Sequence).Set("sessionId", SessionId), state = _snapshot["state"];
        if (name != "commandResult") gameEvent.Set("gameSeconds", state["gameSeconds"]);
        if (name is "sessionStart" or "sessionEnd") gameEvent.Set("mission", state["mission"]);
        if (key is not null) gameEvent.Set(key, value!);
        Accept(item, runtime.Dispatch(gameEvent, _snapshot), name == "sessionEnd");
    }

    /// <summary>프레임이 끝난 뒤 한 번 부른다. 미션이 바뀌었으면 시작 사건을, 아니면 결과와 tick을 보낸다.</summary>
    public void AfterFrame()
    {
        if (_host is not { } host || _forcedOff) return;
        ModJson snapshot = ModInputBoundary.ValidateSnapshot(host.Snapshot());
        string id = snapshot["state"]["sessionId"].AsString();
        double seconds = snapshot["state"]["gameSeconds"].AsDouble();
        if (id != SessionId)
        {
            End("replace");
            if (id.Length == 0) return;
            SessionId = id; _snapshot = snapshot; _nextTick = seconds + ModContract.TickGameSeconds;
            (ModPackageResult[] packages, ModTrustedSources? sources) = _sessionSettings is { } settings && settings.Id == id ? (settings.Packages, settings.Sources) : (_nextPackages, _nextSources);
            _sessionSettings = null; // 맞지 않은 고정 설정도 다음 미션으로 넘기지 않는다.
            if (packages.Length == 0) return;
            uint seed = host.SessionSeed();
            WhileHeld(() =>
            {
                // 모든 모드의 등록을 마친 뒤에 시작 사건을 보낸다.
                foreach (ModPackageResult package in packages)
                {
                    var item = new Item(package.Id, package.Normalized);
                    _items.Add(item);
                    try { item.Runtime = ModRuntime.FromPackage(package, seed, sources ?? throw new InvalidOperationException("모드 신뢰 원문 없음")); Accept(item, item.Runtime.Register()); }
                    catch (Exception error) when (error is InvalidOperationException or ArgumentException) { Fault(item, error.Message); }
                }
                foreach (Item item in _items) Dispatch(item, "sessionStart"); // 모두 같은 사본을 받는다.
            });
            return;
        }
        if (SessionId.Length == 0) return;
        _snapshot = snapshot;
        bool tick = seconds >= _nextTick, results = _items.Exists(item => !item.Disabled && item.Results.Items.Count != 0);
        if (!tick && !results || ActiveCount == 0) return;
        if (tick) _nextTick = seconds + ModContract.TickGameSeconds; // 시각이 크게 뛰어도 tick은 한 번이다.
        WhileHeld(() =>
        {
            // 결과를 받은 모드가 낸 새 명령은 다음 입력 단계까지 기다린다.
            foreach (Item item in _items)
            {
                if (item.Disabled || item.Results.Items.Count == 0) continue;
                ModJson pending = item.Results; item.Results = ModJson.Array();
                Dispatch(item, "commandResult", "results", pending);
            }
            if (tick) foreach (Item item in _items) Dispatch(item, "tick"); // 결과를 모두 알린 뒤에 보낸다.
        });
    }

    /// <summary>원래 입력 처리가 큐를 읽기 직전에 한 번 부른다. 미뤄 둔 명령을 낸 순서대로 넣는다.</summary>
    public void BeforeInput()
    {
        if (_host is not { } host || _forcedOff || SessionId.Length == 0 || _staged.Count == 0) return;
        List<(Item Item, ModJson Output)> staged = _staged;
        _staged = [];
        host.BeginInput();
        // 꺼진 모드의 명령은 버린다.
        foreach ((Item item, ModJson output) in staged)
        {
            if (item.Disabled) continue;
            try
            {
                ModJson results = host.Commit(output, output["eventSequence"].AsInt(), SessionId);
                if (!results.IsArray || item.Results.Items.Count + results.Items.Count > ModContract.MaxCommandResultsPerEvent) throw new ModBoundaryException("모드 명령 결과 개수 오류");
                foreach (ModJson result in results.Items) item.Results.Push(result); // 요청한 순서를 지킨다.
            }
            catch (ModBoundaryException error) { Fault(item, error.Message); }
        }
    }

    /// <summary>미션을 끝낸다. 마지막 조회 사본으로 종료 사건을 보내고 엔진을 반납한다. 미션이 없으면 아무 일도 하지 않는다.</summary>
    /// <param name="reason"><c>leave</c>(나가기)·<c>restart</c>(다시 하기)·<c>replace</c>(다른 미션)·<c>destroy</c>(게임 종료) 중 하나다.</param>
    public void End(string reason = "leave")
    {
        if (SessionId.Length == 0) return;
        if (reason is not ("leave" or "restart" or "replace" or "destroy")) throw new ArgumentException("모드 Session 종료 사유 오류", nameof(reason));
        _staged.Clear();
        // 등록만 하고 시작 사건을 받지 못한 모드에는 종료를 알리지 않는다.
        // 시작 사건을 받은 모드에만 종료 사건을 보낸다.
        if (ActiveCount != 0) WhileHeld(() => { foreach (Item item in _items) if (item.Sequence != 0) Dispatch(item, "sessionEnd", "reason", reason); });
        foreach (Item item in _items) item.Runtime?.Dispose(); // 시작하지 못한 엔진까지 모두 반납한다.
        _items.Clear(); SessionId = ""; _snapshot = new(); _nextTick = 0;
    }

    /// <summary>미션을 끝내고 게임 장치를 놓는다. 여러 번 불러도 된다.</summary>
    public void Dispose()
    {
        if (_closing) return;
        _closing = true;
        End("destroy");
        _nextPackages = []; _nextSources = null; _sessionSettings = null; _host = null;
    }
}
