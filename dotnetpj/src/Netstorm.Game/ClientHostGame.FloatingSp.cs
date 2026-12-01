using Netstorm.Client.Gump;

// 현재 공통 문자와 Native 물리·게임 시계·카메라에 비용 표시를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Game이 장기 소유하는 원본 비용 표시다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 공통 Gump 트리와 문자 owner가 보유하는 표시기다.</summary>
    private HostFloatingSpGump? _nativeFloatingSp;
    /// <summary>실제 Native 풀과 현재 카메라·게임 시계에 비용 표시를 한 번 연결한다.</summary>
    private void InitializeNativeFloatingSp()
    {
        if (_nativeFloatingSp is not null) throw new InvalidOperationException("실제 비용 표시 중복 설치");
        var text = _htmlText ?? throw new InvalidOperationException("비용 표시의 실제 문자 owner 미설치");
        var menus = _htmlMenus ?? throw new InvalidOperationException("비용 표시의 실제 메뉴 owner 미설치");
        _nativeFloatingSp = text.BindFloatingSp(menus, () => _clientClock.GameTime.Value,
            sid => GumpFormBinding.ProjectGumpObject(_surfaceGlobals.Storage.Pool, _gameplay.Camera.Snapshot, sid), () => _menuDirty = true);
    }
    /// <summary>현재 공통 트리에 원본 비용을 표시한다.</summary>
    private void ShowNativeFloatingSp(int cost, int x, int y, uint reference) =>
        _ = (_nativeFloatingSp ?? throw new InvalidOperationException("실제 비용 표시 미설치")).Show(cost, x, y, reference);
}
