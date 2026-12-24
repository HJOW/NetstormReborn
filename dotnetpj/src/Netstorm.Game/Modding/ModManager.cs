// 저장한 모드 설정을 다음 미션에 넘기고, 실행 오류를 저장한다.
namespace Netstorm.Client.Host.Modding;

/// <summary>
/// 모드 저장소와 실행기를 잇는다. 사용 순서: 생성 → 게임을 켤 때 <see cref="Initialize"/> → 오류가 나면 <see cref="Fault"/> → <see cref="Dispose"/>.
/// 여기서 바꾼 설정은 다음 미션부터 적용된다.
/// </summary>
/// <remarks>2026-12-25 MOD-5a1(2.455)에서 cpppj <c>client/ClientModManager</c>의 저장 부분을 옮겼다. 관리 화면은 MOD-5a2에서 잇는다.</remarks>
public sealed class ModManager : IDisposable
{
    /// <summary>설치 목록이다.</summary>
    private readonly ModStore _store;
    /// <summary>배포에서 읽은 신뢰 원문이다.</summary>
    private readonly ModTrustedSources _sources;
    /// <summary>켜진 모드를 다음 미션에 넘기는 장치다. 반납하면 null이다.</summary>
    private Action<IReadOnlyList<ModPackageResult>, ModTrustedSources>? _configure;
    /// <summary>처음 읽기를 시도했는지다.</summary>
    private bool _initialized;

    /// <summary>파일을 읽지 않고 장치만 잇는다.</summary>
    /// <param name="user">사용자 데이터 루트다.</param><param name="sources">신뢰 원문이다.</param><param name="configure">켜진 모드와 신뢰 원문을 받는 장치다.</param>
    public ModManager(UserDataRoot user, ModTrustedSources sources, Action<IReadOnlyList<ModPackageResult>, ModTrustedSources> configure)
    {
        _store = new ModStore(user, new ModPackageValidator(sources)); _sources = sources; _configure = configure;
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
    public void Dispose() { _configure = null; _store.Dispose(); }
}
