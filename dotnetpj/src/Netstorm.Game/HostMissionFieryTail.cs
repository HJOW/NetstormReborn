using System.Runtime.Versioning;
using Netstorm.Client.Display;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// RawCampaignParticles.cpp의 현재 불꽃 색과 화면을 같은 세션 표시 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>실제 불꽃 색 메모리와 빔 공유 색·화면을 세션보다 오래 유지한다.</summary>
public sealed class HostMissionFieryTail : IDisposable
{
    /// <summary>실제 Form과 공통 목록의 소유 세션이다.</summary>
    private readonly HostSession _session;
    /// <summary>독립 불꽃 색 배열과 실제 인접 DWORD의 소유자다.</summary>
    private readonly ParticlePaletteMemory _memory;
    /// <summary>불꽃 프레임이 현재 읽는 실제 색 범위다.</summary>
    private readonly FieryTailFramePalette _palette = new();
    /// <summary>냉각 연기 12색(원문 77..88)과 실제 인접 DWORD의 소유자다. 2026-12-24 DN 2.423에서 추가했다.</summary>
    private readonly ParticlePaletteMemory _smokeMemory = new();
    /// <summary>냉각 연기 프레임이 현재 읽는 실제 색 범위다. 2026-12-24 DN 2.423에서 추가했다.</summary>
    private readonly FieryTailFramePalette _smokePalette = new();
    /// <summary>같은 빔 색과 선 래스터 장치다.</summary>
    private readonly HostMissionLightning _lightning;
    /// <summary>반납 뒤 갱신과 재사용을 막는다.</summary>
    private bool _disposed;
    /// <summary>제품 프레임과 카메라가 갱신하는 같은 현재 전역이다.</summary>
    public FieryTailFrameState FrameState { get; } = new();
    /// <summary>현재 색·공통 dirty·실제 선 출력으로 두 표시 관리자를 설치한다.</summary>
    [SupportedOSPlatform("windows")]
    public HostMissionFieryTail(HostSession session, HostStartupScene startup, DirtyRegions dirty, HostMissionLightning lightning)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(startup); ArgumentNullException.ThrowIfNull(dirty); ArgumentNullException.ThrowIfNull(lightning);
        _session = session; _lightning = lightning; _memory = new();
        session.BuildFieryTailWorldDevices(FrameState, _palette, lightning.StreakPalette, new()
        {
            Lifetime = new()
            {
                Reserve = bytes => bytes is 2880 or 8 ? true : throw new InvalidOperationException("불꽃 실제 확보량 오류"), CreatePalette = () => 1,
                BuildPalette = token =>
                {
                    if (token != 1) throw new InvalidOperationException("불꽃 실제 공유 색 토큰 오류"); var logical = new uint[256];
                    // 원문의 현재256색 RGBX에서 불꽃 색 띠를 구성한다.
                    for (int index = 0; index < logical.Length; index++)
                    {
                        PaletteColor color = startup.Palette.Color((byte)index); logical[index] = color.Red | ((uint)color.Green << 8) | ((uint)color.Blue << 16);
                    }
                    _memory.Assign(ParticleGradients.FieryTail(logical)); RefreshPalettes();
                },
            },
            Frame = new() { Invalidate = rect => dirty.Add(new(rect.Left, rect.Top, rect.Right, rect.Bottom)), Line = line => lightning.Draw(line.X1, line.Y1, line.X2, line.Y2, line.Color) },
            Release = _ => { }, // 실제 관리배열과 공통 등록·Kernel이 소유권을 반납한다.
        }, lightning.StreakLifetime);
        // cpppj RawCampaignParticles::SmokeHooks처럼 같은 프레임 전역·dirty·선 출력으로 냉각 연기를 설치한다. 색은 팔레트 번호 77..88이다. (2026-12-24 DN 2.423 R6-01)
        session.BuildSmokeWorldDevices(FrameState, _smokePalette, new()
        {
            Lifetime = new()
            {
                Reserve = bytes => bytes is 4800 or 8 ? true : throw new InvalidOperationException("냉각 연기 실제 확보량 오류"), CreatePalette = () => 3,
                BuildPalette = token =>
                {
                    if (token != 3) throw new InvalidOperationException("냉각 연기 공유 색 객체 오류");
                    _smokeMemory.Assign(RawSmokeMath.BuildPalette()); RefreshPalettes();
                },
            },
            Frame = new() { Invalidate = rect => dirty.Add(new(rect.Left, rect.Top, rect.Right, rect.Bottom)), Line = line => lightning.Draw(line.X1, line.Y1, line.X2, line.Y2, line.Color) },
            Release = _ => { }, // 실제 배열과 공통 등록·Kernel이 소유권을 반납한다.
        });
    }
    /// <summary>출력 직전 두 실제 할당의 현재 인접 메모리를 다시 읽는다.</summary>
    public void RefreshPalettes()
    {
        ObjectDisposedException.ThrowIf(_disposed, this); if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("현재 불꽃 팔레트 메모리는 Windows 전용이다");
        if (_memory.Count != 0) { _palette.Count = _memory.Count; _palette.Readable = _memory.Snapshot(); }
        if (_smokeMemory.Count != 0) { _smokePalette.Count = _smokeMemory.Count; _smokePalette.Readable = _smokeMemory.Snapshot(); }
        _lightning.RefreshStreakPalette();
    }
    /// <summary>공통 Form들을 먼저 반납하고 독립 불꽃 메모리를 해제한다.</summary>
    public void Dispose()
    {
        if (_disposed) return; _session.ReleaseSmokeWorld(); _session.ReleaseFieryTailWorld(); if (OperatingSystem.IsWindows()) { _memory.Dispose(); _smokeMemory.Dispose(); } _smokePalette.Count = 0; _smokePalette.Readable = ReadOnlyMemory<uint>.Empty; _palette.Count = 0; _palette.Readable = ReadOnlyMemory<uint>.Empty; _disposed = true;
    }
}
