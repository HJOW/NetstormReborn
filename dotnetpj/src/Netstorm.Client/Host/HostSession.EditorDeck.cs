using Netstorm.Core.Original;

// 실제 Editor World 이후 같은 Deck/난수/Template와 장기 변환표로 저장 Deck을 읽는다.
namespace Netstorm.Client.Host;

/// <summary>CPP RawCampaignSession.cpp의 ReadExistingFortDeck을 실제 Session에 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 고정 슬롯의 실제 Deck을 복원한다. FullDeck/비어 있는 stream/일반 복원 순서는 기존 부모가 선택하며 전체 World 완료를 표시하지 않는다.</summary>
    public void ReadExistingFortDeck(uint slot, FortTypeConversionStorage conversion)
    {
        RequireNativeFortStreamLifetime(); ArgumentNullException.ThrowIfNull(conversion);
        if (slot >= 9) throw new ArgumentOutOfRangeException(nameof(slot), "기존 Editor Deck 실제9슬롯 범위");
        List<TemplateWriteStream> streams = [];
        var restore = new DeckRestoreHooks
        {
            Assertion = line => throw new InvalidOperationException($"Deck 복원 원문 진단:{(uint)line}"),
            Type = type =>
            {
                var types = _terrainPopTypes ?? throw new InvalidOperationException("FullDeck 실제 TYPE 미연결");
                if (type >= types.Count) throw new ArgumentOutOfRangeException(nameof(type), "FullDeck 실제 TYPE 범위");
                OriginalTypeRecord record = types[(int)type]; return new(record.Group, record.Flags2);
            },
        };
        var hooks = new FortDeckLoadHooks
        {
            Manager = owner => EditorTemplateManager(unchecked((uint)owner)),
            Assertion = line => throw new InvalidOperationException($"Fort Deck 원문 진단:{(uint)line}"),
            Deck = owner => WorldProductionDeck.Get(owner),
            Select = (manager, name, writable) =>
            {
                if (manager != EditorTemplateManager(slot)) throw new InvalidOperationException("Deck 현재 manager 불일치");
                streams.Add(Templates.SelectSection(slot, name, writable)); return checked((uint)streams.Count);
            },
            Access = (token, operation) =>
            {
                if (token == 0 || token > streams.Count) throw new ArgumentOutOfRangeException(nameof(token), "Deck 실제 반환 stream 범위");
                Templates.AccessSection(streams[(int)token - 1], (fields, memory) => operation(fields, memory));
            },
            Clear = token => WorldProductionDeck.ClearEntries(token),
            Open = (token, seed) => RawDeckRestore.OpenRestoredDeck(WorldProductionDeck.Bytes(token), Game, seed),
            Full = token => RawDeckRestore.LoadFullDeck(WorldProductionDeck.Bytes(token).Span, Game, new()
            {
                TypeCount = () => (_terrainPopTypes ?? throw new InvalidOperationException("FullDeck 실제 TYPE 미연결")).Count,
                NuggetType = () => GameAux.NuggetTypeBox.Value, GeyserType = () => GameAux.GeyserTypeBox.Value,
            }, restore),
            Append = (token, type, chance, power, remaining) => RawDeckRestore.AppendRestoredDeckEntry(WorldProductionDeck.Bytes(token).Span, type, chance, power, remaining, restore),
            PrepareTypeNames = owner => PrepareFortTypeNames(unchecked((uint)owner), conversion),
            ConversionBuffer = conversion.Bytes, ReleaseConversion = conversion.Release,
            Refresh = owner => { _ = WorldProduction.Refresh(owner); }, LoadingDepthChanged = SetWorldLoadingDepth,
        };
        var globals = new FortDeckLoadGlobals
        {
            GetDepth = () => _islandLoadingDepth.Value, SetDepth = value => _islandLoadingDepth.Value = value,
            GetConversion = () => conversion.Current(), SetConversion = value => conversion.Current() = value,
            FullDeck = () => Gameplay.FullDeckBox.Value,
        };
        try { RawFortDeckLoad.LoadFortDeck(unchecked((int)slot), globals, hooks); }
        catch { RawFortDeckLoad.UnwindFortDeckLoad(globals, hooks); throw; }
    }
}
