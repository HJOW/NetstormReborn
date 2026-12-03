using Netstorm.Client.Gump;

// 현재 실제 Pool·자산 공장·게임 난수를 원격 구역 마커에 연결한다.
namespace Netstorm.Client;

/// <summary>메타 구역 마커의 실제 생성·프레임·표시 장치다.</summary>
public sealed class ClientMetaSceneMarkerDevices
{
    /// <summary>같은 장기 Pool과 실제 자산 공장이다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>같은 메타 CS와 투영이다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>같은 Client의 현재 게임 난수다.</summary>
    private readonly ClientRandomGlobals _random;
    /// <summary>현재 화면을 선택한다.</summary>
    private readonly Func<MetaProjectionView> _view;
    /// <summary>현재 Gump 트리를 선택한다.</summary>
    private readonly Func<GumpButtonTree> _tree;

    /// <summary>같은 Client의 장기 소유자와 현재 UI 조회 함수를 보관한다.</summary>
    public ClientMetaSceneMarkerDevices(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge, ClientRandomGlobals random,
        Func<MetaProjectionView> view, Func<GumpButtonTree> tree)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface));
        _challenge = challenge ?? throw new ArgumentNullException(nameof(challenge));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _tree = tree ?? throw new ArgumentNullException(nameof(tree));
    }

    /// <summary>현재 실제 SID의 TYPE이 가리키는 SHP 프레임 개수를 읽는다.</summary>
    private uint FrameCount(Func<uint, Memory<byte>> raw, uint sid)
    {
        byte type = raw(sid).Span[10];
        if (type >= _surface.Storage.Shapes.Count) throw new ArgumentOutOfRangeException(nameof(sid), "메타 마커의 현재 TYPE/SHP 범위");
        return unchecked((uint)_surface.Storage.Shapes[type].FrameCount);
    }

    /// <summary>같은 공장·풀·난수와 현재 표시 장치만 실제 호출 위치에 제공한다.</summary>
    public NativeMetaSceneMarkerHooks Hooks(Action<Memory<byte>, uint>? labels = null)
    {
        var rig = new ClientMetaRigDevices(_surface, _challenge, _view, _tree).Hooks();
        return new()
        {
            Create = (type, flags) => checked((uint)_surface.Storage.CreateAsset(type, flags)),
            FrameCount = sid => FrameCount(rig.Gumps.Raw, sid), SelectFrame = count => _random.Game.Next(count),
            Raw = rig.Gumps.Raw, Unpop = rig.Unpop, SetKind = rig.SetKind, Move = rig.Move, Labels = labels,
        };
    }
}
