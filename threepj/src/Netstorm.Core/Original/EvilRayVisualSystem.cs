// EvilRay 원문 수명과 프레임을 같은 공통 표시·Host·Kernel에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>실제 Host가 소유하거나 부모0 표시로 유지하는 EvilRay 프로세스다.</summary>
public sealed class EvilRayVisualProcess : SquidProcess
{
    /// <summary>이 프로세스보다 오래 살아 있는 실제 관리자다.</summary>
    private readonly EvilRayVisualSystem _system;
    /// <summary>표시·입자·시간의 단일 현재 저장소다.</summary>
    public EvilRayFields Fields { get; } = new();
    /// <summary>파생 초기화가 끝난 뒤 실행과 출력을 허용한다.</summary>
    internal bool Ready;
    /// <summary>실제 생성과 부착은 관리자의 Add에서 수행한다.</summary>
    public EvilRayVisualProcess(EvilRayVisualSystem system) => _system = system ?? throw new ArgumentNullException(nameof(system));
    /// <summary>같은 Kernel의 현재 시각으로 원문 프레임을 실행한다.</summary>
    public override void RunFrame() => _system.Run(this);
    /// <summary>Form 삭제 앞에 현재 영역을 무효화한다.</summary>
    public override void OnFormDestroy(uint flags) => _system.Removing(this);
    /// <summary>원문 mode를 중단 본체에 전달한다.</summary>
    public override void Notify(uint ev, uint info, uint value) => _system.Notify(this, ev);
    /// <summary>공통 표시가 현재 입자와 색을 출력한다.</summary>
    public void Draw() => _system.Draw(this);
    /// <summary>입자·등록·조회 수명을 원문 순서로 반납한다.</summary>
    public override void Dispose() => _system.Destroy(this);
}

/// <summary>실제 확보·프레임 장치와 반납 관찰자다.</summary>
public sealed class EvilRaySystemHooks
{
    /// <summary>현재 입자 및 공유 색 확보 경계다.</summary>
    public EvilRayLifetimeHooks Lifetime { get; set; } = new();
    /// <summary>현재 화면·음향·메타데이터 경계다.</summary>
    public EvilRayFrameHooks Frame { get; set; } = new();
    /// <summary>실제 입자와 객체 반납을 관찰한다.</summary>
    public Action<EvilRayRelease>? Release { get; set; }
}

/// <summary>같은 공통 목록과 Host에 EvilRay 표시 수명을 유지한다.</summary>
public sealed class EvilRayVisualSystem : IDisposable
{
    /// <summary>생성 실패와 월드 반납의 실제 client Form 삭제 권한이다.</summary>
    private const uint ClientKill = 0x10;
    /// <summary>공유 목록과 실제 Host다.</summary>
    private readonly RenderProcessSystem _rendering;
    /// <summary>현재 게임 시계와 카메라다.</summary>
    private readonly FieryTailFrameState _frame;
    /// <summary>현재 공유 색 메모리다.</summary>
    private readonly FieryTailFramePalette _palette;
    /// <summary>선택된 프레임 장치의 사본이다.</summary>
    private readonly EvilRayFrameHooks _frameHooks;
    /// <summary>원문 반납 순서 관찰자다.</summary>
    private readonly Action<EvilRayRelease> _release;
    /// <summary>같은 등록과 현재 전역의 원문 수명 본체다.</summary>
    private readonly RawEvilRayLifetime _lifetime;
    /// <summary>현재 표시 토큰별 실제 프로세스다.</summary>
    private readonly Dictionary<uint, EvilRayVisualProcess> _processes = new();
    /// <summary>부모0은 Kernel에 부착하지 않고 표시로 소유한다.</summary>
    private readonly HashSet<EvilRayVisualProcess> _unattached = new();
    /// <summary>Host에 넘기기 전의 단일 임시 프로세스다.</summary>
    private EvilRayVisualProcess? _pending;
    /// <summary>생성 콜백에서 중첩 생성을 거부한다.</summary>
    private bool _creating;
    /// <summary>반납한 관리자 재사용을 거부한다.</summary>
    private bool _disposed;
    /// <summary>현재 이 관리자에 속한 표시 수다.</summary>
    public int Size => _processes.Count;
    /// <summary>이 표시 장치가 만든 효과인지다. 3D 화면이 광선을 가려낼 때 쓴다. 2027-01-02 threepj TP-2에서 추가했다.</summary>
    public bool Contains(uint token) => _processes.ContainsKey(token);
    /// <summary>같은 공통 풀·배율과 반납 관찰자를 확인한다.</summary>
    public EvilRayVisualSystem(RenderProcessSystem rendering, EvilRayLifetimeState lifetime, FieryTailFrameState frame, FieryTailFramePalette palette, EvilRaySystemHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(rendering); ArgumentNullException.ThrowIfNull(lifetime); ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(palette); ArgumentNullException.ThrowIfNull(hooks);
        _rendering = rendering; _frame = frame; _palette = palette; _frameHooks = hooks.Frame with { }; _release = hooks.Release ?? throw new ArgumentException("EvilRay 반납 관찰 장치 미연결");
        _lifetime = new(rendering.Pool, rendering.Registry, lifetime, hooks.Lifetime); CheckScale();
    }
    /// <summary>원본 공통 배율이 달라졌거나 관리자 수명이 끝나면 거부한다.</summary>
    private void CheckScale()
    {
        ObjectDisposedException.ThrowIf(_disposed, this); if (_frame.PixelScaleX != _rendering.State.ScaleX || _frame.PixelScaleY != _rendering.State.ScaleY) throw new InvalidOperationException("EvilRay 공통 표시 배율 불일치");
    }
    /// <summary>공통 등록·부착·파생 초기화·표시 공개 순서로 생성한다.</summary>
    public EvilRayVisualProcess Add(int parent)
    {
        if ((uint)parent > 65535 || _creating) throw new ArgumentException("EvilRay 부모/중첩 생성 오류"); CheckScale(); uint token = 0; _creating = true;
        try
        {
            _pending = new(this); EvilRayVisualProcess process = _pending;
            token = _rendering.Track(process.Fields.Registration, (fields, type, source, flags) =>
            {
                if (_pending is null || !ReferenceEquals(_pending.Fields.Registration, fields)) throw new InvalidOperationException("EvilRay 부착 객체 불일치");
                EvilRayVisualProcess transferring = _pending; _pending = null; SquidProcess attached = _rendering.Host.Attach(transferring, type, source, flags) ?? throw new InvalidOperationException("EvilRay 실제 Host 부착 실패"); fields.Form = attached.Form(); fields.Parent = attached.Parent();
            }, process.Draw);
            _processes.Add(token, process); _lifetime.Initialize(process.Fields, token, parent);
            if (!_processes.ContainsKey(token)) throw new InvalidOperationException("EvilRay 생성 중 객체 삭제"); process.Ready = true; _rendering.Ready(token);
            if (_pending is not null) { _unattached.Add(_pending); _pending = null; } _creating = false; return process;
        }
        catch
        {
            if (_pending is not null) { _pending.Dispose(); _pending = null; }
            else if (_processes.TryGetValue(token, out EvilRayVisualProcess? process)) _rendering.Host.Kill(process, ClientKill);
            _creating = false; throw;
        }
    }
    /// <summary>현재 프로세스의 실제 자기 삭제를 프레임에 연결한다.</summary>
    private EvilRayFrameHooks FrameHooks(EvilRayVisualProcess process) => _frameHooks with { Kill = flags => _rendering.Host.Kill(process, flags) };
    /// <summary>준비된 프로세스의 현재 프레임을 진행한다.</summary>
    internal void Run(EvilRayVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); new RawEvilRayFrame(_rendering.Pool, _frame, _palette.Readable, FrameHooks(process)).Step(process.Fields);
    }
    /// <summary>준비된 표시가 같은 현재 색으로 타원을 제출한다.</summary>
    internal void Draw(EvilRayVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); new RawEvilRayFrame(_rendering.Pool, _frame, _palette.Readable, FrameHooks(process)).Draw(process.Fields);
    }
    /// <summary>준비된 파생만 현재 중단 통지를 처리한다.</summary>
    internal void Notify(EvilRayVisualProcess process, uint mode) { if (process.Ready) _lifetime.Stop(process.Fields, mode); }
    /// <summary>원문 삭제 영역을 현재 카메라로 무효화한다.</summary>
    internal void Removing(EvilRayVisualProcess process)
    {
        if (!process.Ready) return; int[] rect = RenderProcessSystem.RemovalBounds(process.Fields.Registration, _frame.CameraX, _frame.CameraY); (_frameHooks.Invalidate ?? throw new InvalidOperationException("EvilRay 실제 삭제 dirty 장치 미연결"))(new(rect[0], rect[1], rect[2], rect[3]));
    }
    /// <summary>입자·등록 뒤 같은 토큰과 부모0 소유를 지운다.</summary>
    internal void Destroy(EvilRayVisualProcess process)
    {
        uint token = process.Fields.Registration.Token;
        if (_processes.TryGetValue(token, out EvilRayVisualProcess? current) && ReferenceEquals(current, process))
        {
            if (process.Fields.Registration.Slot >= 0) _lifetime.Destroy(process.Fields, 1, _release); _processes.Remove(token);
        }
        _unattached.Remove(process); process.Ready = false; _rendering.Forget(token);
    }
    /// <summary>Host가 살아 있을 때 부모0 표시와 실제 Form을 모두 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        // 각 반납이 현재 조회를 바꾸므로 매번 남은 실제 객체를 다시 고른다.
        while (_processes.Count != 0)
        {
            if (_unattached.Count != 0) _unattached.First().Dispose(); else _rendering.Host.Kill(_processes.First().Value, ClientKill);
        }
        _disposed = true;
    }
}
