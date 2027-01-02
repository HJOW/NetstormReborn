// cpppj/src/o/LightningVisualSystem.cpp의 실제 Host/Kernel·공통 표시 등록과 빔 수명을 연결한다.
namespace Netstorm.Core.Original;

/// <summary>소유권이 pending에서 실제 Kernel로 한 번 이동하는 process19다.</summary>
public sealed class LightningVisualProcess : SquidProcess
{
    /// <summary>프로세스보다 오래 살아 있는 동일 표시 관리자다.</summary>
    private readonly LightningVisualSystem _system;
    /// <summary>등록·경로·전체 입자와 시각의 단일 저장소다.</summary>
    public LightningFrameFields Fields { get; } = new();
    /// <summary>파생 초기화 완료 뒤에만 Frame/Draw/삭제 통지를 허용한다.</summary>
    internal bool Ready;
    /// <summary>실제 생성/부착은 관리자의 Add가 실행한다.</summary>
    public LightningVisualProcess(LightningVisualSystem system) => _system = system ?? throw new ArgumentNullException(nameof(system));
    /// <summary>별도 시계 없이 같은 Kernel에서 현재 프레임을 실행한다.</summary>
    public override void RunFrame() => _system.Run(this);
    /// <summary>입자 반납 전에 공통 삭제 영역을 무효화한다.</summary>
    public override void OnFormDestroy(uint flags) => _system.Removing(this);
    /// <summary>같은 공통 kind3 목록이 실제 선 출력을 요청한다.</summary>
    public void Draw() => _system.Draw(this);
    /// <summary>Kernel이 경로·입자·등록·조회 수명을 원문 순서로 반납한다.</summary>
    public override void Dispose() => _system.Destroy(this);
}
/// <summary>현재 메모리·실제 선 출력·중심·음향의 외부 장치다.</summary>
public sealed class LightningSystemHooks
{
    /// <summary>입자/공유 색/경로의 확보 경계다.</summary>
    public LightningLifetimeHooks Lifetime { get; set; } = new();
    /// <summary>dirty/선/파일명 소리 경계이며 삭제는 관리자가 실제 Host에 연결한다.</summary>
    public LightningFrameHooks Frame { get; set; } = new();
    /// <summary>같은 월드의 현재004adea0 발자국 중심 조회다.</summary>
    public Func<int, (float X, float Y)>? Center { get; set; }
    /// <summary>반납 순서를 관측하며 예외나 수명 변경을 일으키지 않는다.</summary>
    public Action<LightningRelease>? Release { get; set; }
}
/// <summary>같은 공통 목록·Host·Kernel·게임 난수로 빔을 생성/진행/반납한다.</summary>
public sealed class LightningVisualSystem : IDisposable
{
    /// <summary>실패/종료 정리에 필요한 실제 client Form 삭제 권한이다.</summary>
    private const uint ClientKill = 0x10;
    /// <summary>다른 효과와 공유하는 현재 표시 목록/Host다.</summary>
    private readonly RenderProcessSystem _rendering;
    /// <summary>게임 계산과 공유하는 현재 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>같은 현재 게임 시각·카메라·배율이다.</summary>
    private readonly LightningFrameState _frame;
    /// <summary>출력 장치 함수 사본이다.</summary>
    private readonly LightningFrameHooks _frameHooks;
    /// <summary>실제 반납 순서 관측 함수 사본이다.</summary>
    private readonly Action<LightningRelease> _release;
    /// <summary>공통 배율을 경로 생성 시점에 읽는 같은 owner다.</summary>
    private readonly LightningPathState _pathState = new();
    /// <summary>현재 풀/난수/중심의 실제 경로 본체다.</summary>
    private readonly RawLightningPath _path;
    /// <summary>등록/생성/공유 색/반납의 실제 본체다.</summary>
    private readonly RawLightningLifetime _lifetime;
    /// <summary>실제 소유권과 별개로 현재 살아 있는 프로세스만 조회한다.</summary>
    private readonly Dictionary<uint, LightningVisualProcess> _processes = [];
    /// <summary>Host 부착 전 객체의 단독 소유권이다.</summary>
    private LightningVisualProcess? _pending;
    /// <summary>생성 콜백의 중첩 Add를 거부한다.</summary>
    private bool _creating;
    /// <summary>반납 뒤 저장된 외부 관리자를 다시 쓰지 못하게 한다.</summary>
    private bool _disposed;
    /// <summary>현재 같은 공통 목록이며 별도 배열을 만들지 않는다.</summary>
    public RenderProcessSystem Rendering => _rendering;
    /// <summary>다른 효과를 제외한 현재 process19 개수다.</summary>
    public int Size => _processes.Count;
    /// <summary>이 표시 장치가 만든 효과인지다. 3D 화면이 광선을 가려낼 때 쓴다. 2027-01-02 threepj TP-2에서 추가했다.</summary>
    public bool Contains(uint token) => _processes.ContainsKey(token);
    /// <summary>원본 생성/프레임과 실제 장치를 같은 월드에 연결하고 누락을 생성 전에 거부한다.</summary>
    public LightningVisualSystem(RenderProcessSystem rendering, GameRandom random, LightningLifetimeState lifetime, LightningFrameState frame, LightningSystemHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(rendering); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(lifetime); ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(hooks);
        _rendering = rendering; _random = random; _frame = frame; _frameHooks = hooks.Frame.Copy(); _release = hooks.Release ?? throw new ArgumentException("빔 실제 반납 경계 누락");
        _path = new(rendering.Pool, random, _pathState, hooks.Center ?? throw new ArgumentException("빔 실제 중심 조회 누락")); _lifetime = new(rendering.Pool, rendering.Registry, _path, lifetime, hooks.Lifetime);
        CheckScale(); _ = new RawLightningFrame(rendering.Pool, random, _path, frame, FrameHooks(null));
    }
    /// <summary>서로 다른 표시/프레임 배율은 실행하지 않고 경로에 현재 값을 전달한다.</summary>
    private void CheckScale()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_frame.PixelScaleX != _rendering.State.ScaleX || _frame.PixelScaleY != _rendering.State.ScaleY) throw new InvalidOperationException("빔 공통 표시 배율 불일치");
        _pathState.ScaleX = _frame.PixelScaleX; _pathState.ScaleY = _frame.PixelScaleY;
    }
    /// <summary>소진 순간 실제 권한 검사·종속 해제·Kernel 소멸로 이어진다.</summary>
    private LightningFrameHooks FrameHooks(LightningVisualProcess? process)
    {
        LightningFrameHooks hooks = _frameHooks.Copy(); hooks.RemoveForm = () =>
        {
            if (process is null) throw new InvalidOperationException("빔 프레임 객체 미지정"); _rendering.Host.Kill(process, 0);
        }; return hooks;
    }
    /// <summary>등록→Host 부착→현재 대상 경로 초기화→최종 ready 순서로 생성한다.</summary>
    public LightningVisualProcess Add(int parent, int target, string? sound) => AddImpl(parent, (fields, token) => _lifetime.Initialize(fields, token, parent, target, sound));
    /// <summary>실제 객체 확보 뒤 공통 등록/부착 전에 정수 픽셀을 float로 저장한다.</summary>
    public LightningVisualProcess AddAtScreen(int parent, (int X, int Y) from, (int X, int Y) to, float life, string? sound)
    {
        (float X, float Y) first = default, last = default;
        return AddImpl(parent, (fields, token) => _lifetime.InitializePoints(fields, token, parent, first, last, life, sound), () => { first = (from.X, from.Y); last = (to.X, to.Y); });
    }
    /// <summary>두 생성자에 동일한 Host/목록 소유권과 실패 정리를 적용한다.</summary>
    private LightningVisualProcess AddImpl(int parent, Action<LightningFrameFields, uint> initialize, Action? prepare = null)
    {
        if (parent == 0 || (uint)parent > 65535 || _creating) throw new ArgumentException("빔 Host 부모/중첩 생성 오류"); CheckScale(); uint token = 0; _creating = true;
        try
        {
            _pending = new(this); LightningVisualProcess process = _pending; prepare?.Invoke();
            token = _rendering.Track(process.Fields.Registration, (fields, type, source, flags) =>
            {
                if (_pending is null || !ReferenceEquals(_pending.Fields.Registration, fields)) throw new InvalidOperationException("빔 부착 객체 불일치");
                LightningVisualProcess transferring = _pending; _pending = null;
                SquidProcess attached = _rendering.Host.Attach(transferring, type, source, flags) ?? throw new InvalidOperationException("빔 실제 부모 부착 실패"); fields.Form = attached.Form(); fields.Parent = attached.Parent();
            }, process.Draw);
            _processes.Add(token, process); initialize(process.Fields, token);
            if (!_processes.ContainsKey(token)) throw new InvalidOperationException("빔 생성 중 객체 삭제"); process.Ready = true; _rendering.Ready(token); _creating = false; return process;
        }
        catch
        {
            if (_pending is not null) { _pending.Dispose(); _pending = null; }
            else if (_processes.TryGetValue(token, out LightningVisualProcess? process)) _rendering.Host.Kill(process, ClientKill);
            _creating = false; throw;
        }
    }
    /// <summary>생성 중에는 파생 필드를 읽지 않으며 자기 삭제 뒤 process를 다시 읽지 않는다.</summary>
    internal void Run(LightningVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); new RawLightningFrame(_rendering.Pool, _random, _path, _frame, FrameHooks(process)).Step(process.Fields);
    }
    /// <summary>같은 현재 연결 점을 실제 선 출력에 제출한다.</summary>
    internal void Draw(LightningVisualProcess process)
    {
        if (!process.Ready) return; CheckScale(); new RawLightningFrame(_rendering.Pool, _random, _path, _frame, FrameHooks(process)).Draw(process.Fields);
    }
    /// <summary>생성 완료 객체만 공통 삭제 영역의 실제 두 단계 정수화를 실행한다.</summary>
    internal void Removing(LightningVisualProcess process)
    {
        if (!process.Ready) return; int[] rect = RenderProcessSystem.RemovalBounds(process.Fields.Registration, _frame.CameraX, _frame.CameraY); _frameHooks.Invalidate!(rect[0], rect[1], rect[2], rect[3]);
    }
    /// <summary>실제 반납에서 버퍼/등록을 먼저 비운 뒤 현재 조회만 지운다.</summary>
    internal void Destroy(LightningVisualProcess process)
    {
        uint token = process.Fields.Registration.Token;
        if (_processes.TryGetValue(token, out LightningVisualProcess? current) && ReferenceEquals(current, process))
        {
            if (process.Fields.Registration.Slot >= 0) _lifetime.Destroy(process.Fields, 1, _release); _processes.Remove(token);
        }
        process.Ready = false; _rendering.Forget(token);
    }
    /// <summary>공통 Host가 살아 있을 때 남은 실제 client Form을 모두 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        // 각 Kill이 조회표를 변경하므로 현재 첫 항목을 매번 다시 읽는다.
        while (_processes.Count != 0) _rendering.Host.Kill(_processes.First().Value, ClientKill);
        _disposed = true;
    }
}
