using Netstorm.Client.Gump;

// 참가자 생성이 기존 메타 객체와 동일한 UI 소유자를 사용하게 한다.
namespace Netstorm.Client;

/// <summary>참가자 생성의 실제 Pool·이름표·루트 장치다.</summary>
public sealed class ClientMetaParticipantConstructDevices
{
    /// <summary>현재 객체 공장과 원문 진단 소유자다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>현재 메타 객체 표시 장치다.</summary>
    private readonly ClientMetaParticipantDevices _participants;
    /// <summary>같은 UI의 참가자 이름표 소유자다.</summary>
    private readonly ClientMetaSceneLabelDevices _labels;
    /// <summary>현재 실제 공통 Gump 트리다.</summary>
    private readonly Func<GumpButtonTree> _tree;

    /// <summary>장기 소유자와 현재 장치 조회자를 보관하며 객체를 미리 만들지 않는다.</summary>
    public ClientMetaParticipantConstructDevices(ClientSurfaceGlobals surface, ClientMetaParticipantDevices participants,
        ClientMetaSceneLabelDevices labels, Func<GumpButtonTree> tree)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface)); _participants = participants ?? throw new ArgumentNullException(nameof(participants));
        _labels = labels ?? throw new ArgumentNullException(nameof(labels)); _tree = tree ?? throw new ArgumentNullException(nameof(tree));
        if (!labels.UsesSurface(surface) || !participants.UsesSurface(surface)) throw new ArgumentException("참가자 생성의 표면 소유자 불일치");
    }

    /// <summary>현재 공장과 표시·이름표 효과를 생성 부모의 실제 선택 순서에 제공한다.</summary>
    public void Bind(ClientMetaParticipantConstructHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        var display = _participants.Hooks(); var labels = _labels.Hooks().Label;
        hooks.Create = (type, flags) => checked((uint)_surface.Storage.CreateAsset(type, flags));
        hooks.Display = new()
        {
            Assertion = _surface.Storage.AssertDisplay, SetKind = display.SetKind, Raw = display.Raw,
            PaintOwner = display.PaintOwner, Move = display.Move, ReplaceText = display.ReplaceText,
            Gump = token => (_tree().Node(token) ?? throw new InvalidOperationException("참가자 생성의 실제 이름표 없음")).Serial,
            Attach = (token, x, y, parent, mode) => (display.Attach ?? throw new InvalidOperationException("참가자 생성의 실제 Attach 없음"))(token, x, y, parent, mode),
            CreateName = _labels.CreateParticipantName,
            Selectable = _labels.SetParticipantSelectable, Scrollable = _labels.SetParticipantScrollable,
            Reference = labels.Reference, Root = () => _tree().Create.Entries[0],
        };
    }
}
