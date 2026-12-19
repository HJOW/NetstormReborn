// 15차 Reset All 확정을 사용자 저장 초기화와 정상 종료에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>확인된 설정 초기화의 실제 Game 실행부다.</summary>
/// <remarks>근거: cpppj ClientMain.cpp의 ResetAllSettingsAndClose. 2026-12-19 2.289에서 추가했다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>사용자 설정·진행 파일을 초기화하고 게임을 종료한다. 파일 오류는 상위 오류 경계로 전달한다.</summary>
    private void ResetAllSettingsAndExit()
    {
        var startup = _startup ?? throw new InvalidOperationException("설정 초기화의 실제 시작 장치 없음");
        string options = startup.UserOptionsPath ?? throw new InvalidOperationException("설정 초기화에는 사용자 데이터 루트가 필요합니다");
        ResetAllSettings.Apply(Path.GetDirectoryName(options) ?? throw new InvalidOperationException("사용자 설정 폴더 경로 오류"));
        startup.BlockOptionsSave();
        Exit();
    }
}
