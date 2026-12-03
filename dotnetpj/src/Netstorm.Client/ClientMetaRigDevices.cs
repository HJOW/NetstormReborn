using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 장기 Surface와 매번 현재 UI·화면을 섬 Rig에 공급한다.
namespace Netstorm.Client;

/// <summary>원본 ClientRendererFrame의 섬 Rig 장치와 실제 Host 공장 경계다.</summary>
public sealed class ClientMetaRigDevices
{
    /// <summary>같은 장기 Pool·시계·게임 전역이다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>Rig 수명보다 오래 사는 실제 CS 이미지와 투영 소유자다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>매 호출 다시 읽는 현재 화면과 렌더러다.</summary>
    private readonly Func<MetaProjectionView> _view;
    /// <summary>이전 UI를 붙잡지 않고 매 효과 선택하는 실제 Gump 트리다.</summary>
    private readonly Func<GumpButtonTree> _tree;

    /// <summary>같은 장기 owner와 현재 UI/화면 getter를 보관하며 객체를 생성하지 않는다.</summary>
    public ClientMetaRigDevices(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge,
        Func<MetaProjectionView> view, Func<GumpButtonTree> tree)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface)); _challenge = challenge ?? throw new ArgumentNullException(nameof(challenge));
        _view = view ?? throw new ArgumentNullException(nameof(view)); _tree = tree ?? throw new ArgumentNullException(nameof(tree));
    }

    /// <summary>DWORD SID의 실제 풀 범위를 검사한 뒤에만 원문 WORD 주소로 사용한다.</summary>
    private int Sid(uint value)
    {
        if (value > ushort.MaxValue || value >= _surface.Storage.Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(value), "메타 Rig의 실제 SID 물리 범위");
        return (int)value;
    }
    /// <summary>할당·활성 여부의 별도 관문 없이 같은 Pool 물리를 빌린다.</summary>
    private Memory<byte> Raw(uint value)
    {
        int sid = Sid(value); RawSidPool pool = _surface.Storage.Pool; _ = pool.Slot(sid);
        return pool.PhysicalMemory.Slice(checked(sid * pool.SlotStride), pool.SlotStride);
    }
    /// <summary>현재 Gump 등록 ID의 같은 토큰을 조회한다.</summary>
    private uint Registered(GumpButtonTree tree, uint id)
    {
        if (id >= tree.Create.Entries.Length) throw new ArgumentOutOfRangeException(nameof(id), "메타 Rig의 Gump 등록 ID 물리 범위");
        return tree.Create.Entries[id];
    }
    /// <summary>현재 등록된 노드만 반환하며 빈 등록은 null이다.</summary>
    private GumpCreateNode? FindGump(uint id)
    {
        GumpButtonTree tree = _tree(); uint token = Registered(tree, id); return token == 0 ? null : tree.Node(token);
    }
    /// <summary>호출 시점의 등록 토큰을 다시 찾아 실제 지연 삭제한다.</summary>
    private void KillGump(uint id)
    {
        GumpButtonTree tree = _tree(); uint token = Registered(tree, id);
        if (token == 0) throw new InvalidOperationException("Rig가 선택한 실제 Gump 등록이 반납됨");
        tree.Lifetime.Kill(token);
    }
    /// <summary>현재 Session과 전체 Runtime을 호출 동안 보유해 가상 삭제한다.</summary>
    private void Destroy(uint sid, uint flags)
    {
        HostSession session = _surface.Gameplay.RequireSession(); using IDisposable pin = _surface.Gameplay.PinCurrentRuntime(session);
        session.DestroyWorldObject(Sid(sid), flags);
    }
    /// <summary>현재 UI와 카메라·시계·CS 장기 상태를 조회한다.</summary>
    public NativeIslandRigGlobals Globals() => new()
    {
        Challenge = _challenge, Projection = _challenge.Projection, View = _view(), Capacity = checked((uint)_surface.Storage.Pool.Capacity),
        Now = () => _surface.Clock.GameTime.Value, Fast = () => _surface.Gameplay.Player.Special,
    };
    /// <summary>현재 Pool·권한·실제 UI·선택된 World 효과만 연결한다.</summary>
    public NativeIslandRigHooks Hooks() => new()
    {
        Gumps = new()
        {
            Raw = Raw, Checking = () => _surface.Storage.Checking().Read() != 0,
            Metamap = () => _surface.Storage.OwnerMode.Challenge, Boss = () => _surface.Gameplay.Authority.Boss,
            ExcludedType = () => _surface.Gameplay.GameAux.DependFormType, ProcessTypeEnd = () => _surface.Gameplay.GameAux.ProcessTypeEnd,
            FindGump = FindGump, KillGump = KillGump, Assertion = _surface.Storage.AssertDisplay,
        },
        Unpop = (sid, flags) => _surface.Storage.UnpopAsset(Sid(sid), flags),
        SetKind = (sid, kind) => _surface.Storage.SetAssetKind(Sid(sid), kind),
        Destroy = Destroy, Move = (sid, x, y, flags) => _surface.Storage.PopAsset(Sid(sid), x, y, flags),
    };
    /// <summary>같은 장기 Kernel/Host에서 현재 부모 Rig를 얻거나 실제로 부착한다.</summary>
    public NativeIslandRig Acquire(uint sid, float height, uint kill)
    {
        _ = Sid(sid);
        return NativeIslandRigFactory.FindOrCreate(_surface.Processes.Host(), _surface.Kernel, sid, height, kill, Globals, Hooks())
            ?? throw new InvalidOperationException("실제 메타 IslandRig 생성·부착 실패");
    }
    /// <summary>같은 현재 참가자 객체의 Rig를 얻어 기록된 목표 좌표로 이동시킨다.</summary>
    public void MoveParticipant(ReadOnlyMemory<byte> participant)
    {
        uint sid = BinaryPrimitives.ReadUInt32LittleEndian(participant.Span.Slice(0xb8, 4));
        NativeIslandRigFactory.MoveParticipant(Acquire(sid, 0, 0), participant);
    }
    /// <summary>현재 실제 객체의 가상 표시 갱신을 실행한다.</summary>
    public void RefreshObject(uint sid)
    {
        Memory<byte> raw = Raw(sid); _surface.Storage.DisplayExecutor().Update(raw.Span);
    }
    /// <summary>지정 전투 하나만 같은 현재 Pool·투영·표시 장치로 갱신한다.</summary>
    public void UpdateBattle(uint battle, uint screenFlags)
    {
        NativeIslandRigHooks current = Hooks();
        NativeMetaBattle.Update(_challenge, _challenge.Projection, _view, screenFlags, battle, new()
        {
            Raw = current.Gumps.Raw, Unpop = current.Unpop, SetKind = current.SetKind, Move = current.Move,
        });
    }
}
