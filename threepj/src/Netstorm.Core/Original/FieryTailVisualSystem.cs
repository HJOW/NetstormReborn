// cpppj/src/o/FieryTailVisualSystem.cpp의 실제 Host와 공통 표시 목록을 연결한다.
namespace Netstorm.Core.Original;

/// <summary>cpppj/src/o/FieryTailVisualSystem.cpp의 실제 Kernel이 소유하는 불꽃 또는 건설 Streak 프로세스다.</summary>
public sealed class FieryTailVisualProcess : SquidProcess
{
    /// <summary>프로세스보다 오래 살아 있는 같은 표시 관리자다.</summary>
    private readonly FieryTailVisualSystem _system;
    /// <summary>등록과 입자·시간의 유일한 현재 저장소다.</summary>
    public FieryTailFrameFields Fields { get; } = new();
    /// <summary>파생 초기화가 완료된 경우에만 실행과 출력을 허용한다.</summary>
    internal bool Ready;
    /// <summary>실제 생성과 부착은 관리자의 Add로 수행한다.</summary>
    public FieryTailVisualProcess(FieryTailVisualSystem system) => _system = system ?? throw new ArgumentNullException(nameof(system));
    /// <summary>동일 Kernel의 현재 시각으로 입자를 진행한다.</summary>
    public override void RunFrame() => _system.Run(this);
    /// <summary>입자 반납 전 현재 삭제 영역을 무효화한다.</summary>
    public override void OnFormDestroy(uint flags) => _system.Removing(this);
    /// <summary>공통 표시 목록에서 현재 부모 끝점을 읽고 선을 제출한다.</summary>
    public void Draw() => _system.Draw(this);
    /// <summary>입자와 등록 및 조회 수명을 원문 순서로 반납한다.</summary>
    public override void Dispose() => _system.Destroy(this);
}

/// <summary>입자 확보, 실제 화면 경계와 부모 끝점 조회 장치다.</summary>
public sealed class FieryTailSystemHooks
{
    /// <summary>입자 및 공유 색 객체의 확보 경계다.</summary>
    public FieryTailLifetimeHooks Lifetime { get; set; } = new();
    /// <summary>같은 dirty 큐와 실제 선 출력 경계다.</summary>
    public FieryTailFrameHooks Frame { get; set; } = new();
    /// <summary>호출 시점의 실제 부모 화면 끝점이다.</summary>
    public Func<int, (int X, int Y)>? Endpoint { get; set; }
    /// <summary>실제 반납 순서를 관찰하며 수명을 변경하지 않는다.</summary>
    public Action<FieryTailRelease>? Release { get; set; }
}

/// <summary>같은 공통 목록·Host·Kernel·난수로 두 불꽃 변형을 관리한다.</summary>
public sealed class FieryTailVisualSystem : IDisposable
{
    /// <summary>실패 또는 종료 정리의 실제 client Form 삭제 권한이다.</summary>
    private const uint ClientKill = 0x10;
    /// <summary>다른 효과와 공유하는 현재 표시 목록 및 Host다.</summary>
    private readonly RenderProcessSystem _rendering;
    /// <summary>실제 게임 전체가 공유하는 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>현재 게임 시각·카메라·배율이다.</summary>
    private readonly FieryTailFrameState _frame;
    /// <summary>실제로 읽을 수 있는 공유 색 저장소다.</summary>
    private readonly FieryTailFramePalette _palette;
    /// <summary>현재 화면 장치 함수 사본이다.</summary>
    private readonly FieryTailFrameHooks _frameHooks;
    /// <summary>호출 시점의 부모 끝점 조회다.</summary>
    private readonly Func<int, (int X, int Y)> _endpoint;
    /// <summary>실제 입자와 객체 반납 관찰자다.</summary>
    private readonly Action<FieryTailRelease> _release;
    /// <summary>같은 등록과 색 owner를 사용하는 원문 생성·소멸 몸체다.</summary>
    private readonly RawFieryTailLifetime _lifetime;
    /// <summary>실제 소유권이 Host에 있는 현재 프로세스 조회다.</summary>
    private readonly Dictionary<uint, FieryTailVisualProcess> _processes = new();
    /// <summary>Host 부착 전의 단일 임시 소유권이다.</summary>
    private FieryTailVisualProcess? _pending;
    /// <summary>생성 콜백에서 중첩 생성을 거부한다.</summary>
    private bool _creating;
    /// <summary>관리자를 반납한 뒤 사용을 거부한다.</summary>
    private bool _disposed;
    /// <summary>같은 관리자에 속한 현재 프로세스 수다.</summary>
    public int Size => _processes.Count;
    /// <summary>이 표시 장치가 만든 효과인지다. 3D 화면이 광선을 가려낼 때 쓴다. 2027-01-02 threepj TP-2에서 추가했다.</summary>
    public bool Contains(uint token) => _processes.ContainsKey(token);
    /// <summary>현재 풀·출력 경계·배율을 실제 객체 생성 전에 검사한다.</summary>
    public FieryTailVisualSystem(RenderProcessSystem rendering, GameRandom random, FieryTailLifetimeState lifetime, FieryTailFrameState frame, FieryTailFramePalette palette, FieryTailSystemHooks hooks, FieryTailVariant variant = FieryTailVariant.Fiery)
    {
        ArgumentNullException.ThrowIfNull(rendering); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(lifetime); ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(palette); ArgumentNullException.ThrowIfNull(hooks);
        _rendering = rendering; _random = random; _frame = frame; _palette = palette; _frameHooks = hooks.Frame with { }; _endpoint = hooks.Endpoint ?? throw new ArgumentException("Fiery Tail 실제 끝점 경계 누락");
        _release = hooks.Release ?? throw new ArgumentException("Fiery Tail 실제 반납 경계 누락"); _lifetime = new(rendering.Pool, rendering.Registry, lifetime, hooks.Lifetime, variant);
        CheckScale(); _ = new RawFieryTailFrame(rendering.Pool, random, frame, palette, _frameHooks);
    }
    /// <summary>원본 공통 전역인 프레임과 수집 배율이 다르면 실행을 거부한다.</summary>
    private void CheckScale()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_frame.PixelScaleX != _rendering.State.ScaleX || _frame.PixelScaleY != _rendering.State.ScaleY) throw new InvalidOperationException("Fiery Tail 공통 표시 배율 불일치");
    }
    /// <summary>공통 등록→Host 부착→입자/색 초기화→ready 순서로 생성한다.</summary>
    public FieryTailVisualProcess Add(int parent)
    {
        if (parent == 0 || (uint)parent > 65535 || _creating) throw new ArgumentException("Fiery Tail Host 부모/중첩 생성 오류"); CheckScale(); uint token = 0; _creating = true;
        try
        {
            _pending = new(this); FieryTailVisualProcess process = _pending;
            token = _rendering.Track(process.Fields.Registration, (fields, type, source, flags) =>
            {
                if (_pending is null || !ReferenceEquals(_pending.Fields.Registration, fields)) throw new InvalidOperationException("Fiery Tail 부착 객체 불일치");
                FieryTailVisualProcess transferring = _pending; _pending = null; SquidProcess attached = _rendering.Host.Attach(transferring, type, source, flags) ?? throw new InvalidOperationException("Fiery Tail 실제 부모 부착 실패");
                fields.Form = attached.Form(); fields.Parent = attached.Parent();
            }, process.Draw);
            _processes.Add(token, process); _lifetime.Initialize(process.Fields, token, parent);
            if (!_processes.ContainsKey(token)) throw new InvalidOperationException("Fiery Tail 생성 중 객체 삭제"); process.Ready = true; _rendering.Ready(token); _creating = false; return process;
        }
        catch
        {
            if (_pending is not null) { _pending.Dispose(); _pending = null; }
            else if (_processes.TryGetValue(token, out FieryTailVisualProcess? process)) _rendering.Host.Kill(process, ClientKill);
            _creating = false; throw;
        }
    }
    /// <summary>파생 생성이 끝난 객체의 원문 프레임을 실제 난수와 시계로 실행한다.</summary>
    internal void Run(FieryTailVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); new RawFieryTailFrame(_rendering.Pool, _random, _frame, _palette, _frameHooks).Step(process.Fields);
    }
    /// <summary>현재 부모 끝점을 읽어 같은 입자 배열로 선을 제출한다.</summary>
    internal void Draw(FieryTailVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); (int x, int y) = _endpoint(process.Fields.Registration.Parent); new RawFieryTailFrame(_rendering.Pool, _random, _frame, _palette, _frameHooks).Draw(process.Fields, x, y);
    }
    /// <summary>삭제 통지의 실제 두 단계 정수화로 영역을 무효화한다.</summary>
    internal void Removing(FieryTailVisualProcess process)
    {
        if (!process.Ready) return; int[] rect = RenderProcessSystem.RemovalBounds(process.Fields.Registration, _frame.CameraX, _frame.CameraY); _frameHooks.Invalidate!(new(rect[0], rect[1], rect[2], rect[3]));
    }
    /// <summary>원본 입자/등록 반납 후 현재 관리자 조회를 정리한다.</summary>
    internal void Destroy(FieryTailVisualProcess process)
    {
        uint token = process.Fields.Registration.Token;
        if (_processes.TryGetValue(token, out FieryTailVisualProcess? current) && ReferenceEquals(current, process))
        {
            if (process.Fields.Registration.Slot >= 0) _lifetime.Destroy(process.Fields, 1, _release); _processes.Remove(token);
        }
        process.Ready = false; _rendering.Forget(token);
    }
    /// <summary>Host가 살아 있을 때 남은 실제 client Form을 모두 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        // 삭제가 조회표를 바꾸므로 매번 현재 첫 항목을 읽는다.
        while (_processes.Count != 0) _rendering.Host.Kill(_processes.First().Value, ClientKill);
        _disposed = true;
    }
}
