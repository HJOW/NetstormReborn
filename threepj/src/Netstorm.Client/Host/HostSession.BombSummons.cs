using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// RawCampaignDevastation.inc의 자격 호출 안에서 일어나는 두 계열 소환을 실제 Native 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재188 spawns·실제80BYTE/Host59와 맨 오 워 공장/소유권/SHP/Pop의 결합이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 실제 생성 개수/서버/시각을 빌리는 세 Wind 주문 본체다.</summary>
    private RawWindSpell? _worldWindSpell;
    /// <summary>원문 Session이 소유한 processType/세 주문 역할과 장기 spawns 뷰다.</summary>
    private WindSpellState? _worldWindSpellState;
    /// <summary>WindSpellState의 원문 Session 소유 최초59이며 GameAux의 생산 역할과 별개다.</summary>
    private readonly UIntBox _worldWindSpellProcessType = new() { Value = 59 };
    /// <summary>같은 실제 공장/현재 장기 역할·SHP/공간을 빌리는 세 맨 오 워 주문 본체다.</summary>
    private RawManoSpell? _worldManoSpell;
    /// <summary>실제 준비/반납 관문을 통과한 같은 Wind 본체다.</summary>
    public RawWindSpell WorldWindSpell { get { RequireBombSummonsWorld(); return _worldWindSpell!; } }
    /// <summary>현재 Wind Session 역할/188 spawns 뷰를 관측한다.</summary>
    public WindSpellState WorldWindSpellState { get { RequireBombSummonsWorld(); return _worldWindSpellState!; } }
    /// <summary>같은 실제 맨 오 워 본체를 관측한다.</summary>
    public RawManoSpell WorldManoSpell { get { RequireBombSummonsWorld(); return _worldManoSpell!; } }
    /// <summary>준비 전/실제 Host·Player 반납 뒤 첫 소환 효과를 거부한다.</summary>
    private void RequireBombSummonsWorld() { RequireFlyerPostPopWorld(); if (_worldWindSpell is null || _worldManoSpell is null) throw new InvalidOperationException("실제 Wind/맨 오 워 주문 소환 미설치"); }
    /// <summary>원문 new50의 같은 실제80BYTE caller 입력 또는 확보 실패다.</summary>
    private WindAviaryProcessFields? AllocateWorldWindState()
    {
        try { var fields = new WindAviaryProcessFields(); ClientAllocationBytes.ReadCurrent(fields.Bytes); return fields; } catch (OutOfMemoryException) { return null; }
    }
    /// <summary>현재 선택 TYPE의 실제 signed SHP 프레임0 높이/기준점과 원문 진단을 사용한다.</summary>
    private (short Height, short HotspotY) WorldManoHeader(int created, uint abstractValue, bool inlined)
    {
        RequireBombSummonsWorld(); byte type = Pool.Slot(created)[10]; var types = _terrainPopTypes!; var shapes = _terrainPopShapes!;
        if (type >= types.Count || type >= shapes.Count) throw new ArgumentOutOfRangeException(nameof(created), "맨 오 워 현재 헤더 TYPE 범위");
        OriginalTypeRecord record = types[type]; SquidDisplayShape shape = shapes[type]; int limit = unchecked(shape.FrameCount * ((record.Flags1 & 0x440000) != 0 ? 2 : 1));
        if (limit < 1) _surfaceStorage!.RecordDisplayFrameError(type, 0, abstractValue);
        if (limit < 1 || !shape.Loaded || record.MaxHitPoints is -0x22222223 or -0x32323233) _surfaceStorage!.AssertDisplay("frameCheck( abstract, frame, false )", inlined ? @"c:\ns\o\rifttype.h" : @"..\o\rifttype.h", 0xe1);
        SquidDisplayFrame frame = shapes[type].Frames[0]; return (frame.Height, frame.HotspotY);
    }
    /// <summary>현재 장기 spawns를 빌리며 실제 준비된 공장/소유권·비행 후처리와 한 번 결합한다.</summary>
    public void BuildBombSummonsWorldDevices(Func<double> wallSeconds)
    {
        ArgumentNullException.ThrowIfNull(wallSeconds); RequireFlyerPostPopWorld(); if (_worldWindSpell is not null || _worldManoSpell is not null) throw new InvalidOperationException("실제 주문 소환 중복 설치");
        var storage = _surfaceStorage!; int[] counts = storage.BombSpawns(); var factory = _fortFactory ?? throw new InvalidOperationException("주문 소환 실제 공장 미연결"); var lookup = new RawContainedLookup(Pool, DestroyWorldObject);
        var state = new WindSpellState(counts, _worldWindSpellProcessType);
        _worldWindSpellState = state; _worldWindSpell = new(Pool, () => Gameplay.Authority.Server, () => PlayerProcessClock.Now, state, new()
        {
            Exists = (parent, type) => { RequireBombSummonsWorld(); return lookup.Find(parent, type) != 0; }, Allocate = AllocateWorldWindState,
            Attach = (fields, parent, type, flags) => { RequireBombSummonsWorld(); _ = PlayerProcesses.Attach(new WindAviaryProcess(WindAviaryBody, fields), type, parent, flags); },
        });
        _worldManoSpell = new(Pool, () => Gameplay.Authority.Server, counts, new()
        {
            WallSeconds = () => { RequireBombSummonsWorld(); return wallSeconds(); }, SpellType = GameAux.ManoSpellType, FlyerType = () => GameAux.RainFlyerTypeBox.Value,
            Create = (type, flags) => { RequireBombSummonsWorld(); return factory.Create(type, (SidAllocation)flags); }, Owner = (created, table, owner) => { RequireBombSummonsWorld(); SetFortObjectOwner(created, owner); },
            // 원문처럼 같은 세션의 이웃 탐색기에서 현재 발자국 중심을 읽는다.
            Header = WorldManoHeader, Center = parent => { RequireBombSummonsWorld(); float[] point = (_islandNeighbors ?? throw new InvalidOperationException("실제 이웃 중심 미연결")).Center(parent); return (point[0], point[1]); }, Pop = (created, table, x, y, flags) => { RequireBombSummonsWorld(); PopWorldObject(created, x, y, flags); },
        });
        BindWindAviaryProcessDevices();
    }
    /// <summary>항상false를 반환하지만 자격 호출 자체의 실제 Wind 생성 부수 효과를 실행한다.</summary>
    public bool MayTargetWorldWindSpell(int parent) { RequireBombSummonsWorld(); return _worldWindSpell!.MayTarget(parent); }
    /// <summary>현재 QA가 같은 운반체에서 실제 맨 오 워 소환 부수 효과를 실행한다.</summary>
    public bool MayTargetWorldManoSpell(int parent, int target) { RequireBombSummonsWorld(); return _worldManoSpell!.MayTarget(parent, target); }
    /// <summary>Host 자식 정리 뒤 현재 Session의 소환 본체 참조만 반납한다.</summary>
    private void ReleaseBombSummonsWorld() { _worldWindSpell = null; _worldWindSpellState = null; _worldManoSpell = null; }
}
