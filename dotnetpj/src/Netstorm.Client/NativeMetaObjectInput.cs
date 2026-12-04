using System.Globalization;
using Netstorm.Client.Input;

// 메타 영역 입력의 원문 명령값과 확인 요청을 처리한다.
namespace Netstorm.Client;

/// <summary>cpppj/src/client/NativeMetaObjectInput.cpp의 메타 명령 경계다.</summary>
public static class NativeMetaObjectInput
{
    /// <summary>10.78 원본 주소에 해당하는 네 명령 DWORD를 반환한다.</summary>
    /// <param name="address">보호 실행 파일의 원본 명령 주소다.</param>
    /// <returns>등록된 명령이 없으면 null이다.</returns>
    public static uint? CommandValue(uint address) => address switch
    {
        0x542754u => 0x02000017u,
        0x542ac0u => 0x020000f3u,
        0x5428a4u => 0x0200006bu,
        0x542a94u => 0x020000e8u,
        _ => null,
    };

    /// <summary>영역 하강 명령만 소비하고 누를 때 현재 부호 있는 영역 번호를 확인 창에 전달한다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="tell">같은 현재 UI의 확인 창 장치다.</param>
    /// <returns>영역 하강 명령이면 참이다.</returns>
    public static bool DispatchZoneRequest(InputEvent input, Action<string>? tell)
    {
        if ((input.Code & 0x03ffffffu) != 0x020000e8u) return false;
        if ((input.Code & InputCode.Release) == 0)
            (tell ?? throw new InvalidOperationException("메타 영역 확인의 실제 Tell 장치 미연결"))(
                "QueryDecendToChalLevel(" + input.Y.ToString(CultureInfo.InvariantCulture) + ")");
        return true;
    }
}
