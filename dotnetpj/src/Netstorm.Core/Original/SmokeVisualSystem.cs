// cpppj/src/o/SmokeVisualSystem.cpp의 냉각 연기(process21)를 실제 공통 등록·Kernel/Host·삭제/Draw 수명에 연결한다.
// (2026-12-24 DN 2.423 R6-01: 아이스 캐논 냉각 김을 cpppj처럼 그리기 위해 추가)
namespace Netstorm.Core.Original;

/// <summary>실제 client Form에 부착되고 Kernel이 소유하는 원본 냉각 연기 프로세스다.</summary>
/// <remarks>사용법은 <see cref="SmokeVisualSystem.AddCooling"/>이 생성·부착·초기화를 순서대로 수행한다. 2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed class SmokeVisualProcess : SquidProcess
{
    /// <summary>프로세스보다 오래 사는 같은 관리자다.</summary>
    private readonly SmokeVisualSystem _system;
    /// <summary>복사 프레임 없이 계속 갱신하는 단일 의미 필드다.</summary>
    public SmokeFields Fields { get; } = new();
    /// <summary>생성 중 Frame/Draw/삭제 통지가 미초기화 필드를 읽지 않게 한다.</summary>
    internal bool Ready;
    /// <summary>실제 생성/부착은 관리자가 수행한다.</summary>
    public SmokeVisualProcess(SmokeVisualSystem system) => _system = system ?? throw new ArgumentNullException(nameof(system));
    /// <summary>같은 Kernel 시각으로 실제 프레임을 실행한다.</summary>
    public override void RunFrame() => _system.Run(this);
    /// <summary>삭제 전 현재 영역을 실제 dirty에 통지한다.</summary>
    public override void OnFormDestroy(uint flags) => _system.Removing(this);
    /// <summary>공통 표시 목록의 실제 2픽셀 선을 제출한다.</summary>
    public void Draw() => _system.Draw(this);
    /// <summary>입자/등록/조회 토큰을 같은 순서로 반납한다.</summary>
    public override void Dispose() => _system.Destroy(this);
}

/// <summary>같은 확보/출력/반납 장치다.</summary>
/// <remarks>2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed class SmokeSystemHooks
{
    /// <summary>200입자/첫 공유 색의 실제 확보다.</summary>
    public SmokeLifetimeHooks Lifetime { get; set; } = new();
    /// <summary>dirty/선 출력이다. Kill은 관리자가 프로세스별 Host로 연결한다.</summary>
    public SmokeFrameHooks Frame { get; set; } = new();
    /// <summary>실제 반납 순서를 관찰한다.</summary>
    public Action<SmokeRelease>? Release { get; set; }
}

/// <summary>같은 원본 등록·Host·Kernel·난수로 연기 생성/프레임/소멸을 묶는다.</summary>
/// <remarks>사용법은 세션이 한 번 만들고, 아이스 캐논 냉각에서 <see cref="AddCooling"/>을 부른다. 반납은 Host가 살아 있을 때 Dispose한다. 2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed class SmokeVisualSystem : IDisposable
{
    /// <summary>client Form을 월드 종료 때 실제 반납하는 원본 권한이다.</summary>
    private const uint ClientKill = 0x10;
    /// <summary>다른 표시와 공유하는 원본 목록/Host다.</summary>
    private readonly RenderProcessSystem _rendering;
    /// <summary>실제 게임 전역 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>현재 게임 시각/픽셀 배율/카메라다.</summary>
    private readonly FieryTailFrameState _frame;
    /// <summary>실제 12색과 읽을 수 있는 메모리다.</summary>
    private readonly FieryTailFramePalette _palette;
    /// <summary>현재 출력 장치 사본이다.</summary>
    private readonly SmokeFrameHooks _frameHooks;
    /// <summary>실제 반납 관찰자다.</summary>
    private readonly Action<SmokeRelease> _release;
    /// <summary>원문 생성/소멸 몸체다.</summary>
    private readonly RawSmokeLifetime _lifetime;
    /// <summary>소유권이 pending 또는 Kernel에 있는 현재 프로세스 조회다.</summary>
    private readonly Dictionary<uint, SmokeVisualProcess> _processes = new();
    /// <summary>원문 부모0의 표시 등록은 Host/Kernel에 붙지 않으므로 관리자가 수명을 보관한다.</summary>
    private readonly List<SmokeVisualProcess> _unattached = new();
    /// <summary>Host 부착 전의 유일한 소유자다.</summary>
    private SmokeVisualProcess? _pending;
    /// <summary>생성 중 중첩 생성을 거부한다.</summary>
    private bool _creating;
    /// <summary>반납 뒤 사용을 거부한다.</summary>
    private bool _disposed;
    /// <summary>현재 소유한 process21 수다.</summary>
    public int Size => _processes.Count;

    /// <summary>같은 월드·장치와 실제 파생 생성 경계를 준비한다.</summary>
    public SmokeVisualSystem(RenderProcessSystem rendering, GameRandom random, SmokeLifetimeState lifetime, FieryTailFrameState frame, FieryTailFramePalette palette, SmokeSystemHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(rendering); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(lifetime); ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(palette); ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.Frame.Invalidate is null || hooks.Frame.Line is null || hooks.Release is null) throw new ArgumentException("냉각 연기 실제 장치/반납 미연결");
        _rendering = rendering; _random = random; _frame = frame; _palette = palette; _frameHooks = hooks.Frame with { }; _release = hooks.Release;
        _lifetime = new(rendering.Pool, rendering.Registry, lifetime, hooks.Lifetime); CheckScale();
    }
    /// <summary>원본 공통 전역이 서로 다른 배율로 복제되지 않게 한다.</summary>
    private void CheckScale()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_frame.PixelScaleX != _rendering.State.ScaleX || _frame.PixelScaleY != _rendering.State.ScaleY) throw new InvalidOperationException("냉각 연기 공통 표시 배율 불일치");
    }
    /// <summary>004a8660: 일반 연기(기본 8회/5간격)를 같은 원문 생성자로 만든다.</summary>
    public SmokeVisualProcess Add(SmokeRequest request) => Create(request ?? throw new ArgumentNullException(nameof(request)), false);
    /// <summary>004a8770: 현재 SHP 포구 오프셋으로 냉각 연기(10회/3간격)를 만든다.</summary>
    /// <param name="parent">아이스 캐논 SID다(0 불가).</param>
    /// <param name="hotspotX">포구 가로 오프셋이다.</param>
    /// <param name="hotspotY">포구 세로 오프셋이다.</param>
    public SmokeVisualProcess AddCooling(int parent, int hotspotX, int hotspotY) => Create(new SmokeRequest { Parent = parent, HotspotX = hotspotX, HotspotY = hotspotY }, true);
    /// <summary>공통 등록/부착/200입자/공유 표의 생성과 실패 정리를 두 생성이 공유한다.</summary>
    private SmokeVisualProcess Create(SmokeRequest request, bool cooling)
    {
        if ((cooling && request.Parent == 0) || (uint)request.Parent > 65535 || _creating) throw new ArgumentException("연기 실제 부모/중첩 생성 오류"); CheckScale(); uint token = 0; _creating = true;
        try
        {
            _pending = new(this); SmokeVisualProcess process = _pending;
            token = _rendering.Track(process.Fields.Registration, (fields, type, source, flags) =>
            {
                if (_pending is null || !ReferenceEquals(_pending.Fields.Registration, fields)) throw new InvalidOperationException("냉각 연기 부착 객체 불일치");
                SmokeVisualProcess transferring = _pending; _pending = null; SquidProcess attached = _rendering.Host.Attach(transferring, type, source, flags) ?? throw new InvalidOperationException("냉각 연기 실제 Host 부착 실패");
                fields.Form = attached.Form(); fields.Parent = attached.Parent();
            }, process.Draw);
            _processes.Add(token, process);
            if (cooling) _lifetime.InitializeCooling(process.Fields, token, request.Parent, request.HotspotX, request.HotspotY); else _lifetime.Initialize(process.Fields, token, request);
            if (!_processes.ContainsKey(token)) throw new InvalidOperationException("연기 생성 중 삭제"); process.Ready = true; _rendering.Ready(token);
            // 원문 공통 생성자는 부모0일 때만 부착을 생략한다. 다음 생성이 덮어쓰지 않게 보관한다.
            if (_pending is not null) { _unattached.Add(_pending); _pending = null; }
            _creating = false; return process;
        }
        catch
        {
            if (_pending is not null) { _pending.Dispose(); _pending = null; }
            else if (_processes.TryGetValue(token, out SmokeVisualProcess? found)) _rendering.Host.Kill(found, ClientKill);
            _creating = false; throw;
        }
    }
    /// <summary>현재 프로세스의 실제 Host 자기 삭제를 공급한다.</summary>
    private SmokeFrameHooks FrameHooks(SmokeVisualProcess process) => _frameHooks with { Kill = flags => _rendering.Host.Kill(process, flags) };
    /// <summary>준비 완료된 실제 프레임만 실행한다. 자기 삭제 뒤 필드를 다시 읽지 않는다.</summary>
    internal void Run(SmokeVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); new RawSmokeFrame(_rendering.Pool, _random, _frame, _palette, FrameHooks(process)).Step(process.Fields);
    }
    /// <summary>현재 카메라/색 메모리의 실제 출력 요청이다.</summary>
    internal void Draw(SmokeVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); new RawSmokeFrame(_rendering.Pool, _random, _frame, _palette, FrameHooks(process)).Draw(process.Fields);
    }
    /// <summary>Form 반납 전 현재 영역을 무효화한다.</summary>
    internal void Removing(SmokeVisualProcess process)
    {
        if (!process.Ready) return; int[] rect = RenderProcessSystem.RemovalBounds(process.Fields.Registration, _frame.CameraX, _frame.CameraY); _frameHooks.Invalidate!(new(rect[0], rect[1], rect[2], rect[3]));
    }
    /// <summary>실제 입자 반납→공통 목록/base→조회 토큰 제거 순서다.</summary>
    internal void Destroy(SmokeVisualProcess process)
    {
        uint token = process.Fields.Registration.Token;
        if (_processes.TryGetValue(token, out SmokeVisualProcess? current) && ReferenceEquals(current, process))
        {
            if (process.Fields.Registration.Slot >= 0) _lifetime.Destroy(process.Fields, 1, _release); _processes.Remove(token);
        }
        process.Ready = false; _rendering.Forget(token);
    }
    /// <summary>Host가 살아 있을 때 남은 연기를 반납한다. 부모0 독립 생성은 관리자가 직접 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        // 삭제가 조회표를 바꾸므로 매번 현재 항목을 다시 읽는다.
        while (_processes.Count != 0)
        {
            if (_unattached.Count != 0) { SmokeVisualProcess last = _unattached[^1]; _unattached.RemoveAt(_unattached.Count - 1); last.Dispose(); }
            else _rendering.Host.Kill(_processes.First().Value, ClientKill);
        }
        _disposed = true;
    }
}
