using System.Buffers.Binary;
using Netstorm.Core.Original;

// 같은 Pool·해시·청크·현재 직렬화 전역을 원문 전체 객체 저장 부모에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>실제 자료를 빌리는 Objects/청크/단일 객체 저장 장치다.</summary>
public sealed partial class NativeFortSnapshot
{
    /// <summary>선택 DWORD를 WORD로 자르기 전에 같은 실제 Pool 범위를 확인한다.</summary>
    private int Sid(uint value) => value >= Surface.Storage.Pool.Capacity || value > ushort.MaxValue
        ? throw new ArgumentOutOfRangeException(nameof(value), "Native 저장 DWORD SID 물리 범위 부족") : (int)value;

    /// <summary>현재 signed count와 존재 DWORD만 원래 소비 위치에서 읽는다.</summary>
    private bool IslandExists(int island)
    {
        ReadOnlySpan<byte> records = Surface.Storage.Islands.Records;
        return island >= 0 && island < BinaryPrimitives.ReadInt32LittleEndian(records)
            && BinaryPrimitives.ReadUInt32LittleEndian(records.Slice(checked(island * 32 + 8), 4)) != 0;
    }
    /// <summary>0046f200의 현재 Editor/MissionPost에 따라 소유자 또는 활동 여부와 지역을 판정한다.</summary>
    private uint RegionAllowed(sbyte island, uint owner, int region)
    {
        if (!IslandExists(island)) return 0;
        ReadOnlySpan<byte> record = Surface.Storage.Islands.Records.AsSpan(island * 32);
        if (Surface.Gameplay.World.Editor == 0 && !Surface.Gameplay.World.MissionPost)
        {
            if (unchecked((sbyte)record[0x11]) != unchecked((int)owner)) return 0;
        }
        else if (BinaryPrimitives.ReadUInt32LittleEndian(record[0xc..]) == 0) return 0;
        return unchecked((sbyte)record[0x10]) == region ? 1u : 0u;
    }
    /// <summary>현재 float 비트를 원문 절삭하고 표면0의 실제 WORD와 현재 terrain TYPE를 비교한다.</summary>
    private uint HasIsland(uint x, uint y)
    {
        int cx = RawFortObjectSave.FortSaveCoordinate(BitConverter.UInt32BitsToSingle(x));
        int cy = RawFortObjectSave.FortSaveCoordinate(BitConverter.UInt32BitsToSingle(y));
        if (cx < 0 || cy < 0 || cx >= 256 || cy >= 256) return 0;
        ushort selected = Surface.Storage.Hash.Cell(0, cx, cy);
        return selected != 0 && Surface.Storage.Pool.Slot(selected)[10] == Surface.Gameplay.GameAux.TerrainType ? 1u : 0u;
    }
    /// <summary>단일 객체가 읽는 각 전역을 같은 현재 장기 owner에서 즉시 조회한다.</summary>
    private uint ObjectGlobal(FortObjectSaveGlobal key) => key switch
    {
        FortObjectSaveGlobal.Battle => Surface.Storage.OwnerMode.Battle ? 1u : 0u,
        FortObjectSaveGlobal.Mission => Surface.Storage.Links.Mission ? 1u : 0u,
        FortObjectSaveGlobal.Editor => Surface.Gameplay.World.Editor,
        FortObjectSaveGlobal.Scope => Templates.SerializationGlobals.Scope,
        FortObjectSaveGlobal.Version => Templates.SerializationGlobals.Version,
        FortObjectSaveGlobal.LocalOwner => Surface.Gameplay.Player.BattleOwner,
        FortObjectSaveGlobal.BridgeType => Surface.Storage.Links.BridgeType,
        FortObjectSaveGlobal.LocalOnlyType => Surface.Gameplay.GameAux.DaisTypeBox.Value,
        FortObjectSaveGlobal.BattleMask => Templates.SerializationGlobals.BattleSavedMask,
        FortObjectSaveGlobal.OwnerMask => Templates.SerializationGlobals.OwnerSavedMask,
        _ => throw new ArgumentOutOfRangeException(nameof(key), "Native 객체 저장 전역 미연결"),
    };
    /// <summary>현재 가상표/TYPE/내용물을 기존 단일 객체 직렬화 몸체에 연결한다.</summary>
    private FortObjectSaveHooks ObjectHooks()
    {
        var virtuals = new NativeFortSaveVirtual(Surface);
        return new()
        {
            Global = ObjectGlobal, Form = selected => Surface.Storage.Pool.Slot(Sid(selected)),
            Flags1 = selected => Surface.Storage.Types[Surface.Storage.Pool.Slot(Sid(selected))[10]].Flags1,
            Flags2 = selected => Surface.Storage.Types[Surface.Storage.Pool.Slot(Sid(selected))[10]].Flags2,
            Robust = virtuals.ObjectRobust, HasLevel = virtuals.HasLevel, Level = virtuals.Level,
            Island = HasIsland, Write = Write,
            Contents = (selected, token) => NativeFortContentSave.Save(Surface, Templates, selected, Resolve(token)),
            Assertion = reason => Surface.Storage.AssertDisplay(reason switch
            {
                FortObjectSaveAssertion.XOffset => "cx>=0 && cx<16",
                FortObjectSaveAssertion.YOffset => "cy>=0 && cy<16",
                _ => "playerId>=INVALID_PLAYER_ID && playerId < MAX_PLAYERS",
            }, @"\Ns\O\Template.cpp", reason == FortObjectSaveAssertion.XOffset ? 0x29bu
                : reason == FortObjectSaveAssertion.YOffset ? 0x29cu : 0x2c3u),
        };
    }
    /// <summary>각 청크에서 독립 Finder를 시작하며 현재 후보 목록을 복제하지 않는다.</summary>
    private void Chunk(uint stream, int x, int y)
    {
        FortObjectSaveHooks objects = ObjectHooks();
        RawFortObjectSave.SaveFortChunk(stream, x, y, new()
        {
            Begin = area =>
            {
                // lower는 ftol 하위 DWORD→float, upper는 같은 원본 bias 절삭이다.
                float left = RawFortObjectSave.FortSaveCoordinate(area.Left), top = RawFortObjectSave.FortSaveCoordinate(area.Top);
                RawPathPoint upper = AiPriestPoints.Snap(new(area.Right, area.Bottom));
                var finder = new RawSquidFinder(Surface.Storage.Pool, Surface.Storage.Hash, Surface.Storage.Types);
                int current = finder.Begin(new(RawFortObjectSave.FortSaveCoordinate(left), RawFortObjectSave.FortSaveCoordinate(top),
                    RawFortObjectSave.FortSaveCoordinate(upper.X), RawFortObjectSave.FortSaveCoordinate(upper.Y)), 0);
                return new() { Current = () => unchecked((uint)current), Next = () => current = finder.Next() };
            },
            PoolLimit = () => checked((uint)Surface.Storage.Pool.Capacity),
            Object = (token, selected, ox, oy) => RawFortObjectSave.SaveFortObject(token, selected, ox, oy, objects), Access = Access,
        });
    }
    /// <summary>두 원문 진단 뒤 현재 지도의 기존 clamp/물리 선택을 그대로 사용한다.</summary>
    private ref ChunkEntry SelectChunk(int x, int y)
    {
        ChunkMap chunks = Surface.Storage.Chunks;
        if (chunks.Mode == 0) Surface.Storage.AssertDisplay("isValid()", @"\Ns\O\Chunkmap.cpp", 0xb7);
        if (x < 0 || y < 0 || x >= chunks.XLength() || y >= chunks.YLength())
            Surface.Storage.AssertDisplay("cc.x>=0 && cc.y>=0 && cc.x<xLen && cc.y<yLen", @"\Ns\O\Chunkmap.cpp", 0xb8);
        return ref chunks.At(x, y);
    }
    /// <summary>20개 Terr/Temp 교체와 Fort의 Chaff를 같은 실제 manager/전역으로 저장한다.</summary>
    public void Objects(uint slot)
    {
        FortSerializationGlobals globals = Templates.SerializationGlobals;
        FortRegionSaveHooks regions = new()
        {
            ChunksX = () => Surface.Storage.Chunks.XLength(), ChunksY = () => Surface.Storage.Chunks.YLength(),
            ChunkRegion = (x, y) => SelectChunk(x, y).Island, Allowed = RegionAllowed, Chunk = Chunk,
        };
        RawFortObjectsSave.SaveFortObjects(unchecked((int)slot), new()
        {
            CurrentTemplateOwner = () => Surface.Gameplay.Player.TemplateOwner,
            GetVersion = () => globals.Version, SetVersion = value => globals.Version = value,
            Fort = () => Surface.Storage.OwnerMode.Fort ? 1u : 0u,
        }, new()
        {
            Manager = Manager, Create = (manager, name) => Create(slot, manager, name),
            Find = (manager, name) => { CheckManager(slot, manager); return Remember(Templates.FindSection(slot, name)); },
            Select = (manager, name, writable) => { CheckManager(slot, manager); return Remember(Templates.SelectSection(slot, name, writable)); },
            Rename = (manager, destination, source) => { CheckManager(slot, manager); Templates.RenameSection(slot, destination, source); },
            Access = Access,
            Territory = (token, owner, region) => RawFortRegionSave.SaveFortTerritoryChunks(token, owner, region, globals.ScopeBox, regions),
            Chaff = token => RawFortRegionSave.SaveFortChaffChunks(token, globals.ScopeBox, regions),
            Assertion = reason => Surface.Storage.AssertDisplay(reason == FortObjectsSaveAssertion.MissingTemplate ? "tm"
                : reason == FortObjectsSaveAssertion.NotMine ? "isMine()" : "pos+length <= alloc",
                reason == FortObjectsSaveAssertion.WriteCapacity ? @"c:\ns\o\memstream.h" : @"\Ns\O\Template.cpp",
                reason == FortObjectsSaveAssertion.MissingTemplate ? 0x3bdu : reason == FortObjectsSaveAssertion.NotMine ? 0x3beu : 0x24u),
        });
    }
}
