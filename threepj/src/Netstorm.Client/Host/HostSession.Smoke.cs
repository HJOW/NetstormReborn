using Netstorm.Core.Original;

// cpppj/src/client/RawCampaignParticles.cpp의 냉각 연기(SmokeVisualSystem)를 같은 세션 공통 표시·Kernel에 연결한다.
// (2026-12-24 DN 2.423 R6-01: 아이스 캐논 냉각 김. 그전에는 빈 동작이었다)
namespace Netstorm.Client.Host;

/// <summary>공통 표시·Kernel·게임 난수와 포구 좌표를 빌리는 실제 냉각 연기 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 공통 표시 목록의 냉각 연기 관리자다.</summary>
    private SmokeVisualSystem? _worldSmoke;
    /// <summary>연기 공유 색 객체(원본 005c7aa8)의 월드 수명 owner다.</summary>
    private readonly SmokeLifetimeState _worldSmokeLifetime = new();
    /// <summary>현재 세션과 부모 수명이 유효할 때 실제 냉각 연기 관리자를 반환한다.</summary>
    public SmokeVisualSystem WorldSmoke
    {
        get { RequireWorldEffectLifetime(); return _worldSmoke ?? throw new InvalidOperationException("실제 냉각 연기 표시 장치 미설치"); }
    }
    /// <summary>불꽃과 같은 현재 프레임 전역·색·출력으로 냉각 연기 관리자를 설치한다.</summary>
    /// <param name="frame">불꽃과 공유하는 현재 시각·배율·카메라다(cpppj frame_).</param>
    /// <param name="palette">연기 12색과 인접 DWORD다.</param>
    /// <param name="hooks">확보·dirty·선 출력·반납 장치다.</param>
    /// <remarks>사용법은 불꽃 설치 뒤 같은 Host에서 한 번 부른다(배율은 불꽃 설치가 공통 표시 값으로 맞춘다). 2026-12-24 DN 2.423에서 추가했다.</remarks>
    public void BuildSmokeWorldDevices(FieryTailFrameState frame, FieryTailFramePalette palette, SmokeSystemHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(palette); ArgumentNullException.ThrowIfNull(hooks); RequireWorldEffectLifetime();
        if (_worldSmoke is not null) throw new InvalidOperationException("실제 냉각 연기 중복 설치");
        _worldSmoke = new(WorldRendering, Game, _worldSmokeLifetime, frame, palette, hooks);
    }
    /// <summary>cpppj iceCooling: 현재 SHP 포구 좌표로 냉각 연기를 만들고 실제 확보 실패에만 원본 NULL을 반환한다.</summary>
    /// <param name="parent">발사한 아이스 캐논 SID다.</param>
    public SmokeVisualProcess? AddWorldCooling(ushort parent)
    {
        SmokeVisualSystem system = WorldSmoke; int[] hotspot = (_worldProjectileGeometry ?? throw new InvalidOperationException("냉각 연기의 실제 포구 좌표 장치 미설치")).Hotspot(parent);
        try { return system.AddCooling(parent, hotspot[0], hotspot[1]); } catch (OutOfMemoryException) { return null; }
    }
    /// <summary>공통 표시가 살아 있을 때 냉각 연기 Form을 먼저 반납하고 공유 색을 비운다.</summary>
    public void ReleaseSmokeWorld()
    {
        EnsureRuntimeCanRelease(); _worldSmoke?.Dispose(); _worldSmoke = null; _worldSmokeLifetime.Palette = 0;
    }
}
