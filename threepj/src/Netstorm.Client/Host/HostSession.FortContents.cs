using Netstorm.Core.Original;

// 같은 실제 Template stream/TYPE/부모 raw와 내용물 생성기를 원문 Contents/Objects reader에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>CPP RawCampaignSession.cpp의 MakeFortContentsReader/ReadFortObjectStreams와 기술 읽기의 공통 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>준비된 일반 전투는 현재 Native 월드를, Editor는 기존 설치 전 파일 수명을 요구한다.</summary>
    private void RequireNativeFortStreamLifetime()
    {
        if (_skirmishBuilding) return; // 스커미시 시작 섬의 객체를 같은 미션 세션에서 읽는 동안이다(2.320).
        if (_generalBattleRequest is null) { RequireEditorFileLifetime(); return; }
        RequireGeneralBattleTerrainWorld();
        if (!_nativeLoaded || _generalBattleModulesPreparing)
            throw new InvalidOperationException("일반 전투 Fort stream의 실제 게임 모듈 준비 필요");
    }

    /// <summary>현재 Pool의 실제 SID 범위만 확인한다. 원문 getter가 허용하는0은 선행 배제하지 않는다.</summary>
    private int FortContentSid(uint sid) => sid > ushort.MaxValue || sid >= Pool.Capacity
        ? throw new ArgumentOutOfRangeException(nameof(sid), "Contents 실제 Pool 범위") : (int)sid;

    /// <summary>동기 Access의 실제 stream과 장기 변환표를 빌리며 TYPE 조회/즉시 Create의 선택 위치를 유지한다.</summary>
    private FortContentsLoadHooks MakeFortContentsReader(FortTypeConversionStorage conversion,
        Action<uint, Action<Span<byte>, MemStreamHooks>> access) => new()
    {
        Access = access, ConversionBuffer = conversion.Bytes,
        Type = kind =>
        {
            var types = _terrainPopTypes ?? throw new InvalidOperationException("Contents 현재 TYPE 미연결");
            if (kind >= types.Count) throw new ArgumentOutOfRangeException(nameof(kind), "Contents 현재 TYPE 물리범위");
            OriginalTypeRecord record = types[(int)kind]; return new(record.Flags1, record.ContentListFlags);
        },
        ParentListFlags = parent =>
        {
            byte kind = Pool.Slot(FortContentSid(parent))[10];
            var types = _terrainPopTypes ?? throw new InvalidOperationException("Contents 부모 현재 TYPE 미연결");
            if (kind >= types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "Contents 부모 현재 TYPE 물리범위");
            return types[kind].ContainerListFlags;
        },
        Create = (parent, kind, quantity, listFlags, attachFlags, quality) =>
        {
            int selected = FortContentSid(parent);
            RawContainedCreate contained = _fortContained ?? throw new InvalidOperationException("Contents 실제 ContainedCreate 미연결");
            if (!ReferenceEquals(contained.Pool, Pool)) throw new InvalidOperationException("Contents 실제 ContainedCreate Pool 불일치");
            return unchecked((uint)contained.Create(selected, kind, quantity, listFlags, attachFlags, quality));
        },
        Assertion = line => throw new InvalidOperationException($"Fort Contents 원문 진단:{(uint)line}"),
    };

    /// <summary>같은 현재 Client 변환표/checking DWORD를 원문 위치에서 읽게 한다.</summary>
    private FortContentsLoadGlobals FortContentsGlobals(FortTypeConversionStorage conversion) => new()
    {
        GetConversion = () => conversion.Current(), SetConversion = value => conversion.Current() = value,
        Checking = () => AiChecking.Read(),
    };

    /// <summary>이미 선택된 실제 stream을 같은 내용물 생성기에 읽는다. 빈/변환0의 원문 false와 물리/장치 예외를 구별하며 로딩 깊이를 새로 쓰지 않는다.</summary>
    public bool ReadFortContents(uint parent, TemplateWriteStream stream, FortTypeConversionStorage conversion,
        uint flags, uint relaxedConversion, CampaignTemplateStorage? sourceStorage = null)
    {
        RequireNativeFortStreamLifetime(); ArgumentNullException.ThrowIfNull(conversion);
        CampaignTemplateStorage storage = sourceStorage ?? Templates;
        var reader = MakeFortContentsReader(conversion, (token, operation) =>
        {
            if (token != 1) throw new ArgumentOutOfRangeException(nameof(token), "Contents 실제 선택 stream 토큰");
            storage.AccessSection(stream, (fields, memory) => operation(fields, memory));
        });
        return RawFortContentsLoad.LoadFortContents(parent, 1, flags, relaxedConversion, FortContentsGlobals(conversion), reader);
    }

    /// <summary>실제 World 부모가 제공한 같은 Pool의 로더로 고정 Template의 Terr 범위를 읽고 즉시 생성한다. 개발용 parsed 로더/빈 FinishOwner로 대체하지 않는다.</summary>
    public void ReadFortObjectStreams(RawFortObjectLoad objects, uint slot, FortTypeConversionStorage conversion,
        int firstTerritory = 0, int territoryEnd = 20, CampaignTemplateStorage? sourceStorage = null)
    {
        RequireNativeFortStreamLifetime(); ArgumentNullException.ThrowIfNull(objects); ArgumentNullException.ThrowIfNull(conversion);
        if (slot >= 9 || !ReferenceEquals(objects.Pool(), Pool)) throw new ArgumentException("Objects 실제 Template/Pool 불일치");
        CampaignTemplateStorage storage = sourceStorage ?? Templates; List<TemplateWriteStream> streams = [];
        var hooks = new FortObjectStreamHooks
        {
            Manager = owner =>
            {
                if (owner < 0 || owner >= 9) throw new ArgumentOutOfRangeException(nameof(owner), "Objects 실제9슬롯 범위");
                return System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(storage.Headers.Span.Slice(owner * 20, 4));
            },
            Select = (manager, name, writable) =>
            {
                uint current = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(storage.Headers.Span.Slice((int)slot * 20, 4));
                if (manager != current) throw new InvalidOperationException("Objects 현재 manager 불일치");
                streams.Add(storage.SelectSection(slot, name, writable)); return checked((uint)streams.Count);
            },
            Access = (token, operation) =>
            {
                if (token == 0 || token > streams.Count) throw new ArgumentOutOfRangeException(nameof(token), "Objects 실제 반환 stream 수명 범위");
                storage.AccessSection(streams[(int)token - 1], (fields, memory) => operation(fields, memory));
            },
            PrepareTypes = owner => PrepareFortTypeNames(unchecked((uint)owner), conversion, storage),
            Conversion = () => conversion.Current(), Checking = () => AiChecking.Read(), ConversionBuffer = conversion.Bytes,
            ReleaseConversion = () => { uint current = conversion.Current(); if (current != 0) conversion.Release(current); conversion.Current() = 0; },
            Assertion = line => throw new InvalidOperationException($"원본 Objects Template.cpp 진단:{line}"),
        };
        hooks.Contents = (parent, token) =>
        {
            var reader = MakeFortContentsReader(conversion, hooks.Access);
            _ = RawFortContentsLoad.LoadFortContents(unchecked((uint)parent), token, 9, 0, FortContentsGlobals(conversion), reader);
        };
        objects.LoadStream(unchecked((int)slot), hooks, firstTerritory, territoryEnd);
    }
}
