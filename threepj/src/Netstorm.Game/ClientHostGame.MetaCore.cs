// State19의 Fort Core 읽기를 같은 Game의 현재 전역에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>cpppj/src/client/UberMeta.inc의 메타 Fort Core 읽기 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Template 슬롯의 Core를 같은 Player·Core·중첩 깊이와 현재 모드로 읽는다.</summary>
    /// <param name="owner">현재 Template 슬롯이다.</param>
    /// <param name="minimum">비영이면 원문 최소 병합을 적용한다.</param>
    public void ReadNativeMetaFortCore(uint owner, uint minimum)
    {
        var storage = _surfaceGlobals.Storage;
        FortCoreDataLoad.Load(_stateResources.Templates, owner, minimum != 0, new()
        {
            World = _gameplay.World, Player = _gameplay.Player, Core = _gameplay.CoreData,
            LoadingDepth = storage.LoadingDepthBox, Metamap = () => storage.OwnerMode.Challenge,
            Seed = () => _stateResources.FortCoreSeed, Assertion = storage.AssertDisplay,
            RefreshRank = RefreshNativeChatRankPrefix,
            InvalidData = () => _gameplay.PatchDiagnostic.Value = _gameplay.PatchSample.Value,
        });
    }
}
