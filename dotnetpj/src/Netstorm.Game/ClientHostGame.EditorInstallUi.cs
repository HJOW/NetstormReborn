// 실제 Game의 Editor 설치 UI가 checkpoint 뒤 운반물·기도·배치·커서 준비를 원문 위치에서 부르도록 연결한다.
using Netstorm.Client.Input;

namespace Netstorm.Client.Host;

// Editor 설치 UI의 제품 CarrierDrop·PriestPrayer·Placement·Cursor 연결을 담는 네임스페이스다. 2026-12-02 H-1f1b21b3에서 추가됐으며 H-1f1b21e에서 기도 단계, H-1f1b23에서 배치·커서 단계를 이었다.

// 제품 Editor 설치 UI의 실제 Game 준비 부모다. 2026-12-02 H-1f1b21b3에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>같은 여섯 준비 중 CarrierDrop·PriestPrayer·Placement·Cursor만 실제 Game 준비로 잇고 나머지 둘은 호출자가 준 장치를 그대로 둔다.</summary>
    /// <param name="others">Devastation·PriestPrayer·Builder·Placement·Cursor의 호출자 장치다.</param>
    /// <returns>CarrierDrop·PriestPrayer·Placement·Cursor 단계가 checkpoint 뒤 실제 Game 준비를 부르는 같은 여섯 장치다.</returns>
    /// <remarks>사용법은 Editor 설치 UI 흐름에서 `session.WithEditorInstallUi`에 전달하기 전에 호출한다. 원문 위치(여섯 중 둘째·셋째·다섯째·여섯째)에서 실제 Game 준비가 돌며 탐침의 명시 호출을 대신한다. 2026-12-02 H-1f1b21b3에서 추가됐으며 H-1f1b21e에서 기도 단계, H-1f1b23에서 배치·커서 단계를 이었다.</remarks>
    public HostEditorUiPreparationHooks BuildNativeEditorInstallUiDevices(HostEditorUiPreparationHooks others)
    {
        ArgumentNullException.ThrowIfNull(others);
        return new HostEditorUiPreparationHooks
        {
            Devastation = others.Devastation, CarrierDrop = () => PrepareNativeCarrierDropWorld(), PriestPrayer = () => PrepareNativePriestPrayerWorld(),
            Builder = others.Builder, Placement = () => PrepareNativePlacementWorld(), Cursor = () => PrepareNativeCursorWorld(),
        };
    }

    /// <summary>같은 실제 Game 소유 설치 전 Session에서 Editor 설치 UI를 실행한다. CarrierDrop·PriestPrayer·Placement·Cursor 단계는 실제 Game 준비를 원문 위치에서 부른다.</summary>
    /// <param name="session">같은 실제 Game 소유 설치 전 Session이다.</param>
    /// <param name="owner">같은 실제 State owner다.</param>
    /// <param name="input">같은 실제 입력 큐다.</param>
    /// <param name="effects">같은 실제 tail 효과다.</param>
    /// <param name="others">CarrierDrop·PriestPrayer·Placement·Cursor를 제외한 두 장치의 호출자 장치다.</param>
    /// <param name="prepareUi">실제 UI 준비 본체다.</param>
    /// <remarks>사용법은 Editor 설치 UI 흐름에서 파일/checkpoint 뒤 호출한다. CarrierDrop·PriestPrayer·Placement·Cursor 단계의 명시 호출 없이 네 checkpoint에서 준비·반납이 일어나며 부분 실패 접두는 Session 관문을 따른다. 2026-12-02 H-1f1b21b3에서 추가됐으며 H-1f1b21e에서 기도 단계, H-1f1b23에서 배치·커서 단계를 이었다.</remarks>
    public void InstallNativeEditorInstallUi(HostSession session, ClientLocalStateGlobals owner, InputQueue input, ExistingEditorAfterCheckpointEffects effects, HostEditorUiPreparationHooks others, Action prepareUi)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(effects); ArgumentNullException.ThrowIfNull(others); ArgumentNullException.ThrowIfNull(prepareUi);
        RequireNativeEditorFileSession(session);
        session.WithEditorInstallUi(owner, input, effects, BuildNativeEditorInstallUiDevices(others), prepareUi);
    }
}
