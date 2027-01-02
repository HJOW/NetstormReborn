// 실제 섬 피격의 벽 시계·메시지 제거·우선순위1 소리·Tell를 같은 장기 UI에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession/ClientServices의 일반 피해 외부 장치를 현재 Game 소유자에서 빌린다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>준비만 수행하며 경고·음향·시계를 미리 실행하거나 게임값을 초기화하지 않는다.</summary>
    private void BindNativeGeneralDamageWorld(HostSession session)
    {
        var warnings = NativeWarnings;
        var audio = _missionAudio ?? throw new InvalidOperationException("일반 피해 실제 경고 음향 없음");
        var input = _menuInput ?? throw new InvalidOperationException("일반 피해 실제 Tell 없음");
        session.BuildGeneralDamageWorldDevices(() => _clock.NowSeconds, () => warnings.Remove(12, 0, 0),
            () => audio.PlayAmbient("islandUnderAttack.wav", 0, 0, 0, 1, 0), () =>
            {
                // 21차 캠페인은 적이 신전에 닿을 때마다 안내 창이 열리지 않게 소리만 낸다. 2026-12-29 DN 2.495
                if (session.KeepIsland is null) input.ShowTell("islandUnderAttack");
            });
    }
}
