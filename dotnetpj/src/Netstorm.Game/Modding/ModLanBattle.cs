// LAN 전투 하나에 고정한 모드 원문과, 참가자끼리 합의한 난수 초깃값·로컬 오류를 한 수명으로 묶는다.
using Netstorm.Net;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModLanSnapshot, ModLanBattle, ModLanErrorText 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>대기실을 열 때 고정한 켜진 모드다. 그 뒤 관리 화면에서 바꾼 설정은 이 전투에 영향을 주지 않는다.</summary>
/// <param name="Packages">검증한 켜진 패키지다.</param>
/// <param name="Sources">같은 때 읽은 신뢰 원문이다. 모드가 없으면 null이다.</param>
/// <param name="Config">상대와 비교할 입장 구성이다.</param>
/// <remarks>2026-12-25 MOD-5b3(2.457)에서 cpppj <c>client/ModLanSnapshot</c>을 옮겼다.</remarks>
public sealed record ModLanSnapshot(IReadOnlyList<ModPackageResult> Packages, ModTrustedSources? Sources, ModLanConfig Config)
{
    /// <summary>모드가 없는 구성이다. 신뢰 원문을 읽지 않는다.</summary>
    public static ModLanSnapshot Empty { get; } = new([], null, ModLanConfig.Make([]));

    /// <summary>켜진 패키지와 신뢰 원문을 한 번에 고정한다.</summary>
    /// <param name="packages">검증한 켜진 패키지다.</param><param name="sources">신뢰 원문이다. 패키지가 없으면 쓰지 않는다.</param>
    public static ModLanSnapshot Freeze(IReadOnlyList<ModPackageResult> packages, ModTrustedSources? sources)
    {
        if (packages.Count == 0) return Empty;
        ArgumentNullException.ThrowIfNull(sources);
        // 검증하지 않은 패키지는 선언에 넣지 않는다.
        foreach (ModPackageResult package in packages) if (!package.Succeeded) throw new ArgumentException("검증하지 않은 LAN 모드", nameof(packages));
        return new([.. packages], sources, ModLanConfig.Make([.. packages.Select(package => (package.Id, package.Package["manifest"]["version"].AsString(), package.Normalized))], sources.Api, sources.Math));
    }
}

/// <summary>
/// LAN 전투 동안 살아 있는 모드 합의다. 사용 순서: 전송이 소켓을 열기 전에 <see cref="Policy"/>를 지정 → 주최자는 섬 밀도까지 정한 뒤 <see cref="FreezeHostSeed"/>
/// → <see cref="Ready"/>가 되면 <see cref="SessionPackages"/>로 모드를 시작 → 전투를 반납할 때 <see cref="Dispose"/>.
/// </summary>
/// <remarks>2026-12-25 MOD-5b3(2.457)에서 cpppj <c>client/ModLanBattle</c>을 옮겼다. 게임 난수는 읽기만 하고 바꾸지 않는다.</remarks>
public sealed class ModLanBattle : IDisposable
{
    /// <summary>주최자인지, 저장한 전투로 다시 들어온 것인지다.</summary>
    private readonly bool _host, _recovery;
    /// <summary>복구에서 살아 있는 상대와 합의했는지다.</summary>
    private bool _accepted;
    /// <summary>반납했는지와 실패를 이미 화면에 넘겼는지다.</summary>
    private bool _disposed, _reported;
    /// <summary>접속한 쪽이 거부당한 원인이다. 없으면 빈 문자열이다.</summary>
    private string _failure = "";
    /// <summary>이 전투에서 오류로 꺼진 모드 id다.</summary>
    private readonly SortedSet<string> _faulted = new(StringComparer.Ordinal);

    /// <summary>합의를 준비한다.</summary>
    /// <param name="frozen">고정한 모드다.</param><param name="battleId">대기실이 정한 전투 식별자다.</param><param name="host">주최자인지다.</param>
    /// <param name="seed">이미 합의한 난수 초깃값이다. 다시 들어올 때만 준다.</param><param name="recovery">저장한 전투로 다시 들어오는지다. 그러면 <paramref name="seed"/>가 있어야 한다.</param>
    public ModLanBattle(ModLanSnapshot frozen, uint battleId, bool host, uint? seed = null, bool recovery = false)
    {
        ArgumentNullException.ThrowIfNull(frozen);
        if (recovery && seed is null) throw new ArgumentException("LAN 모드 복구에는 난수 초깃값이 필요하다", nameof(seed));
        Frozen = frozen; BattleId = battleId; _host = host; Seed = seed; _recovery = recovery;
    }
    /// <summary>고정한 모드다.</summary>
    public ModLanSnapshot Frozen { get; }
    /// <summary>전투 식별자다.</summary>
    public uint BattleId { get; }
    /// <summary>합의한 난수 초깃값이다. 모드의 난수에만 쓴다. 0도 올바른 값이다.</summary>
    public uint? Seed { get; private set; }
    /// <summary>모드를 시작해도 되는지다.</summary>
    public bool Ready => !_disposed && _failure.Length == 0 && Seed is not null && (!_recovery || _accepted);
    /// <summary>오류로 꺼진 모드 id다. 입장 선언은 바뀌지 않는다.</summary>
    public IReadOnlyCollection<string> Faulted => _faulted;
    /// <summary>새 오류가 생겼을 때 부를 장치다. 저장한 복구 자료를 갱신하는 데 쓴다.</summary>
    public Action? FaultChanged { get; set; }

    /// <summary>전송에 줄 입장 정책이다. 모드가 없으면 null이고 원래 접속 그대로다.</summary>
    public ModLanAdmissionPolicy? Policy() => Frozen.Packages.Count == 0 ? null : new()
    {
        // 주최자와 접속을 받은 참가자는 난수 초깃값이 정해질 때까지 기다린다. 처음 접속하는 참가자만 0을 제시하고 주최자의 값을 받는다.
        Offer = incoming => _disposed || _failure.Length != 0 || (Seed is null && (_host || incoming)) ? null : new(Frozen.Config, BattleId, Seed ?? 0),
        Rules = incoming => new(VerifyBattle: true, VerifySeed: _recovery || (!incoming && Seed is not null), SendEmptyProfile: false),
        Accepted = (_, offer) =>
        {
            if (_disposed) return;
            if (offer.BattleId != BattleId || offer.Config.Sha256 != Frozen.Config.Sha256 || (Seed is { } known && known != offer.Seed)) throw new InvalidOperationException("LAN 모드 합의 충돌");
            Seed = offer.Seed; _accepted = true;
        },
        Rejected = (incoming, cause) =>
        {
            if (_disposed) return;
            ErrorLog.Record(LogLevel.Error, "MOD LAN admission", cause.ToString());
            if (!incoming && _failure.Length == 0) _failure = cause.ToString(); // 들어오려던 상대 하나의 거부는 전투를 끝내지 않는다.
        },
    };

    /// <summary>주최자의 게임 난수 상태를 모드의 초깃값으로 고정한다. 한 번만 부른다.</summary>
    /// <param name="seed">섬 밀도까지 정한 뒤의 게임 난수 상태다.</param>
    public void FreezeHostSeed(uint seed)
    {
        if (_disposed || !_host || Seed is not null) throw new InvalidOperationException("LAN 모드 난수 초깃값을 다시 정할 수 없다");
        Seed = seed;
    }
    /// <summary>이 전투에서 오류가 난 모드를 적는다. 고정한 원문과 다르면 무시한다.</summary>
    /// <param name="id">모드 id다.</param><param name="package">실행한 원문이다.</param>
    public void MarkFault(string id, string package)
    {
        if (_disposed || !Frozen.Packages.Any(entry => entry.Id == id && entry.Normalized == package) || !_faulted.Add(id)) return;
        try { FaultChanged?.Invoke(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException) { ErrorLog.RecordException("MOD recovery fault", error); }
    }
    /// <summary>실제로 시작할 모드다. 오류로 꺼진 모드만 뺀다.</summary>
    public IReadOnlyList<ModPackageResult> SessionPackages() => _disposed ? [] : [.. Frozen.Packages.Where(package => !_faulted.Contains(package.Id))];
    /// <summary>접속이 거부된 원인을 한 번만 돌려준다. 없으면 null이다.</summary>
    public string? TakeFailure()
    {
        if (_reported || _disposed || _failure.Length == 0) return null;
        _reported = true;
        return _failure;
    }
    /// <summary>전투를 끝낸다. 늦게 온 합의나 오류는 무시한다.</summary>
    public void Dispose() { _disposed = true; FaultChanged = null; }
}

/// <summary>대기실·입장이 내는 내부 원인을 화면 문장으로 바꾼다.</summary>
/// <remarks>2026-12-25 MOD-5b2(2.457)에서 추가했다. 문장과 번역은 elecpj lanErrorText와 같다.</remarks>
public static class ModLanErrorText
{
    /// <summary>원인과 xlat 영어 원문의 대응이다.</summary>
    private static readonly Dictionary<string, string> Texts = new(StringComparer.Ordinal)
    {
        ["LAN 대기실 서버 연결이 끊겼습니다."] = "The connection to the LAN lobby server was lost.",
        ["LAN 대기실 연결 또는 시작 확인 시간이 초과됐습니다."] = "The LAN lobby connection or start confirmation timed out.",
        ["시작 확인 전에 참가자 연결이 끊겼습니다."] = "A player was disconnected before confirming the start.",
        ["LAN 대기실 서버의 명단/제어 형식이 잘못됐습니다."] = "The roster or control format from the LAN lobby server is invalid.",
        ["modListMismatch"] = "The MOD list does not match.",
        ["modVersionMismatch"] = "The MOD version does not match.",
        ["modContentMismatch"] = "The MOD contents do not match.",
        ["modRuntimeMismatch"] = "The MOD runtime does not match.",
        ["modBattleMismatch"] = "The MOD battle does not match.",
        ["modSeedMismatch"] = "The MOD random seed does not match.",
        ["modProtocolRequired"] = "The other side does not support MOD verification.",
        ["modInvalidAdmission"] = "Invalid MOD verification data.",
        ["modAdmissionTimeout"] = "MOD verification timed out.",
        ["modAdmissionIoError"] = "The network connection failed.",
        ["modAdmissionClosed"] = "The other side closed the connection.",
    };

    /// <summary>"원인:모드 id"를 현재 언어 문장으로 바꾼다. 모르는 문장은 그대로 돌려준다.</summary>
    /// <param name="message">내부 원인이다.</param><param name="translate">영어 원문의 번역기다.</param>
    public static string Describe(string message, Func<string, string> translate)
    {
        int at = message.IndexOf(':');
        if (!Texts.TryGetValue(at < 0 ? message : message[..at], out string? text)) return message;
        return translate(text) + (at < 0 ? "" : " (" + message[(at + 1)..] + ")");
    }
}
