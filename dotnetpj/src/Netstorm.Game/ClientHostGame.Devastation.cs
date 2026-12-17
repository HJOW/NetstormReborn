// checkpoint 뒤 같은 실제 Editor Session에 Devastation 상태·소환·트리즌·힐·직접 피해와 주문 장치를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Editor 설치 UI의 실제 Devastation 준비를 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>완료된 Editor 또는 실행 중인 일반 전투 범위의 같은 Session에 상태·소환·트리즌·힐·직접 피해와 주문 본체를 설치한다.</summary>
    /// <remarks>사용법은 Editor 설치 UI의 첫 준비 단계에서 호출한다. 현재 Session의 실제 장치를 사용하며 별도 소유자나 대리 장치를 만들지 않는다.</remarks>
    public void PrepareNativeDevastationWorld()
    {
        BindNativeDevastationWorld(RequireNativeWorldModulePreparation("Devastation"));
    }

    /// <summary>같은 실제 Session에 Devastation 주문 장치를 원문 순서로 설치한다.</summary>
    /// <param name="session">실제 WorldEffect 수명과 장기 음향이 준비된 같은 Game Session이다.</param>
    /// <remarks>2026-12-17 2.218에서 미션 제품 세션이 Runtime 공개 전에 같은 설치 본체를 공유하도록 분리했다. 실패 시 같은 세션의 부분 주문 장치만 되돌리고 원래 오류를 전달한다.</remarks>
    private void BindNativeDevastationWorld(HostSession session)
    {
        // 원문은 중복 정기를 먼저 거부하고 상태 주문보다 효과 TYPE와 음향을 먼저 준비한다.
        session.EnsureDevastationNotConnected();
        var audio = _missionAudio ?? throw new InvalidOperationException("Devastation 준비의 실제 장기 음향 미설치");
        try
        {
            audio.PrepareBombEffectTypes(session, AssetTables.Definitions);
            // 현재 Native 상태·타이머와 실제 공간·플레어·펜스 및 진단을 연결한다.
            session.BuildBombStatusWorldDevices((expression, file, line) => WriteNativeDiagnosticLog(29, $"{expression} {file}:{line:x}"));
            // 같은 장기 음향의 벽시계와 현재 비행 장치를 소환 주문에 연결한다.
            audio.BindBombSummons(session);
            // 원본 준비 순서대로 소환 다음에 트리즌과 힐·하드너를 설치한다.
            session.BuildBombTreasonWorldDevices();
            session.BuildBombHealingWorldDevices();
            // 같은 장기 음향과 현재 피해/빔 장치를 직접 피해 주문에 연결한다.
            session.BuildBombStrikeWorldDevices((x, y) => audio.PlayEffectAt(x, y, "thunderCrack.wav", 0));
            // 같은 현재 검색·폭발과 비용을 원문 순서로 준비한다.
            session.BuildBombTargetWorldDevices();
            session.BuildBombActivationWorldDevices();
            // Kernel 진단 안쪽에 실제 장기 주문 정기를 합성한다.
            session.BuildBombRegularWorldDevices();
            // 정기 뒤 실제 현재 효과 수신과 장기 음향을 연결한다.
            audio.BindBombEffectWorld(session, AssetTables.Definitions);
            // 원문처럼 효과 수신까지 준비한 뒤 같은 피해·공간·음향의 Meltdown을 연결한다.
            audio.BindMeltdownWorld(session);
        }
        catch
        {
            // 부분 설치는 전체 재준비가 필요하므로 같은 세션의 주문 장치만 되돌리고 원본 오류를 그대로 전달한다.
            session.ReleaseNativeDevastationWorld();
            throw;
        }
    }
}
