using Netstorm.Client.Display;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 실제 COL·SHP·위치 음향과 8비트 타원을 같은 Session에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>실제 화면과 색 장치를 EvilRay Form보다 오래 유지한다.</summary>
public sealed class HostMissionEvilRay : IDisposable
{
    /// <summary>같은 Host와 현재 TYPE를 소유하는 세션이다.</summary>
    private readonly HostSession _session;
    /// <summary>현재 실제 8비트 출력 표면이다.</summary>
    private readonly Screen _screen;
    /// <summary>실제 월드 화면의 준비 상태다.</summary>
    private readonly Func<bool> _viewBound;
    /// <summary>같은 실제 세 색 메모리다.</summary>
    private readonly FieryTailFramePalette _palette = new();
    /// <summary>원문 고정 pane의 현재 반개방 영역이다.</summary>
    private ScreenRect _clip;
    /// <summary>반납 뒤 재사용을 막는다.</summary>
    private bool _disposed;
    /// <summary>같은 COL·시각·카메라·실제 화면/음향으로 장치를 설치한다.</summary>
    public HostMissionEvilRay(HostSession session, HostStartupScene startup, Screen screen, DirtyRegions dirty, Func<bool> viewBound, HostMissionAudio audio, IReadOnlyList<RiftTypeDefinition> definitions, FieryTailFrameState frame)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(startup); ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(dirty); ArgumentNullException.ThrowIfNull(viewBound); ArgumentNullException.ThrowIfNull(audio); ArgumentNullException.ThrowIfNull(definitions); ArgumentNullException.ThrowIfNull(frame);
        _session = session; _screen = screen; _viewBound = viewBound;
        session.BuildEvilRayWorldDevices(frame, _palette, new()
        {
            Lifetime = new()
            {
                Reserve = bytes => bytes is 1200 or 8 ? true : throw new InvalidOperationException("EvilRay 실제 확보량 오류"), CreatePalette = () => 4,
                BuildPalette = token =>
                {
                    if (token != 4) throw new InvalidOperationException("EvilRay 실제 공유 색 토큰 오류"); var logical = new uint[256];
                    // 현재 실제 COL의 RGBX 순서로 공유 세 색을 구성한다.
                    for (int index = 0; index < logical.Length; index++) { PaletteColor color = startup.Palette.Color((byte)index); logical[index] = color.Red | ((uint)color.Green << 8) | ((uint)color.Blue << 16); }
                    uint[] colors = ParticleGradients.EvilRay(logical); _palette.Count = colors.Length; _palette.Readable = colors;
                },
                Assertion = session.EvilRayAssertion,
            },
            Frame = new()
            {
                ShapeWidth = session.EvilRayShapeWidth, SoundId = (sid, end) => audio.EvilRaySoundId(session, definitions, sid, end), Sound = audio.PlayEffectTokenAt,
                Invalidate = rect => dirty.Add(new(rect.Left, rect.Top, rect.Right, rect.Bottom)), Assertion = session.EvilRayAssertion,
                Clip = (left, top, right, bottom) => { if (!_viewBound()) throw new InvalidOperationException("EvilRay 실제 타원 표면 미연결"); _clip = new(left, top, unchecked(right + 1), unchecked(bottom + 1)); },
                Circle = DrawCircle,
            },
            Release = _ => { }, // 실제 배열과 공통 등록·Kernel이 소유권을 반납한다.
        });
    }
    /// <summary>다른 dirty clip 대신 원문 고정 pane에서 현재 실제 타원을 그린다.</summary>
    private void DrawCircle(EvilRayCircle circle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); _ = _session.WorldEvilRay; if (!_viewBound()) throw new InvalidOperationException("EvilRay 실제 타원 표면 미연결");
        byte[] pixels = _screen.Lock(); try { VfxEllipse.Draw(pixels, _screen.Pitch, _screen.Height, _clip, new(circle.X, circle.Y), circle.Radius, unchecked(circle.Radius - 1), circle.Color); } finally { _screen.Unlock(); }
    }
    /// <summary>실제 Form을 먼저 반납하고 색 메모리를 비운다.</summary>
    public void Dispose()
    {
        if (_disposed) return; _session.ReleaseEvilRayWorld(); _palette.Readable = ReadOnlyMemory<uint>.Empty; _palette.Count = 0; _disposed = true;
    }
}
