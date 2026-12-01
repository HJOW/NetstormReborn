using System.Buffers.Binary;
using Netstorm.Core.Original;

// 같은 실제 표시 목록과 장기 현재 TYPE·원천을 EvilRay에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>세션이 현재 실제 EvilRay 관리자의 수명을 소유한다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 공통 목록의 현재 EvilRay 관리자다.</summary>
    private EvilRayVisualSystem? _worldEvilRay;
    /// <summary>현재 세션과 같은 장기 TYPE·원천을 빌리는 색 상태다.</summary>
    private readonly EvilRayLifetimeState _worldEvilRayLifetime = new();
    /// <summary>현재 World의 실제 관리자를 반환하며 반납 뒤 거부한다.</summary>
    public EvilRayVisualSystem WorldEvilRay
    {
        get { RequireWorldEffectLifetime(); return _worldEvilRay ?? throw new InvalidOperationException("실제 EvilRay 표시 장치 미설치"); }
    }
    /// <summary>실제 시청각 장치와 같은 공통 Host·현재 TYPE/원천을 첫 생성 전에 연결한다.</summary>
    public void BuildEvilRayWorldDevices(FieryTailFrameState frame, FieryTailFramePalette palette, EvilRaySystemHooks devices)
    {
        ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(palette); ArgumentNullException.ThrowIfNull(devices); RequireWorldEffectLifetime();
        if (_worldEvilRay is not null) throw new InvalidOperationException("실제 EvilRay 표시 중복 설치");
        RenderProcessSystem rendering = WorldRendering; frame.PixelScaleX = rendering.State.ScaleX; frame.PixelScaleY = rendering.State.ScaleY;
        _worldEvilRayLifetime.SharedProcessType = GameAux.EvilRayProcessTypeBox; _worldEvilRayLifetime.SharedSource = GameAux.ParticleSourceBox;
        _worldEvilRay = new(rendering, _worldEvilRayLifetime, frame, palette, devices);
    }
    /// <summary>현재 원천의 저장 프레임을 원문 진단 뒤 실제 SHP 폭으로 조회한다.</summary>
    public short EvilRayShapeWidth(int sid)
    {
        RequireWorldEffectLifetime(); RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("EvilRay 실제 SHP 저장소 미연결");
        ReadOnlySpan<byte> raw = Pool.Slot(sid); uint type = raw[10]; int frame = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]); uint abstractValue = (uint)(raw[40] & 1);
        OriginalTypeRecord record = storage.Types[(int)type]; SquidDisplayShape shape = storage.Shapes[(int)type];
        var hooks = new RiftShapeAccessHooks
        {
            TypeNumber = view => view.Token, FrameError = storage.RecordDisplayFrameError, Assertion = storage.AssertDisplay,
            Shape = (selected, currentFrame) =>
            {
                SquidDisplayShape current = storage.Shapes[(int)selected]; if (!current.Loaded || currentFrame < 0 || currentFrame >= current.Frames.Count) throw new ArgumentOutOfRangeException(nameof(currentFrame), "EvilRay 진단 뒤 실제 SHP 범위");
                return [current.Frames[currentFrame].Width, 0];
            },
        };
        return unchecked((short)RawRiftShapeAccess.ReadFrame(new(type, record.Flags1, shape.FrameCount, shape.Loaded, record.MaxHitPoints), frame, abstractValue, hooks)[0]);
    }
    /// <summary>원문 진단을 같은 장기 Client 상세 장치에 전달한다.</summary>
    public void EvilRayAssertion(string expression, string file, uint line) => (_surfaceStorage ?? throw new InvalidOperationException("EvilRay 실제 진단 미연결")).AssertDisplay(expression, file, line);
    /// <summary>원본 확보 실패의 NULL만 소비자에게 반환한다.</summary>
    public EvilRayVisualProcess? AddWorldEvilRay(int parent)
    {
        EvilRayVisualSystem system = WorldEvilRay; try { return system.Add(parent); } catch (OutOfMemoryException) { return null; }
    }
    /// <summary>외부 시청각 장치가 살아 있을 때 실제 Form과 부모0 표시를 먼저 반납한다.</summary>
    public void ReleaseEvilRayWorld()
    {
        EnsureRuntimeCanRelease(); _worldEvilRay?.Dispose(); _worldEvilRay = null; _worldEvilRayLifetime.Palette = 0;
    }
}
