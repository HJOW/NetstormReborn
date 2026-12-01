using System.Runtime.Versioning;
using Netstorm.Client.Display;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// RawCampaignParticles.cpp의 빔 공유 색·선 출력·위치 음향을 실제 같은8비트 표면에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 Session 표시 관리자보다 오래 사는 실제 색/화면/음향 장치다.</summary>
public sealed class HostMissionLightning : IDisposable
{
    /// <summary>실제 같은 Host/Form·게임 난수의 소유 세션이다.</summary>
    private readonly HostSession _session;
    /// <summary>현재 잠금/행 간격/clip의 실제8비트 화면이다.</summary>
    private readonly Screen _screen;
    /// <summary>원래 월드 viewport가 준비됐는지 읽으며 임의 전체화면으로 대체하지 않는다.</summary>
    private readonly Func<bool> _viewBound;
    /// <summary>원문의 첫 공유 색11개이며 파생 Form보다 오래 보존한다.</summary>
    private uint[] _colors = [];
    /// <summary>빔과 Streak가 함께 빌리는 실제 색 배열과 인접 메모리다.</summary>
    private readonly ParticlePaletteMemory _memory;
    /// <summary>Streak 프레임이 직접 읽는 같은 빔 색의 현재 범위다.</summary>
    public FieryTailFramePalette StreakPalette { get; } = new();
    /// <summary>빔과 Streak 최초 생성에 같은 확보·색 생성 경계를 공급한다.</summary>
    public FieryTailLifetimeHooks StreakLifetime { get; }
    /// <summary>반납 뒤 출력/생성을 거부한다.</summary>
    private bool _disposed;
    /// <summary>제품 프레임 준비와 현재 view가 갱신하는 같은 값 owner다.</summary>
    public LightningFrameState FrameState { get; } = new();
    /// <summary>현재 실제 공유 색의 읽기 전용 view다.</summary>
    public ReadOnlySpan<uint> Colors => _colors;
    /// <summary>동일 COL·현재 dirty/clip·파일명 위치 음향을 실제 본체에 공급한다.</summary>
    [SupportedOSPlatform("windows")]
    public HostMissionLightning(HostSession session, HostStartupScene startup, Screen screen, DirtyRegions dirty, Func<bool> viewBound, HostMissionAudio audio)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(startup); ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(dirty); ArgumentNullException.ThrowIfNull(viewBound); ArgumentNullException.ThrowIfNull(audio);
        _session = session; _screen = screen; _viewBound = viewBound; _memory = new();
        // 같은 실제 COL에서 빔과 Streak가 공유하는 최초 색을 만든다.
        void BuildSharedPalette(uint token)
        {
            if (token != 2) throw new InvalidOperationException("빔 실제 공유 색 토큰 오류"); var logical = new uint[256];
            // 원문의 현재256색 RGBX 순서로 최초 공유 색을 구성한다.
            for (int index = 0; index < logical.Length; index++)
            {
                PaletteColor color = startup.Palette.Color((byte)index); logical[index] = color.Red | ((uint)color.Green << 8) | ((uint)color.Blue << 16);
            }
            _colors = ParticleGradients.Lightning(logical); _memory.Assign(_colors); RefreshStreakPalette();
        }
        StreakLifetime = new() { Reserve = bytes => bytes is 2880 or 8 ? true : throw new InvalidOperationException("Streak 실제 확보량 오류"), CreatePalette = () => 2, BuildPalette = BuildSharedPalette };
        session.BuildLightningWorldDevices(FrameState, new()
        {
            Lifetime = new()
            {
                Reserve = bytes => bytes is 2880 or 8 or 64 ? true : throw new InvalidOperationException("빔 실제 확보량 오류"),
                CreatePalette = () => 2,
                BuildPalette = BuildSharedPalette,
            },
            Frame = new()
            {
                Invalidate = (left, top, right, bottom) => dirty.Add(new(left, top, right, bottom)), Line = Draw,
                Sound = (x, y, name) => { ObjectDisposedException.ThrowIf(_disposed, this); audio.PlayEffectAt(x, y, name, 0); },
            },
            Release = _ => { }, // 실제 관리배열·공통 등록·Kernel이 원문 수명 순서로 반납한다.
        });
    }
    /// <summary>출력 직전 실제 할당의 색과 인접 DWORD를 현재 상태로 다시 읽는다.</summary>
    public void RefreshStreakPalette()
    {
        ObjectDisposedException.ThrowIf(_disposed, this); if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("현재 빔 팔레트 메모리는 Windows 전용이다"); if (_memory.Count == 0) return; StreakPalette.Count = _memory.Count; StreakPalette.Readable = _memory.Snapshot();
    }
    /// <summary>현재 dirty clip의 실제8비트 선 래스터화 본체를 호출하고 잠금을 반납한다.</summary>
    public void Draw(int x1, int y1, int x2, int y2, uint color)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); _ = _session.WorldLightning;
        if (!_viewBound()) throw new InvalidOperationException("빔 실제 그리기 표면/월드viewport 미연결(R5)");
        byte[] pixels = _screen.Lock(); try { VfxLine.DrawVfxLine(pixels, _screen.Pitch, _screen.Height, _screen.Clip, new(x1, y1), new(x2, y2), color); } finally { _screen.Unlock(); }
    }
    /// <summary>같은 실제 Form을 먼저 지우고 외부 공유 색 저장소를 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return; _session.ReleaseLightningWorld(); if (OperatingSystem.IsWindows()) _memory.Dispose(); _colors = []; StreakPalette.Readable = ReadOnlyMemory<uint>.Empty; StreakPalette.Count = 0; _disposed = true;
    }
}
