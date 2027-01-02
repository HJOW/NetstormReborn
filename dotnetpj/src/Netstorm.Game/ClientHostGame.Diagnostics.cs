// 실제 Game의 표시 진단 장치를 사용자 오류 로그에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>
/// 표시 진단 장치가 같은 Client 상세를 assertion보다 먼저 기록하게 한다.
/// 사용법: 첫 World 대여 전 <see cref="ClientSurfaceGlobals.BindDisplayDiagnostics"/>에 이 메서드를 묶으면,
/// 원문00436d20이 저장한 TYPE/프레임 상세가 있으면 WARN assertion-detail 줄 뒤에 같은 파일의 WARN assertion 줄이 남는다.
/// 2026-12-05 1.779에서 cpppj ClientMain.cpp 465행·ClientDiagnostics.cpp 26행의 LogClientDisplayAssertion 결선을
/// DN 제품 Game에 반영하려고 추가했다. 선택 창은 ErrorLog.RecordAssertion의 기존 정책을 그대로 쓴다.
/// </summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Client가 저장한 상세와 원문 assertion을 같은 오류 파일에 순서대로 기록한다.</summary>
    /// <param name="expression">원문 식이다.</param><param name="file">원문 파일이다.</param><param name="line">원문 행이다.</param>
    private void NativeDisplayAssertion(string expression, string file, uint line) =>
        ErrorLog.RecordDisplayAssertion(_gameplay.AiDebug.AssertionDetail.Value, expression, file, line);

    /// <summary>섬 목록의 원본 진단을 표시 진단으로 기록하고 계속한다. 원본도 <c>AssertDisplay</c> 뒤에 소유자 변경을 이어 간다.</summary>
    /// <param name="assertion">없는 섬 번호(<c>exists( islandId )</c>) 또는 지도 밖으로 나간 섬 경계(<c>bcr.isValid()</c>, Islandlist.cpp 676행)다.</param>
    /// <remarks>2027-01-02 2.529에서 추가했다. 전에는 예외를 던져, 시작 섬이 지도 가장자리에 닿은 스커미시에서 신전이 완공되면 게임이 꺼졌다.</remarks>
    private void RecordIslandAssertion(Netstorm.Core.Original.IslandRuntimeAssertion assertion)
    {
        bool bounds = assertion == Netstorm.Core.Original.IslandRuntimeAssertion.InvalidBounds;
        _surfaceGlobals.Storage.AssertDisplay(bounds ? "bcr.isValid()" : "exists( islandId )", "\\Ns\\O\\Islandlist.cpp", bounds ? 0x2a4u : 0x28fu);
    }
}
