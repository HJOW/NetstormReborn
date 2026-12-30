// 저장한 모드 설정을 다음 미션에 넘기고, 실행 오류를 저장하고, 관리 화면의 요청을 처리한다.
using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModManager 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>
/// 모드 저장소와 실행기를 잇는다. 사용 순서: 생성 → 게임을 켤 때 <see cref="Initialize"/> → 화면 요청마다 <see cref="Handle"/>, 오류가 나면 <see cref="Fault"/> → <see cref="Dispose"/>.
/// 여기서 바꾼 설정은 다음 미션부터 적용된다.
/// </summary>
/// <remarks>2026-12-25 MOD-5a1(2.455)에서 cpppj <c>client/ClientModManager</c>의 저장 부분을, MOD-5a2(2.456)에서 관리 화면을 옮겼다.</remarks>
public sealed class ModManager : IDisposable
{
    /// <summary>설치 목록이다.</summary>
    private readonly ModStore _store;
    /// <summary>가져온 파일을 검사하는 검증기다.</summary>
    private readonly ModPackageValidator _validator;
    /// <summary>배포에서 읽은 신뢰 원문이다.</summary>
    private readonly ModTrustedSources _sources;
    /// <summary>켜진 모드를 다음 미션에 넘기는 장치다. 반납하면 null이다.</summary>
    private Action<IReadOnlyList<ModPackageResult>, ModTrustedSources>? _configure;
    /// <summary>가져올 파일을 고르는 장치다. 취소하면 null을 돌려준다.</summary>
    private Func<string?>? _picker;
    /// <summary>교체 확인을 기다리는 새 패키지와, 그때 설치되어 있던 원문이다.</summary>
    private (ModPackageResult Package, string Expected)? _pending;
    /// <summary>처음 읽기를 시도했는지다.</summary>
    private bool _initialized;

    /// <summary>파일을 읽지 않고 장치만 잇는다.</summary>
    /// <param name="user">사용자 데이터 루트다.</param><param name="sources">신뢰 원문이다.</param><param name="configure">켜진 모드와 신뢰 원문을 받는 장치다.</param><param name="picker">가져올 파일을 고르는 장치다.</param>
    public ModManager(UserDataRoot user, ModTrustedSources sources, Action<IReadOnlyList<ModPackageResult>, ModTrustedSources> configure, Func<string?>? picker = null)
    {
        _validator = new ModPackageValidator(sources); _store = new ModStore(user, _validator); _sources = sources; _configure = configure; _picker = picker;
    }
    /// <summary>파일 문제로 실패한 마지막 작업의 이유다. 없으면 빈 문자열이다.</summary>
    public string LastError { get; private set; } = "";
    /// <summary>설치 목록이다.</summary>
    public ModStore Store => _store;

    /// <summary>켜진 모드를 다음 미션에 넘긴다.</summary>
    private void Synchronize() => _configure?.Invoke(_store.EnabledPackages(), _sources);
    /// <summary>목록을 처음 한 번 읽는다. 손상되었으면 모드 없이 계속하고 이유를 남긴다.</summary>
    public void Initialize()
    {
        if (_initialized || _configure is null) return;
        _initialized = true;
        try { _store.Load(); Synchronize(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { Failed("Mod management load", error); _configure([], _sources); }
    }
    /// <summary>LAN 대기실을 열 때 목록을 다시 읽어 켜진 모드를 고정한다. 읽지 못하면 예외를 그대로 던져 대기실을 열지 않는다.</summary>
    /// <remarks>2026-12-25 MOD-5b2(2.457)에서 cpppj <c>FreezeForLan</c>을 옮겼다.</remarks>
    public ModLanSnapshot FreezeForLan()
    {
        ObjectDisposedException.ThrowIf(_configure is null, this);
        _store.Load();
        ModLanSnapshot snapshot = ModLanSnapshot.Freeze(_store.EnabledPackages(), _sources);
        _initialized = true;
        Synchronize();
        return snapshot;
    }
    /// <summary>실행 중 오류가 난 모드를 끈다. 그 사이 다른 판으로 바꾼 모드는 그대로 둔다.</summary>
    /// <param name="id">모드 id다.</param><param name="package">오류를 낸 원문이다.</param><param name="error">오류다.</param>
    public void Fault(string id, string package, string error)
    {
        if (_configure is null) return;
        try { if (_store.DisableIfPackage(id, package, error)) Synchronize(); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { Failed("Mod fault persistence", exception); }
    }
    /// <summary>실패 이유를 화면용으로 두고 로그에 남긴다.</summary>
    /// <param name="context">하던 일이다.</param><param name="error">오류다.</param>
    private void Failed(string context, Exception error) { LastError = error.Message; ErrorLog.RecordException(context, error); }
    /// <summary>저장을 끊는다. 늦게 온 오류는 버린다.</summary>
    public void Dispose() { _configure = null; _picker = null; _pending = null; _store.Dispose(); }

    /// <summary>교체 확인을 취소한다. 관리 화면이 아닌 다른 창을 열거나 닫을 때 부른다.</summary>
    public void CancelPending() => _pending = null;

    /// <summary>Tell 대상을 동작과 id로 나눈다. 형식이나 id가 잘못되면 예외다.</summary>
    /// <param name="target"><c>Patch1101.Mods</c> 또는 <c>Patch1101.Mods(동작,id)</c>다.</param>
    private static (string Action, string Id) Request(string target)
    {
        if (target == ModManagementPage.Target) return ("list", "");
        if (!ModManagementPage.IsTarget(target) || target[^1] != ')') throw new ModStoreException("Invalid mod management request");
        string[] parts = target[(ModManagementPage.Target.Length + 1)..^1].Split(',', 2);
        string id = parts.Length == 2 ? parts[1] : "";
        if (id.Length != 0 && !ModFiles.IdAllowed(id)) throw new ModStoreException("Invalid mod ID");
        return (parts[0], id);
    }

    /// <summary>요청을 처리하고 이어서 보일 화면을 정한다.</summary>
    /// <param name="action">요청한 동작이다.</param><param name="id">대상 모드다. 가져오면 그 파일의 id로 바뀐다.</param>
    /// <returns>보일 화면이다. list·detail·remove·replace 중 하나다.</returns>
    private string Run(string action, ref string id)
    {
        switch (action)
        {
            case "refresh": _pending = null; _store.Load(); break;
            case "list" or "cancel": _pending = null; return "list";
            case "detail" or "remove": return action;
            case "import":
                _pending = null;
                if (_picker?.Invoke() is not { } path || _configure is null) return "list"; // 취소했거나 고르는 동안 게임이 끝났다.
                ModPackageResult package = ModFiles.ReadPackageFile(path, _validator);
                if (!package.Succeeded) throw new ModStoreException(package.Code + ": " + package.Message);
                id = package.Id;
                if (Find(id) is { } installed) { _pending = (package, installed.Package.Normalized); return "replace"; }
                _store.Install(package.Normalized);
                break;
            case "replaceConfirm":
                if (_pending is not { } pending || pending.Package.Id != id) throw new ModStoreException("Mod replacement confirmation expired");
                _store.Install(pending.Package.Normalized, pending.Expected); _pending = null;
                break;
            case "enable" or "disable": _store.SetEnabled(id, action == "enable"); break;
            case "removeConfirm": _store.Remove(id); break;
            default: throw new ModStoreException("Invalid mod management action");
        }
        Synchronize(); LastError = "";
        return action is "refresh" or "removeConfirm" ? "list" : "detail";
    }
    /// <summary>설치한 모드를 찾는다. 없으면 null이다.</summary>
    /// <param name="id">모드 id다.</param>
    private ModStoreEntry? Find(string id) => _store.List().FirstOrDefault(entry => entry.Package.Id == id);

    /// <summary>관리 화면의 요청 하나를 처리하고 새 본문을 만든다. 실패하면 목록 화면에 이유를 보인다.</summary>
    /// <param name="target">Tell 대상이다.</param><param name="language">원본 언어 번호다.</param>
    /// <returns>창 본문이다. 이미 반납했으면 빈 문자열이다.</returns>
    public string Handle(string target, uint language)
    {
        if (_configure is null) return "";
        Initialize();
        string page = "list", id = "";
        try { (string action, id) = Request(target); page = Run(action, ref id); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException) { Failed("Mod management action", error); }
        return _configure is null ? "" : Body(page, id, ModManagementPage.Words(language));
    }

    /// <summary>화면 본문을 만든다. 모드가 정한 글자는 모두 <see cref="ModManagementPage.Literal"/>을 거친다.</summary>
    /// <param name="page">보일 화면이다.</param><param name="id">대상 모드다.</param><param name="words">문구다.</param>
    private string Body(string page, string id, ModManagementWords words)
    {
        var body = new StringBuilder($"<h2>{words.Title}</h2>\n<p>{ModManagementPage.Literal(words.Next)}<br>\n");
        if (LastError.Length != 0) body.Append($"<p>{words.Error}: {ModManagementPage.Literal(LastError, 320)}<br>\n");
        ModStoreEntry? found = Find(id);
        ModPackageResult? shown = page == "replace" ? _pending?.Package : page is "detail" or "remove" ? found?.Package : null;
        if (shown is null) AppendList(body, words);
        else
        {
            ModJson manifest = shown.Package["manifest"];
            body.Append($"<p>{ModManagementPage.Literal(manifest["name"].AsString(), 70)}<br>ID: {id}<br>{words.Version}: {ModManagementPage.Literal(manifest["version"].AsString(), 48)}<br>\n");
            if (manifest["author"].IsString) body.Append($"{words.Author}: {ModManagementPage.Literal(manifest["author"].AsString(), 70)}<br>\n");
            if (manifest["description"].IsString) body.Append($"{words.Description}: {ModManagementPage.Literal(manifest["description"].AsString())}<br>\n");
            if (page == "replace") body.Append($"<p>{ModManagementPage.Literal(words.ReplaceQuestion)}\n").Append(ModManagementPage.Button(words.Replace, "replaceConfirm", id)).Append(ModManagementPage.Button(words.Cancel, "cancel"));
            else if (page == "remove") body.Append($"<p>{ModManagementPage.Literal(words.RemoveQuestion)}\n").Append(ModManagementPage.Button(words.Remove, "removeConfirm", id)).Append(ModManagementPage.Button(words.Cancel, "detail", id));
            else
            {
                body.Append($"<p>{(found!.Enabled ? words.On : words.Off)}<br>\n");
                if (found.LastError is { } error) body.Append($"{words.Error}: {ModManagementPage.Literal(error, 260)}<br>\n");
                body.Append(ModManagementPage.Button(found.Enabled ? words.Disable : words.Enable, found.Enabled ? "disable" : "enable", id)).Append(ModManagementPage.Button(words.Remove, "remove", id)).Append(ModManagementPage.Button(words.Back, "list"));
            }
        }
        return body.Append(ModManagementPage.CloseButton(words)).ToString();
    }
    /// <summary>설치 목록과 가져오기·새로 고침 단추를 붙인다.</summary>
    private void AppendList(StringBuilder body, ModManagementWords words)
    {
        IReadOnlyList<ModStoreEntry> entries = _store.List();
        if (entries.Count == 0) body.Append($"<p>{words.Empty}\n");
        // 행에는 검증한 id만 쓴다. 모드가 정한 이름은 상세 화면에서만 보인다.
        foreach (ModStoreEntry entry in entries) body.Append($"$Menu={entry.Package.Id} ({(entry.Enabled ? words.On : words.Off)}),Tell,{ModManagementPage.Target}(detail,{entry.Package.Id})\n");
        body.Append(ModManagementPage.Button(words.Import, "import")).Append(ModManagementPage.Button(words.Refresh, "refresh"));
    }
}
