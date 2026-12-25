using System.Buffers.Binary;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 대본·콘솔의 월드 명령(AddRandom·CreateAt·DestroyAt·StartSmoke·Lightning·CheatAllTechnology·SetOwner·객체 명령)을 같은 실제 세션 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>사용자 제작 미션의 대본이 부르는 월드 명령이다.</summary>
/// <remarks>2026-12-25 DN 2.462에서 추가했다. 그전에는 이 명령들이 "미연결 입력 명령 무시"로 기록만 됐다.
/// 근거: cpppj RawCampaignSession.cpp의 AddRandomObjects·CreateAt·DestroyAt·CommandObject다.</remarks>
public sealed partial class HostSession
{
    /// <summary>제네레이터 가상 표다. 이 객체만 Meltdown 명령을 받는다.</summary>
    private const uint GeneratorTable = 0x501ea0u;

    /// <summary>제네레이터 폭발(Meltdown) 명령 번호다.</summary>
    private const uint MeltdownCode = 0x030000f8u;

    /// <summary>현재 로컬 섬에 타입 하나를 정한 수만큼 무작위로 놓는다.</summary>
    /// <param name="surface">현재 실제 화면·벽시계 소유자다.</param>
    /// <param name="type">놓을 타입 번호다. 0과 -1은 기록만 남긴다.</param>
    /// <param name="quantity">놓을 수다.</param>
    /// <param name="log">잘못된 타입을 알리는 기록 장치다.</param>
    /// <returns>마지막으로 만든 SID다. 자리를 못 찾으면 0이다.</returns>
    public uint AddRandomWorldObjects(ClientSurfaceGlobals surface, uint type, uint quantity, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(log); RequireWorldEffectLifetime();
        var terrain = TerrainBinding ?? throw new InvalidOperationException("AddRandom의 실제 지형 미연결");
        var finish = new RawFortFinishOwner(Pool, surface.Storage.Types, IslandResidences, IslandModes, new()
        {
            RegionBounds = terrain.Islands.Bounds, WallSeconds = surface.WallSeconds,
            Place = surface.Construction.PlaceRandomSingle, InvalidType = () => log("AddRandom: 알 수 없는 타입이라 건너뜀"),
        });
        finish.BindPlayerRecords(PlayerRecords);
        return RawAddRandom.AddRandomObjects(type, quantity, new()
        {
            WallSeconds = surface.WallSeconds, Local = () => MissionPlayer.BattleOwner,
            Island = (owner, region) => RawFortTerritorySave.FindFortTerritoryIsland(IslandRecords, OwnerMode.Fort, unchecked((int)owner), region),
            Place = finish.PlaceRandom,
        });
    }

    /// <summary>위치 문자열이 가리키는 점의 객체를 지운다.</summary>
    /// <param name="location"><c>(XxY)타입/반경#소유자</c> 형식이다. 타입과 소유자를 비우면 모두 고른다.</param>
    /// <param name="findType">타입 이름 조회다. 빈 이름은 0, 없는 이름은 -1이다.</param>
    public void DestroyWorldObjectsAt(string location, Func<string, int> findType)
    {
        ArgumentNullException.ThrowIfNull(findType); RequireWorldEffectLifetime();
        var storage = _surfaceStorage ?? throw new InvalidOperationException("DestroyAt의 실제 Native Surface 미연결");
        var finder = new RawSquidFinder(Pool, storage.Hash, storage.Types);
        RawDestroyAt.DestroyObjectsAt(location, new()
        {
            Boss = () => Gameplay.Authority.Boss, Assertion = line => storage.AssertDisplay("boss", @"\Ns\O\Damageable.cpp", line),
            Parse = text => RawDestroyAt.ParseLocation(text, findType),
            Begin = (left, top, right, bottom) => unchecked((uint)finder.Begin(new(left, top, right, bottom), 0)), Next = () => unchecked((uint)finder.Next()),
            Capacity = () => unchecked((uint)Pool.Capacity), SlotByte = (sid, offset) => Pool.Slot(unchecked((int)sid))[offset],
            Genus = sid => storage.Types[Pool.Slot(unchecked((int)sid))[10]].Flags2,
            Destroy = (sid, flags) => DestroyWorldObject(unchecked((int)sid), flags),
        });
    }

    /// <summary>위치 문자열이 가리키는 점에 객체 하나를 만든다. 소유자를 비우면 그 자리 지면의 소유자를 쓴다.</summary>
    /// <param name="location"><c>(XxY)타입/방향#소유자</c> 형식이다.</param>
    /// <param name="findType">타입 이름 조회다.</param>
    public void CreateWorldObjectAt(string location, Func<string, int> findType)
    {
        ArgumentNullException.ThrowIfNull(findType); RequireWorldEffectLifetime();
        var storage = _surfaceStorage ?? throw new InvalidOperationException("CreateAt의 실제 Native Surface 미연결");
        var factory = _fortFactory ?? throw new InvalidOperationException("CreateAt의 실제 공장 미연결");
        var building = _fortBuilding ?? throw new InvalidOperationException("CreateAt의 실제 지면 조회 미연결");
        var construction = _worldConstructionConfirmOwner ?? throw new InvalidOperationException("CreateAt의 실제 건설 TYPE 미연결");
        RawSquidReward hp = storage.Reward();
        RawCreateAt.CreateObjectAt(location, new()
        {
            Boss = () => Gameplay.Authority.Boss, Assertion = line => storage.AssertDisplay("boss", @"\Ns\O\Damageable.cpp", line),
            Parse = text => RawDestroyAt.ParseLocation(text, findType),
            Create = (type, flags) => unchecked((uint)factory.Create(type, (SidAllocation)flags)),
            Surface = (x, y) => unchecked((uint)building.Surface(x, y)), SurfaceOwner = sid => Pool.Slot(unchecked((int)sid))[34],
            Owner = (sid, owner) => SetWorldObjectOwner(unchecked((int)sid), owner),
            HasHitPoints = sid => hp.HasHitPoints(unchecked((int)sid)), MaximumHitPoints = sid => hp.MaxHitPoints(unchecked((int)sid)),
            HitPoints = (sid, value) => RawSquidHitPoints.Set(Pool, unchecked((int)sid), value),
            // 건설 도형 뒤의 네 전투 타입만 방향 프레임을 쓴다.
            Directional = type => construction.FailureWorld().PatternTypes.Span[4..].Contains(type),
            FrameField = (sid, offset) => RawCreateAt.FrameField(WorldFrames[Pool.Slot(unchecked((int)sid))[10]], offset),
            Frame = (sid, frame) => BinaryPrimitives.WriteUInt32LittleEndian(Pool.RawSlot(unchecked((int)sid))[36..], frame),
            Pop = (sid, x, y, flags) => PopWorldObject(unchecked((int)sid), x, y, flags),
        });
    }

    /// <summary>대본이 가리킨 객체에 연기를 붙인다. 객체가 없으면 아무것도 하지 않는다.</summary>
    /// <param name="parent">연기를 낼 객체 SID다.</param>
    /// <param name="x">객체 기준 가로 어긋남이다.</param>
    /// <param name="y">객체 기준 세로 어긋남이다.</param>
    public void StartWorldSmoke(ushort parent, int x, int y)
    {
        if (!HasLiveWorldObject(parent)) return;
        try { _ = WorldSmoke.Add(new() { Parent = parent, HotspotX = x, HotspotY = y }); }
        catch (OutOfMemoryException) { /* 원문의 NULL 확보처럼 연기 없이 지나간다. */ }
    }

    /// <summary>대본이 적은 번호의 객체가 지금 있는지다.</summary>
    /// <param name="sid">확인할 SID다.</param>
    /// <returns>쓰이는 칸이고 삭제 중이 아니면 참이다.</returns>
    /// <remarks>사용법은 대본 명령의 대상을 걸러 낸다. CD 10.72용 대본의 번호(6000번대)는 10.78 맵(15000번대)에 없다.</remarks>
    public bool HasLiveWorldObject(int sid) => sid > 0 && sid < Pool.Capacity && (Pool.Slot(sid)[11] & 3) == 0;

    /// <summary>객체 명령을 제네레이터 폭발, 비석·주문 전환, 공통 명령(소유자·피해·삭제) 순서로 나눠 실행한다.</summary>
    /// <param name="target">대상 SID다.</param>
    /// <param name="code">원본 객체 명령 번호다.</param>
    /// <returns>처리했으면 1, 모르는 명령이면 0이다.</returns>
    /// <remarks>신전·사제·운반체 명령은 각 전용 분배가 먼저 받는다. 근거: cpppj RawCampaignSession::CommandObject다.</remarks>
    public uint CommandWorldObject(int target, uint code)
    {
        RequireWorldEffectLifetime();
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(target));
        if (table == GeneratorTable && (code & 0x03ffffffu) == MeltdownCode)
        {
            CommandWorldMeltdown(target, code, (sid, command) => WorldObjectCommand.Command(sid, command));
            return 1;
        }

        uint body = RawObjectConversion.ObjectConversionBody(table);
        if (body == 0) return WorldObjectCommand.Command(target, code);
        var storage = _surfaceStorage ?? throw new InvalidOperationException("객체 전환의 실제 Native Surface 미연결");
        var factory = _fortFactory ?? throw new InvalidOperationException("객체 전환의 실제 공장 미연결");
        var definitions = (storage.Source() as IRawSurfaceSpellAssetSource ?? throw new InvalidOperationException("객체 전환의 실제 TYPE 정의 미연결")).Definitions;
        return new RawObjectConversion(Pool, FixedPacketNeed(_worldGemOwner).GemState.BuriedType, new()
        {
            Unpop = UnpopWorldObject, Repop = RepopWorldObject,
            Retype = (sid, type) => factory.Retype(sid, type, line => storage.AssertDisplay("retype", @"\Ns\O\Squid.cpp", line)),
            DefaultFrame = type => type >= RiftTypeTable.FirstAssetTypeNumber && type - RiftTypeTable.FirstAssetTypeNumber < definitions.Count
                ? unchecked((uint)definitions[(int)type - RiftTypeTable.FirstAssetTypeNumber].SpecialFrames.DefaultFrame)
                : throw new ArgumentOutOfRangeException(nameof(type), "객체 전환 뒤 현재 기본 프레임 TYPE 범위"),
            Frame = (sid, frame) => BinaryPrimitives.WriteUInt32LittleEndian(Pool.RawSlot(sid)[36..], frame),
            Qa = (sid, value) => BinaryPrimitives.WriteUInt16LittleEndian(Pool.RawSlot(sid)[12..], unchecked((ushort)value)),
            Base = (sid, command) => WorldObjectCommand.Command(sid, command),
        }).Command(target, code, body);
    }

    /// <summary>원소 하나의 기술을 현재 로컬 플레이어에게 모두 준다. 이미 가진 기술은 건너뛴다.</summary>
    /// <param name="theme">원소 번호다. 0=바람, 1=비, 2=천둥, 3=태양이며 사용자 제작 미션이 본문에서 적는다.</param>
    /// <remarks>사용법은 대본의 CheatAllTechnology 명령에서 호출한다. 근거: 원문 00492ae0(cpppj o/RawThemeTechnology.cpp)이며
    /// 지급할 때마다 타입 수와 현재 기술 부모를 다시 읽는다. 2026-12-25 DN 2.462에서 추가했다.</remarks>
    public void GiveThemeTechnology(int theme)
    {
        RequireWorldEffectLifetime();
        var storage = _surfaceStorage ?? throw new InvalidOperationException("원소 기술 지급의 실제 Native Surface 미연결");
        // 타입 0부터 번호순으로 본다. 그룹 10과 테마 5는 기술이 아니다.
        for (int type = 0; type < storage.Types.Count; type++)
        {
            var record = storage.Types[type];
            if (record.Group == 10 || record.Theme == 5 || record.Theme != theme) continue;
            if (PriestWorld.Carrier.FindContained(CurrentTechnologySlot(), 4, unchecked((uint)type), 0) == 0)
                _ = WorldContentCreate.Create(CurrentTechnologySlot(), unchecked((uint)type), 0, 4, 0x10, 0);
        }
    }

    /// <summary>현재 로컬 플레이어의 기술 부모 칸이다. 범위를 벗어나면 예외다.</summary>
    private int CurrentTechnologySlot()
    {
        uint parent = PlayerWorld.CurrentTechnology();
        return parent != 0 && parent < (uint)Pool.Capacity ? (int)parent : throw new InvalidOperationException("원소 기술 지급의 현재 기술 부모 없음");
    }

    /// <summary>선택한 객체의 소유자를 바꾼다.</summary>
    /// <param name="sid">바꿀 객체 SID다.</param>
    /// <param name="owner">새 소유자 번호다.</param>
    /// <remarks>사용법은 대본의 SetOwner 명령에서 호출한다. 사제는 자기 가상 본체를 쓴다. 2026-12-25 DN 2.462에서 추가했다.</remarks>
    public void AssignWorldObjectOwner(uint sid, uint owner)
    {
        RequireWorldEffectLifetime();
        SetWorldObjectOwner(sid < (uint)Pool.Capacity ? (int)sid : throw new ArgumentOutOfRangeException(nameof(sid), "소유자 명령의 SID 범위"), owner);
    }
}
