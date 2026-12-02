// 실제 Game의 Editor 설치 UI가 checkpoint 뒤 여섯 준비를 원문 위치에서 부르도록 연결한다.
using Netstorm.Client.Input;

namespace Netstorm.Client.Host;

// Editor 설치 UI의 실제 여섯 준비 연결을 담는 네임스페이스다.

// 제품 Editor 설치 UI의 실제 Game 준비 부모다. 2026-12-02 H-1f1b21b3에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>여섯 준비를 같은 실제 Game의 checkpoint 뒤 장치에 연결한다.</summary>
    /// <param name="others">기존 호출 계약을 확인할 장치 묶음이다. 제품 준비는 이 묶음의 대리 장치를 실행하지 않는다.</param>
    /// <returns>원문 순서에서 각각 실제 Game 준비를 부르는 여섯 장치다.</returns>
    /// <remarks>사용법은 Editor 설치 UI 흐름에서 `session.WithEditorInstallUi`에 전달하기 전에 호출한다. Devastation의 트리즌은 여기서 설치하며 다른 주문 장치는 현재 세션 생성 시 준비한다. 2026-12-02 H-1f3a에서 첫 단계를 연결했다.</remarks>
    public HostEditorUiPreparationHooks BuildNativeEditorInstallUiDevices(HostEditorUiPreparationHooks others)
    {
        ArgumentNullException.ThrowIfNull(others);
        return new HostEditorUiPreparationHooks
        {
            Devastation = () => PrepareNativeDevastationWorld(), CarrierDrop = () => PrepareNativeCarrierDropWorld(), PriestPrayer = () => PrepareNativePriestPrayerWorld(),
            Builder = () => PrepareNativeBuilderWorld(), Placement = () => PrepareNativePlacementWorld(), Cursor = () => PrepareNativeCursorWorld(),
        };
    }

    /// <summary>같은 실제 Game 소유 설치 전 Session에서 여섯 준비와 Editor 설치 UI를 실행한다.</summary>
    /// <param name="session">같은 실제 Game 소유 설치 전 Session이다.</param>
    /// <param name="owner">같은 실제 State owner다.</param>
    /// <param name="input">같은 실제 입력 큐다.</param>
    /// <param name="effects">같은 실제 tail 효과다.</param>
    /// <param name="others">기존 호출 계약을 확인할 장치 묶음이다.</param>
    /// <param name="prepareUi">실제 UI 준비 본체다.</param>
    /// <remarks>사용법은 Editor 설치 UI 흐름에서 파일/checkpoint 뒤 호출한다. 부분 실패 접두는 Session 관문을 따른다. Devastation의 나머지 선행 장치 설치 위치와 여섯 준비 합동 복귀는 별도 확인이 필요하다.</remarks>
    public void InstallNativeEditorInstallUi(HostSession session, ClientLocalStateGlobals owner, InputQueue input, ExistingEditorAfterCheckpointEffects effects, HostEditorUiPreparationHooks others, Action prepareUi)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(effects); ArgumentNullException.ThrowIfNull(others); ArgumentNullException.ThrowIfNull(prepareUi);
        RequireNativeEditorFileSession(session);
        session.WithEditorInstallUi(owner, input, effects, BuildNativeEditorInstallUiDevices(others), prepareUi);
    }
}
