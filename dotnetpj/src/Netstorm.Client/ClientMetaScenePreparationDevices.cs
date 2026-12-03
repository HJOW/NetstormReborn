using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;

// 메타 장면 선행 본체에 같은 실제 Client의 객체·화면·자산을 연결한다.
namespace Netstorm.Client;

/// <summary>현재 구역·참가자·전투와 표식 자산의 실제 선행 장치다.</summary>
public sealed class ClientMetaScenePreparationDevices
{
    /// <summary>현재 Pool과 카메라를 소유한 실제 Client다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>같은 장기 CS와 투영이다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>같은 Client의 구역 기록이다.</summary>
    private readonly ClientLocalStateGlobals _local;
    /// <summary>현재 배경 갱신 수명이다.</summary>
    private readonly ClientKencloudGlobals _cloud;
    /// <summary>현재 Gump 트리다.</summary>
    private readonly Func<GumpButtonTree> _tree;
    /// <summary>현재 여러 줄 문자 장치다.</summary>
    private readonly Func<HostHtmlText> _text;
    /// <summary>현재 화면과 팔레트다.</summary>
    private readonly Func<Screen> _screen;
    /// <summary>현재 언어의 표시 문자열이다.</summary>
    private readonly Func<string, string> _translate;

    /// <summary>같은 장기 소유자와 현재 장치 조회 함수를 보관한다.</summary>
    public ClientMetaScenePreparationDevices(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge, ClientLocalStateGlobals local,
        ClientKencloudGlobals cloud, Func<GumpButtonTree> tree, Func<HostHtmlText> text, Func<Screen> screen, Func<string, string> translate)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface));
        _challenge = challenge ?? throw new ArgumentNullException(nameof(challenge));
        _local = local ?? throw new ArgumentNullException(nameof(local));
        _cloud = cloud ?? throw new ArgumentNullException(nameof(cloud));
        _tree = tree ?? throw new ArgumentNullException(nameof(tree));
        _text = text ?? throw new ArgumentNullException(nameof(text));
        _screen = screen ?? throw new ArgumentNullException(nameof(screen));
        _translate = translate ?? throw new ArgumentNullException(nameof(translate));
        if (!ReferenceEquals(local.Gameplay, surface.Gameplay) || !ReferenceEquals(local, surface.Clock.LocalState))
            throw new ArgumentException("메타 장면의 실제 Client 소유자 불일치", nameof(local));
    }

    /// <summary>부모가 보유한 같은 현재 화면 뷰에서 실제 선행 효과를 실행한다.</summary>
    public MetaScenePreparation? Prepare(MetaProjectionView view)
    {
        var rig = new ClientMetaRigDevices(_surface, _challenge, () => view, _tree);
        var participant = new ClientMetaParticipantDevices(_surface, _challenge, _local, _tree, _text, _screen, () => view, _translate);
        var globals = new NativeMetaScenePreparationGlobals
        {
            Challenge = _challenge, Zones = _local.MetaZoneRecords, PlayerKnown = () => _surface.Gameplay.Player.PlayerKnown,
            GlyphType = () => _challenge.ZoneGlyphType,
            White = () => _screen().Colors().Basic[7], Green = () => _screen().Colors().Basic[2], Black = () => _screen().Colors().Basic[0],
        };
        var hooks = new NativeMetaScenePreparationHooks
        {
            Denominator = value => _surface.Gameplay.Camera.SelectDenominator(value, _cloud.WorldRedrawBox),
            Destroy = (sid, flags) => rig.Hooks().Destroy!(sid, flags),
            Participant = participant.Update,
            Battle = index => rig.UpdateBattle(index, _screen().Flags),
            GlyphExtent = type => NativeMetaSceneGlyph.Extent(_surface.Storage, type),
        };
        return NativeMetaScenePreparation.Prepare(globals, hooks);
    }
}
