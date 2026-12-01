using Netstorm.Client.Display;

// 같은 장기 텍스트 owner가 비용 표시의 단일 처리기와 수명을 소유한다.
namespace Netstorm.Client.Host;

/// <summary>공통 문자와 비용 표시의 단일 설치 경계다.</summary>
public sealed partial class HostHtmlText
{
    /// <summary>현재 같은 트리의 비용 표시 처리기다.</summary>
    private HostFloatingSpGump? _floatingSp;
    /// <summary>같은 문자·메뉴·시계·월드 투영을 빌리는 비용 표시를 한 번 설치한다.</summary>
    public HostFloatingSpGump BindFloatingSp(HostHtmlMenus menus, Func<double> now, Func<uint, ScreenPoint> project, Action changed)
    {
        if (_floatingSp is not null) throw new InvalidOperationException("비용 표시 중복 설치");
        return _floatingSp = new HostFloatingSpGump(this, menus, now, project, changed);
    }
}
