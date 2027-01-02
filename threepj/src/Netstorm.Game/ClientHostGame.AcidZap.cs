using Netstorm.Core.Original;

// R6 나머지 조각: 0x61 애시드 포획 수신을 실제 제품 미션 세션의 분해·가상 삭제·위치 음향에 잇는다.
namespace Netstorm.Client.Host;

/// <summary>고정 0x61 애시드 포획을 실제 장기 음향·Dissolve18·전체 가상 삭제에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 제품 세션에만 0x61 애시드 포획 본체를 설치한다.</summary>
    /// <param name="session">실제 Dissolve·가상 삭제·장기 음향이 준비된 미션 세션이다.</param>
    /// <remarks>2026-12-17 2.221에서 AcidZap 분해 입자 제품 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp ConnectAcidZap의 sound/dissolve/destroy 조립과 RawSurfaceAttack.cpp AcidState의 현재 제단·성장 TYPE 공유다.</remarks>
    private void BindNativeAcidZapWorld(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        HostMissionAudio audio = _missionAudio ?? throw new InvalidOperationException("애시드 포획의 실제 장기 음향 미설치");
        // 현재 제단·성장 중 아이스 타워 TYPE은 장기 GameAux 상자를 그대로 빌린다.
        var state = new AcidZapState
        {
            SharedAltar = _gameplay.GameAux.AltarTypeBox,
            SharedGrowingIce = _gameplay.GameAux.GrowingRainBlockerTypeBox,
        };
        session.BuildAcidZapWorldDevices(_surfaceGlobals.Storage.Types, state, new FormPacketHeader(0x61, 1, 11), new AcidZapHooks
        {
            Sound = (x, y, name, loop) =>
            {
                // 원본은 위치 음향의 반복 0만 허용한다.
                if (loop != 0) throw new InvalidOperationException("애시드 실제 위치 음향의 loop 불일치");
                audio.PlayEffectAt(x, y, name, 0);
            },
            Dissolve = (victim, first, second, orientation) => { _ = session.AddWorldDissolve(victim, first, second, orientation); },
            Destroy = (victim, flags) => { session.DestroyWorldObject(victim.Value, flags); },
        });
    }
}
