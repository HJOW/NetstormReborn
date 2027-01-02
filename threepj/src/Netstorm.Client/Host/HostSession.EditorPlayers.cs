using Netstorm.Core.Original;

// 기존 Editor의 실제 Player 기술 생성/내용물·장기 이름 저장소와 맵 후처리를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>CPP InstallExistingEditorPlayers의 같은 현재 World/Player/ContainedCreate 결선이다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 World 종료 뒤 owner2~8의 기술 부모를 새로 만들고 현재 TYPE를 직접 지급한다. UI 번역/서식은 도달 위치에서 요구한다.</summary>
    public void InstallExistingEditorPlayers(Func<string, ReadOnlyMemory<byte>>? translate,
        Func<uint, ReadOnlyMemory<byte>, int, ReadOnlyMemory<byte>>? format)
    {
        RequireEditorFileLifetime();
        if (!_editorWorldLoaded || _editorWorldLoading || !OwnerMode.Fort || OwnerMode.Battle || BridgeState.Mission)
            throw new InvalidOperationException("기존 Editor 실제 World 완료 전 Player 초기화");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("EditorPlayers 현재 TYPE 미연결");
        var contained = _fortContained ?? throw new InvalidOperationException("EditorPlayers 실제 ContainedCreate 미연결");
        RawEditorPlayers.Initialize(new()
        {
            Translate = translate, Format = format,
            Players = () => { RequireEditorFileLifetime(); return PlayerRecords; },
            Handle = () => { RequireEditorFileLifetime(); return HandleBuffer; },
            Technology = owner => new(checked((ushort)PlayerWorld.Create(unchecked((int)owner)))),
            TypeCount = () => types.Count, TypeAt = type => types[type],
            CreateContained = (parent, type, argument, flags, attach, quality) =>
                new(checked((ushort)contained.Create(parent.Value, type, argument, flags, attach, quality))),
            Finish = FinishEditorMap,
        });
    }
}
