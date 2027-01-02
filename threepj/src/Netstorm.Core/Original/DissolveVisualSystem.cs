// 실제 process18/같은 상호 의존 Form과 실제 시각을 같은 Host/Kernel에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>Dissolve 고유권한 생성 뒤 pending에서 실제 Kernel로 한 번만 넘어가는 표현 프로세스다.</summary>
public sealed class DissolveVisualProcess : SquidProcess
{
    /// <summary>이 객체보다 오래 살아야 하는 같은 생성/표시 경계다.</summary>
    private readonly DissolveVisualSystem _system;
    /// <summary>표시 등록/bitmap/입자/시각을 담는 단일 소유 저장소다.</summary>
    public DissolveFrameFields Fields { get; } = new();
    /// <summary>부착 전 예외에도 현재 소유한 dummy를 찾는다.</summary>
    internal int Dummy;
    /// <summary>생성 초기화가 끝났는지 구분한다.</summary>
    internal bool Paired;
    /// <summary>실제 의존 쌍 구성이 완료됐는지 표시한다.</summary>
    internal bool Ready;
    /// <summary>같은 Host의 실제 분해 상태를 가리킨다.</summary>
    /// <param name="system">이 객체보다 오래 사는 같은 Dissolve 시스템이다.</param>
    public DissolveVisualProcess(DissolveVisualSystem system) => _system = system ?? throw new ArgumentNullException(nameof(system));
    /// <summary>별도 프레임 목록/계산 없이 같은 Kernel 시각에 실제 무중력 생명 Frame을 실행한다.</summary>
    public override void RunFrame() => _system.Run(this);
    /// <summary>현재 영역을 메모리 반납보다 먼저 dirty로 알린다.</summary>
    /// <param name="flags">현재 Form 삭제 플래그다.</param>
    public override void OnFormDestroy(uint flags) => _system.Removing(this);
    /// <summary>공통 kind3이 현재 캡처 색을 표시 출력한다.</summary>
    public void Draw() => _system.Draw(this);
    /// <summary>실제 bitmap/입자/표시 등록/미부착 dummy를 정리한다.</summary>
    public override void Dispose() => _system.Destroy(this);
}

/// <summary>실제 생성/메모리/출력 경계의 함수 사본이다. 계산/큐 소유는 시스템 본체가 맡는다.</summary>
public sealed class DissolveSystemHooks
{
    /// <summary>create/pop/capture/depend/reserve이며 attach/prepare는 시스템이 실제로 연결한다.</summary>
    public DissolveLifetimeHooks Lifetime { get; set; } = new();
    /// <summary>reserve/release/dirty/pixel이며 소진의 실제 Host 연결은 시스템이 맡는다.</summary>
    public ShrapnelFrameHooks Frame { get; set; } = new();
    /// <summary>반납 순서 경계다. 실제 소유 반납은 실제 원본 코어가 수행한다.</summary>
    public Action<ShrapnelRelease>? Release { get; set; }
    /// <summary>실제 의존 쌍 구성 전에 부착 실패한 dummy의 가상 삭제다.</summary>
    public Action<int>? DestroyUnpaired { get; set; }
}

/// <summary>기존 모든 파편과 같은 표시 registry/Host/게임 난수를 사용한다.</summary>
public sealed class DissolveVisualSystem : IDisposable
{
    /// <summary>client Form의 삭제/종료 처리 권한이다.</summary>
    private const uint ClientKill = 16;
    /// <summary>같은 원본 목록과 실제 Host이다.</summary>
    private readonly RenderProcessSystem _rendering;
    /// <summary>전체 게임이 공유하는 같은 난수다.</summary>
    private readonly GameRandom _game;
    /// <summary>현재 시각/카메라/배율이다.</summary>
    private readonly FieryTailFrameState _frame;
    /// <summary>실제 생성/캡처/의존 경계의 함수 사본이다.</summary>
    private readonly DissolveLifetimeHooks _lifetimeHooks;
    /// <summary>실제 메모리/표시 경계의 함수 사본이다.</summary>
    private readonly ShrapnelFrameHooks _frameHooks;
    /// <summary>반납 관찰 소비자다.</summary>
    private readonly Action<ShrapnelRelease> _release;
    /// <summary>쌍 구성 전 부착 실패 dummy의 가상 삭제다.</summary>
    private readonly Action<int> _destroyUnpaired;
    /// <summary>실제 소유권은 pending/Kernel에 있으며 이 표는 조회만 한다.</summary>
    private readonly Dictionary<uint, DissolveVisualProcess> _processes = [];
    /// <summary>실제 부착 전 임시 단독 소유권이다.</summary>
    private DissolveVisualProcess? _pending;
    /// <summary>중첩 생성이 현재 pending을 바꾸지 못하게 한다.</summary>
    private bool _creating;

    /// <summary>참조/실제 출력 경계를 검사하고 같은 풀의 표시 배율로 시작한다.</summary>
    /// <param name="rendering">같은 표시 목록/풀/Host다.</param>
    /// <param name="game">같은 게임 난수다.</param>
    /// <param name="frame">같은 시각/카메라/배율이다.</param>
    /// <param name="hooks">실제 생성/메모리/표시 경계다.</param>
    public DissolveVisualSystem(RenderProcessSystem rendering, GameRandom game, FieryTailFrameState frame, DissolveSystemHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(rendering); ArgumentNullException.ThrowIfNull(game); ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(hooks);
        DissolveLifetimeHooks lifetime = hooks.Lifetime;
        // 실제 생성/캡처/반납 경계가 빠지면 첫 등록 전에 거부한다.
        if (lifetime.Reserve is null || lifetime.Create is null || lifetime.Pop is null || lifetime.Depend is null || lifetime.Capture is null ||
            hooks.Release is null || hooks.DestroyUnpaired is null)
            throw new ArgumentException("분해 생성/반납 경계 누락");
        _rendering = rendering; _game = game; _frame = frame; _lifetimeHooks = lifetime.Copy(); _frameHooks = hooks.Frame.Copy(); _release = hooks.Release; _destroyUnpaired = hooks.DestroyUnpaired;
        CheckScale(); _ = new RawDissolveFrame(_rendering.Pool, _game, _frame, FrameHooks(null));
    }

    /// <summary>다른 종류를 합산하지 않은 현재 분해 수다.</summary>
    public int Size => _processes.Count;

    /// <summary>현재 보이는 영역 배율과 다른 배율을 조용히 출력하지 않는다.</summary>
    private void CheckScale()
    {
        if (_frame.PixelScaleX != _rendering.State.ScaleX || _frame.PixelScaleY != _rendering.State.ScaleY) throw new InvalidOperationException("분해 공통 표시 배율 불일치");
    }

    /// <summary>같은 pending 객체를 실제 Host에 넘기기 직전에 원본 prepare를 연결한다.</summary>
    /// <param name="process">현재 생성 중인 분해 프로세스다.</param>
    private DissolveLifetimeHooks LifetimeHooks(DissolveVisualProcess process)
    {
        DissolveLifetimeHooks hooks = _lifetimeHooks.Copy();
        hooks.Attach = (fields, type, parent, flags) =>
        {
            // 실제 부착 대상이 현재 pending/현재 등록 필드와 하나라도 다르면 거부한다.
            if (!ReferenceEquals(_pending, process) || !ReferenceEquals(fields, process.Fields.Common.Registration))
                throw new InvalidOperationException("분해 실제 부착 객체 불일치");
            DissolveVisualProcess transferring = _pending!; _pending = null;
            SquidProcess attached = _rendering.Host.Attach(transferring, type, parent, flags) ?? throw new InvalidOperationException("분해 실제 dummy 부착 실패");
            fields.Form = attached.Form(); fields.Parent = attached.Parent();
        };
        hooks.Depend = (form, dummy) => { _lifetimeHooks.Depend!(form, dummy); process.Paired = true; };
        hooks.Prepare = (fields, first, second, xOriented) => new RawDissolveFrame(_rendering.Pool, _game, _frame, FrameHooks(process)).Initialize(fields, first, second, xOriented);
        return hooks;
    }

    /// <summary>분해가 소진되면 같은 Host의 Kill(flags 0)로 연결한다.</summary>
    /// <param name="process">현재 소유 분해 프로세스다. 생성 전 검증용으로 null일 수 있다.</param>
    private ShrapnelFrameHooks FrameHooks(DissolveVisualProcess? process)
    {
        ShrapnelFrameHooks hooks = _frameHooks.Copy();
        hooks.RemoveForm = () => { if (process is null) throw new InvalidOperationException("분해 소진 객체 미지정"); _rendering.Host.Kill(process, 0); };
        return hooks;
    }

    /// <summary>공통 목록 등록 뒤 실제 dummy/부착/캡처/준비를 실행하고 ready를 마지막에 올린다.</summary>
    /// <param name="source">현재 source SID다.</param>
    /// <param name="first">분해 x/y 기준 첫 점이다.</param>
    /// <param name="second">분해 x/y 기준 둘째 점이다.</param>
    /// <param name="xOriented">x 방향 여부다.</param>
    /// <returns>생성한 표현 프로세스 또는 120바이트 확보 실패의 null이다.</returns>
    public DissolveVisualProcess? Add(Sid source, Sid first, Sid second, int xOriented)
    {
        if (source.Value == 0 || _creating) throw new ArgumentException("분해 source/중첩 생성 오류");
        CheckScale(); if (!_lifetimeHooks.Reserve!(120)) return null;
        _creating = true; uint token = 0;
        try
        {
            _pending = new(this); DissolveVisualProcess process = _pending; DissolveLifetimeHooks lifetimeHooks = LifetimeHooks(process);
            token = _rendering.Track(process.Fields.Common.Registration, lifetimeHooks.Attach!, process.Draw); _processes.Add(token, process);
            new RawDissolveLifetime(_rendering.Pool, _rendering.Registry, lifetimeHooks)
                .Initialize(process.Fields, token, source, first, second, xOriented, ref process.Dummy);
            if (!_processes.ContainsKey(token)) throw new InvalidOperationException("분해 생성 중 현재 객체 삭제");
            process.Ready = true; _rendering.Ready(token); _creating = false; return process;
        }
        catch
        {
            // 부분 생성 실패는 pending 또는 실제 Host의 객체 삭제로 정리한다.
            if (_pending is not null) { DissolveVisualProcess pending = _pending; _pending = null; pending.Dispose(); }
            else if (_processes.TryGetValue(token, out DissolveVisualProcess? current)) _rendering.Host.Kill(current, ClientKill);
            _creating = false; throw;
        }
    }

    /// <summary>자기 삭제 뒤 현재 객체를 다시 읽지 않는다.</summary>
    /// <param name="process">실제 Kernel이 선택한 분해 프로세스다.</param>
    internal void Run(DissolveVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); new RawDissolveFrame(_rendering.Pool, _game, _frame, FrameHooks(process)).Step(process.Fields);
    }

    /// <summary>현재 같은 캡처 bitmap/표시 면을 출력한다.</summary>
    /// <param name="process">현재 표시할 분해 프로세스다.</param>
    internal void Draw(DissolveVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); new RawDissolveFrame(_rendering.Pool, _game, _frame, FrameHooks(process)).Draw(process.Fields);
    }

    /// <summary>프레임 dirty와 구분한 공통 삭제 영역 제거 계산으로 알린다.</summary>
    /// <param name="process">삭제 직전 분해 프로세스다.</param>
    internal void Removing(DissolveVisualProcess process)
    {
        if (!process.Ready) return;
        int[] rect = RenderProcessSystem.RemovalBounds(process.Fields.Common.Registration, _frame.CameraX, _frame.CameraY);
        _frameHooks.Invalidate!(new FieryTailDirtyRect(rect[0], rect[1], rect[2], rect[3]));
    }

    /// <summary>의존 쌍이 끝나기 전의 dummy만 실제 폼을 거치지 않고 정리한다.</summary>
    /// <param name="process">소유권이 반납된 분해 프로세스다.</param>
    internal void Destroy(DissolveVisualProcess process)
    {
        uint token = process.Fields.Common.Registration.Token;
        // 등록이 실제로 살아 있으면 bitmap/입자/등록/base 객체를 원문 순서로 반납한다.
        if (process.Fields.Common.Registration.Slot >= 0)
            new RawDissolveLifetime(_rendering.Pool, _rendering.Registry, LifetimeHooks(process)).Destroy(process.Fields, 1, _release);
        _processes.Remove(token); _rendering.Forget(token);
        if (process.Dummy != 0 && !process.Paired && (_rendering.Pool.Slot(process.Dummy)[11] & 3) == 0) _destroyUnpaired(process.Dummy);
    }

    /// <summary>Host가 살아 있을 동안 잔여 client Form을 정리한다.</summary>
    public void Dispose()
    {
        // 각 삭제가 조회 표를 바꾸므로 현재 첫 항목을 다시 찾는다.
        while (_processes.Count != 0) _rendering.Host.Kill(_processes.First().Value, ClientKill);
    }
}
