// checkpoint 뒤 같은 실제 Editor Session에 Devastation 상태·소환·트리즌·힐·직접 피해와 주문 장치를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Editor 설치 UI의 실제 Devastation 준비를 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>완료된 checkpoint의 같은 실제 Session에 상태·소환·트리즌·힐·직접 피해와 주문 본체를 순서대로 설치한다.</summary>
    /// <remarks>사용법은 Editor 설치 UI의 첫 준비 단계에서 호출한다. 현재 Session의 실제 장치를 사용하며 별도 소유자나 대리 장치를 만들지 않는다.</remarks>
    public void PrepareNativeDevastationWorld()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("Devastation 준비의 실제 Session 미설치");
        if (_missionRuntime is null || !ReferenceEquals(_gameplay.RequireSession(), session)
            || !session.EditorCheckpointReady || session.EditorCheckpointRunning || !session.EditorWorldLoaded)
            throw new InvalidOperationException("Devastation 준비의 같은 완료 checkpoint와 Runtime 필요");
        // 원문은 중복 정기를 먼저 거부하고 상태 주문보다 효과 TYPE와 음향을 먼저 준비한다.
        session.EnsureDevastationNotConnected();
        var audio = _missionAudio ?? throw new InvalidOperationException("Devastation 준비의 실제 장기 음향 미설치");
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
}
