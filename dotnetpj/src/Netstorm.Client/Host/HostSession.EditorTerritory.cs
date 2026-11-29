using Netstorm.Core.Original;

// 현재 Template의 실제 Territory/State를 원문 읽기·회복 본체에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>기존 Editor World 직전의120BYTE 읽기와 같은 자료의 회복이다.</summary>
public sealed partial class HostSession
{
    /// <summary>기존 World와 공유하는 같은 읽기 본체에 실제 manager/stream/깊이를 연결한다. 별도 World/Pool/섬을 만들지 않는다.</summary>
    public void ReadExistingFortTerritory(uint slot, Span<byte> output)
    {
        RequireEditorFileLifetime();
        RawFortWorldLoad.ReadTerritory(Pool.Edition, slot, output, () => _islandLoadingDepth.Value, value => _islandLoadingDepth.Value = value, new()
        {
            TemplatePresent = owner => EditorTemplateManager(owner) != 0, Territory = Templates.SelectTerritory,
            LoadingDepthChanged = SetWorldLoadingDepth,
            Assertion = reason => throw new InvalidOperationException($"Fort Territory 원문 진단:{reason}"),
        });
    }

    /// <summary>현재 owner를 읽기/쓰기/State 직전 다시 조회해 bit4를 회복한다. 실제 Write 뒤 같은 State 첫BYTE만 쓰며 Notify/저장은 후속 부모가 맡는다.</summary>
    public void RecoverEditorTerritory(Action<uint, string>? log)
    {
        RequireEditorFileLifetime();
        RawFortTerritoryRecover.RecoverFortTerritory(new()
        {
            Owner = () => MissionPlayer.TemplateOwner,
            Read = (owner, records) => ReadExistingFortTerritory(owner, records),
            Write = (owner, records) => WriteEditorTerritory(owner, records),
            StateMemory = CurrentPlayerTemplateState,
            Log = (level, text) => (log ?? throw new InvalidOperationException("Editor 지형 회복 실제 로그 미연결"))(level, text),
        });
    }
}
