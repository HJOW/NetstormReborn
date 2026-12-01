// 건설 비용과 원격 Tell의 현재 창을 기존 HTML 메뉴에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>실제 Client의 현재 메뉴에 원문 BYTE Tell 이름을 전달한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>Tell이 없으면 원문처럼 누락을 기록하고 현재 창을 만들지 않는다.</summary>
    private void ShowNativeConstructionTell(string target)
    {
        var input = _menuInput ?? throw new InvalidOperationException("건설 안내의 실제 현재 Tell 메뉴 미연결");
        if (!input.TryShowTell(target)) ErrorLog.Note("TELL cannot find \"" + target + "\".");
    }
}
