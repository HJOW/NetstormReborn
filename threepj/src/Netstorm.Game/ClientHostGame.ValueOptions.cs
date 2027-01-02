// 실제 시작/State 부모가 같은 현재 옵션 하위 몸체를 빌리는 입구다.
namespace Netstorm.Client.Host;

/// <summary>다섯 값 해석과 실제 소유자를 연결한다. 전체435220/표시·언어·음향 재해석과 구별한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 Config/Client 값을 빌린다. 자산 없는 독립 화면은 미설치다.</summary>
    private readonly ClientValueOptions? _nativeValueOptions;
    /// <summary>State/Session 반납 뒤에도 같은 저장 억제 DWORD를 반환한다.</summary>
    public Netstorm.Core.Original.UIntBox ReadOnlyFortOption => _stateResources.ReadOnlyForts;
    /// <summary>복원된 다섯 하위 해석과 채팅 입력 전환 값을 원문 상대 순서로 읽는다. 전체 옵션 부모를 대신하지 않는다.</summary>
    public void InterpretNativeValueOptions()
    {
        var values = _nativeValueOptions ?? throw new InvalidOperationException("값 옵션의 실제 시작 설정 미설치");
        values.InterpretCursor(); values.InterpretMainMenu();
        _chatWindowGlobals.ReadOptions((_startup ?? throw new InvalidOperationException("채팅 값 옵션의 실제 설정 미설치")).Configuration);
        values.InterpretFortFiles(); values.InterpretScriptMenu(); values.InterpretNetwork();
    }

    /// <summary>설정 변경 알림에 건 메인 메뉴 값 재해석이다. 호스트를 닫을 때 같은 대리자를 뺀다.</summary>
    private Action? _mainMenuValuesOnChanged;

    /// <summary>설정이 바뀔 때마다 시작 팁 여부·팁 번호·자동 데모를 현재 값으로 다시 읽게 한다.</summary>
    /// <remarks>
    /// 사용법: 시작할 때 값을 처음 읽은 뒤 한 번 부른다. 근거: cpppj ClientMain.cpp의 configuration_.onChanged다.
    /// 이전에는 시작과 화면 전환 때만 읽어서, 마지막 팁의 번호 초기화가 "다음 팁"에 반영되지 않아 계속 "더 이상 팁이 없습니다!"가 나왔고,
    /// 옵션에서 바꾼 자동 데모도 메인 메뉴에 머무는 동안 적용되지 않았다. 2026-12-30 DN 2.510(DN-TIP-1)에서 고쳤다.
    /// </remarks>
    private void BindNativeMainMenuValues()
    {
        if (_startup is null || _nativeValueOptions is not { } values) return;
        _mainMenuValuesOnChanged = values.InterpretMainMenu; _startup.Configuration.OnChanged += _mainMenuValuesOnChanged;
    }

    /// <summary>설정 변경 알림에서 메인 메뉴 값 재해석을 뺀다.</summary>
    private void ReleaseNativeMainMenuValues()
    {
        if (_startup is not null && _mainMenuValuesOnChanged is not null) _startup.Configuration.OnChanged -= _mainMenuValuesOnChanged;
        _mainMenuValuesOnChanged = null;
    }
}
