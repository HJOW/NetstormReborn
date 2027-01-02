using Netstorm.Client.Display;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 실제 현재 캡처·카메라·8비트 표면을 같은 Host의 Dissolve18에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignParticles의 Dissolve 외부 장치를 소유한다. Host/Form/Kernel은 같은 HostSession이 소유한다.</summary>
public sealed class HostMissionDissolve : IDisposable
{
    /// <summary>같은 공장·감시 쌍·전체 가상 삭제를 가진 실제 세션이다.</summary>
    private readonly HostSession _session;
    /// <summary>실제 clip/pitch를 읽는 같은 논리 표면이다.</summary>
    private readonly Screen _screen;
    /// <summary>실제 월드 카메라/viewport 설치 여부다.</summary>
    private readonly Func<bool> _viewBound;
    /// <summary>이미 반납한 장치의 재사용을 막는다.</summary>
    private bool _disposed;
    /// <summary>다른 표시와 같은 준비 위치에서 현재 시각/카메라를 공급한다.</summary>
    public ShrapnelFrameState FrameState { get; }

    /// <summary>생성/입자 계산은 같은 실제 Host에 맡기고 현재 캡처·dirty·픽셀만 공급한다.</summary>
    /// <param name="session">실제 Host/공장/삭제를 가진 세션이다.</param>
    /// <param name="screen">현재 clip/표면을 가진 논리 화면이다.</param>
    /// <param name="capture">현재 원본 bitmap을 캡처하는 실제 장치다.</param>
    /// <param name="dirty">현재 dirty 큐다.</param>
    /// <param name="viewBound">실제 카메라/viewport 설치 여부다.</param>
    /// <param name="frame">파편과 같은 현재 시각/카메라/배율이다.</param>
    public HostMissionDissolve(HostSession session, Screen screen, RawShapeToBuffer capture, DirtyRegions dirty, Func<bool> viewBound, ShrapnelFrameState frame)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(dirty); ArgumentNullException.ThrowIfNull(viewBound); ArgumentNullException.ThrowIfNull(frame);
        _session = session; _screen = screen; _viewBound = viewBound; FrameState = frame;
        session.BuildDissolveWorldDevices(FrameState, new DissolveSystemHooks
        {
            Lifetime = new()
            {
                // 원본 분해 래퍼의 실제 확보량은 120바이트뿐이다.
                Reserve = bytes => bytes == 120 ? true : throw new InvalidOperationException("분해 실제 객체 확보량 오류"),
                Capture = sid => { if (!_viewBound()) throw new InvalidOperationException("분해 실제 카메라/월드viewport 미연결(R5)"); return capture.Capture(sid); },
            },
            Frame = new()
            {
                // 원본 DissolveHooks의 frame.reserve는 new0 성공 경로라 어떤 값도 허용한다.
                Reserve = static _ => true,
                Release = static _ => { }, // 실제 관리 입자/작업 배열은 원문 수명 본체가 반납한다.
                Invalidate = rect => dirty.Add(new(rect.Left, rect.Top, rect.Right, rect.Bottom)), Pixel = Draw,
            },
            Release = static _ => { }, // 실제 bitmap/입자/객체의 소유권은 본체/Kernel에 있다.
        });
    }

    /// <summary>현재 clip 밖은 생략하며 clip 안인데 물리 표면 밖이면 원문 장치 불일치를 거부한다.</summary>
    /// <param name="pixel">현재 캡처 색 요청이다.</param>
    public void Draw(ShrapnelPixel pixel)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_viewBound()) throw new InvalidOperationException("분해 실제 픽셀 표면/월드viewport 미연결(R5)");
        ScreenRect clip = _screen.Clip;
        // 현재 clip 범위 밖의 픽셀은 원본처럼 쓰지 않는다.
        if (pixel.X < clip.Left || pixel.X >= clip.Right || pixel.Y < clip.Top || pixel.Y >= clip.Bottom) return;
        if (pixel.X < 0 || pixel.X >= _screen.Pitch || pixel.Y < 0 || pixel.Y >= _screen.Height) throw new ArgumentOutOfRangeException(nameof(pixel), "분해 실제 clip/표면 경계 불일치");
        byte[] pixels = _screen.Lock(); try { pixels[pixel.Y * _screen.Pitch + pixel.X] = unchecked((byte)pixel.Color); } finally { _screen.Unlock(); }
    }

    /// <summary>같은 Host의 분해를 표시 목록/장치가 남아 있을 때 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return; _session.ReleaseDissolveWorld(); _disposed = true;
    }
}
