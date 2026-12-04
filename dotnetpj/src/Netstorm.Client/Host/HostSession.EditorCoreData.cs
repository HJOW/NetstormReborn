using Netstorm.Core.Original;

// 기존 Fort의 실제 CoreData reader를 현재 Session/장기 Client 자료에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>기존 Editor World 직전의 CoreData 읽기와 현재 부분 효과 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>자연 post/editor 반환은 같은 본체가 판정하고, 선택된 무결성 불일치는 실제 PatchDiagnostic에 현재 sample을 쓴다.</summary>
    public void ReadExistingFortCoreData(uint slot, UIntBox? seed, bool minimum = false, Action? refreshRank = null)
    {
        RequireNativeFortStreamLifetime();
        FortCoreDataLoad.Load(Templates, slot, minimum, new()
        {
            World = WorldGlobals, Player = MissionPlayer, Core = Gameplay.CoreData, LoadingDepth = _islandLoadingDepth,
            Metamap = () => OwnerMode.Challenge,
            Seed = () => seed ?? throw new InvalidOperationException("Fort CoreData 현재 seed 미연결"),
            DepthChanged = SetWorldLoadingDepth,
            Assertion = (expression, file, line) => throw new InvalidOperationException($"Fort CoreData 원문 진단:{expression} {file}:{line}"),
            RefreshRank = refreshRank,
            InvalidData = () => Gameplay.PatchDiagnostic.Value = PriestState.Regen.Patch.ReadSample(),
        });
    }
}
