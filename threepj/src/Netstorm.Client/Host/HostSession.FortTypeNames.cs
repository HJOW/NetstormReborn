using Netstorm.Core.Original;

// 기존 Fort의 Objects/Technology/Deck이 같은 실제 TypeNames stream과 Client 변환표를 빌린다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession.cpp의 PrepareFortTypeNames를 현재 Session의 장기 물리에 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 TYPE 이름을 원문 char의 하위BYTE와 첫NUL까지 전달한다. 문자 인코더의 대체 문자로 바꾸지 않는다.</summary>
    private byte[] CurrentFortTypeName(int type)
    {
        string name = (_terrainPopTypes ?? throw new InvalidOperationException("Fort TypeNames 실제 TYPE 미연결"))[type].Name;
        byte[] bytes = new byte[name.Length + 1];
        // 원본 TYPE의 C 문자열 바이트를 그대로 전달하며 첫 하위BYTE NUL도 본문이 판정한다.
        for (int index = 0; index < name.Length; index++) bytes[index] = unchecked((byte)name[index]);
        return bytes;
    }

    /// <summary>고정 슬롯의 실제 반환 stream을 유지해 같은 현재255BYTE 변환표를 준비한다. 실패 시 본문이 남긴 표/커서는 보존하고 원문 cleanup의 깊이만 반납한다.</summary>
    public void PrepareFortTypeNames(uint slot, FortTypeConversionStorage conversion, CampaignTemplateStorage? sourceStorage = null)
    {
        RequireNativeFortStreamLifetime(); ArgumentNullException.ThrowIfNull(conversion);
        if (slot >= 9) throw new ArgumentOutOfRangeException(nameof(slot), "Fort TypeNames 실제9슬롯 범위");
        _ = _terrainPopTypes ?? throw new InvalidOperationException("Fort TypeNames 실제 TYPE 미연결");
        CampaignTemplateStorage storage = sourceStorage ?? Templates;
        List<TemplateWriteStream> streams = [];
        var globals = new FortTypeNamesLoadGlobals
        {
            GetDepth = () => _islandLoadingDepth.Value, SetDepth = value => _islandLoadingDepth.Value = value,
            GetConversion = () => conversion.Current(), SetConversion = value => conversion.Current() = value,
        };
        var hooks = new FortTypeNamesLoadHooks
        {
            Manager = owner =>
            {
                if (owner < 0 || owner >= 9) throw new ArgumentOutOfRangeException(nameof(owner), "Fort TypeNames 실제9슬롯 범위");
                return System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(storage.Headers.Span.Slice(owner * 20, 4));
            },
            Select = (manager, name, writable) =>
            {
                uint current = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(storage.Headers.Span.Slice((int)slot * 20, 4));
                if (manager != current) throw new InvalidOperationException("Fort TypeNames 현재 manager 불일치");
                streams.Add(storage.SelectSection(slot, name, writable)); return checked((uint)streams.Count);
            },
            Access = (token, operation) =>
            {
                if (token == 0 || token > streams.Count) throw new ArgumentOutOfRangeException(nameof(token), "Fort TypeNames 실제 반환 stream 범위");
                storage.AccessSection(streams[(int)token - 1], (fields, memory) => operation(fields, memory));
            },
            Allocate = conversion.Allocate, ConversionBuffer = conversion.Bytes,
            TypeCount = () => _terrainPopTypes.Count, TypeName = CurrentFortTypeName,
            Assertion = line => throw new InvalidOperationException($"Fort TypeNames 원문 진단:{line}"),
            LoadingDepthChanged = SetWorldLoadingDepth,
        };
        try { RawFortTypeNamesLoad.LoadFortTypeNames(unchecked((int)slot), globals, hooks); }
        catch { RawFortTypeNamesLoad.UnwindFortTypeNamesLoad(globals, hooks); throw; }
    }
}
