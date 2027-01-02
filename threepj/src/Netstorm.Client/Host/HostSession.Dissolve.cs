using Netstorm.Core.Original;

// 같은 월드의 공장·Pop·감시 쌍·전체 가상 삭제로 실제 Dissolve 표현을 조립한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession/RawCampaignParticles의 Dissolve18을 같은 Host 수명에 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>다른 효과와 같은 등록 목록/Kernel이 소유하는 현재 Dissolve 시스템이다.</summary>
    private DissolveVisualSystem? _worldDissolve;
    /// <summary>설치/반납 전후를 구별하는 실제 Dissolve 조회기다.</summary>
    public DissolveVisualSystem WorldDissolve => _worldDissolve ?? throw new InvalidOperationException("호스트 실제 분해 미연결");

    /// <summary>외부 캡처/표시만 빌리고 생성·공간·감시·반납은 같은 실제 월드 몸체로 고정한다.</summary>
    /// <param name="frame">같은 현재 시각/카메라/배율이다.</param>
    /// <param name="devices">같은 실제 월드 경계의 함수다.</param>
    /// <returns>같은 Host에 설치한 실제 Dissolve 시스템이다.</returns>
    public DissolveVisualSystem BuildDissolveWorldDevices(FieryTailFrameState frame, DissolveSystemHooks devices)
    {
        ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(devices);
        if (_worldDissolve is not null) throw new InvalidOperationException("호스트 실제 분해 중복 설치");
        PlayerWorldHooks world = BindLivePlayerWorld(); RenderProcessSystem rendering = WorldRendering;
        RawDependFormHost dependencies = _worldDependencies ?? BuildDependencyWorldDevices();
        DissolveLifetimeHooks lifetime = devices.Lifetime.Copy();
        lifetime.Create = world.Create; lifetime.Pop = PopWorldObject;
        lifetime.Depend = (form, dummy) => { _ = dependencies.Create(form, dummy); };
        var actual = new DissolveSystemHooks
        {
            Lifetime = lifetime, Frame = devices.Frame.Copy(), Release = devices.Release,
            DestroyUnpaired = sid => DestroyWorldObject(sid, 0),
        };
        var system = new DissolveVisualSystem(rendering, Game, frame, actual); _worldDissolve = system; return system;
    }

    /// <summary>같은 프레임에서 준비한 시각/카메라를 사용하고 실제 확보 실패만 원본 null로 바꾼다.</summary>
    /// <param name="source">현재 source SID다.</param>
    /// <param name="first">분해 기준 첫 점이다.</param>
    /// <param name="second">분해 기준 둘째 점이다.</param>
    /// <param name="xOriented">x 방향 여부다.</param>
    /// <returns>생성한 분해 프로세스 또는 120바이트 확보 실패의 null이다.</returns>
    public DissolveVisualProcess? AddWorldDissolve(Sid source, Sid first, Sid second, int xOriented)
    {
        DissolveVisualSystem system = WorldDissolve;
        try { return system.Add(source, first, second, xOriented); }
        catch (OutOfMemoryException) { return null; }
    }

    /// <summary>공통 표시 목록과 빌린 장치가 남아 있을 때 같은 분해 Form을 먼저 반납한다.</summary>
    public void ReleaseDissolveWorld()
    {
        EnsureRuntimeCanRelease(); _worldDissolve?.Dispose(); _worldDissolve = null;
    }
}
