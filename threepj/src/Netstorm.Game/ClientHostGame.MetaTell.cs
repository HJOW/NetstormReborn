// 메타 상태가 실제 HTML 공장의 결과 serial을 현재 Game에 전달한다.
namespace Netstorm.Client.Host;

/// <summary>UberMeta.inc의 메타 Tell 호출과 실제 HTML 소유자 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 설정과 선택 미션에서 Tell을 열고 실제 창 serial을 반환한다.</summary>
    /// <param name="section">현재 Tell 섹션과 선택 인자다.</param>
    /// <returns>실제 생성기가 반환한 serial이며 없으면 0이다.</returns>
    public uint ShowNativeMetaTell(string section)
    {
        ArgumentNullException.ThrowIfNull(section);
        var windows = _htmlWindows ?? throw new InvalidOperationException("메타 Tell의 실제 HTML 창 장치 없음");
        var factory = _htmlFactory ?? throw new InvalidOperationException("메타 Tell의 실제 HTML 공장 없음");
        windows.SetMapView(NativeMapView);
        var result = factory.ShowTell(section, 0, name => CurrentMissionScript?.Section(name));
        if (!result.Found) WriteNativeDiagnosticLog(0x1d, "TELL cannot find \"" + section + "\".\n");
        _menuDirty = true;
        return result.Serial;
    }
}
