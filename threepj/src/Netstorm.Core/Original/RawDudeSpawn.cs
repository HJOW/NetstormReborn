using System.Buffers.Binary;
using Netstorm.Core.Simulation;

// 실제 Dude 생성의 현재 한도·차단·공장·소유자·공간 등록 순서를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>cpppj/src/o/RawDudeSpawn.cpp의 00450a20/CD004e8b30 생성 부모다.</summary>
public sealed class RawDudeSpawn
{
    /// <summary>CD 원문 Dude 생성자가 마지막으로 기록하는 가상 표다.</summary>
    private const uint CdDudeVtable = 0x005072f0;
    /// <summary>생성과 최초 Pop 목록이 공유하는 실제 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>원문 할당/생성자/가상 후처리의 실제 공장이다.</summary>
    private readonly RawSquidFactory _factory;
    /// <summary>실제 가상74의 공통 소유자 몸체다.</summary>
    private readonly SquidOwner _owner;
    /// <summary>기존 DudePostPop과 같은 population·차단·타입 전역이다.</summary>
    private readonly DudeSpawnState _state;
    /// <summary>같은 실제 SHP·해시·후처리로 이어지는 Pop 장치다.</summary>
    private readonly Action<int, float, float, uint>? _pop;

    /// <summary>기존 같은 Pool의 공장/소유자와 실제 Pop을 빌린다. 생성 시 장치를 실행하지 않는다.</summary>
    public RawDudeSpawn(RawSidPool pool, RawSquidFactory factory, SquidOwner owner, DudeSpawnState state, Action<int, float, float, uint>? pop)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(factory); ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(state);
        if (!ReferenceEquals(pool, factory.Pool) || !ReferenceEquals(pool, owner.Pool)) throw new ArgumentException("Dude spawn/factory/owner SID 풀 불일치");
        Pool = pool; _factory = factory; _owner = owner; _state = state; _pop = pop;
    }

    /// <summary>현재 생성 한도→차단→공장(type,2)→frame0→owner→Pop을 수행하고 자연 실패는0을 반환한다.</summary>
    public int Spawn(float x, float y, uint owner)
    {
        bool patch = Pool.Edition == OriginalEdition.Patch1078;
        if (patch)
        {
            uint used = _state.Population.Count, capacity = _state.Population.Capacity;
            if (unchecked((int)used) >= unchecked((int)capacity) || _state.Blocked) return 0;
        }
        else
        {
            _ = _state.Population.Items();
            if (_state.Population.Count >= _state.Population.Storage.Length || _state.Blocked) return 0;
            if (!float.IsFinite(x) || !float.IsFinite(y)) throw new ArgumentException("Dude spawn 유한 좌표 오류");
        }
        int sid = _factory.Create(_state.DudeType, SidAllocation.Client);
        Span<byte> raw = patch ? Pool.RawSlot(sid) : Pool.AllocatedBytes(sid);
        if (!patch && (raw[10] != _state.DudeType || BinaryPrimitives.ReadUInt32LittleEndian(raw) != CdDudeVtable))
            throw new InvalidOperationException("Dude spawn 실제 생성자 타입/가상 표 오류");
        if (patch) BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], 0); else raw[34] = 0;
        _owner.Set(sid, owner);
        (_pop ?? throw new InvalidOperationException("Dude 생성의 실제 Pop 미연결"))(sid, x, y, 0); return sid;
    }
}
