// 실제 시작 감지와 이후 설정/State가 같은 언어 소유자를 빌린다.
using Netstorm.Client.Display;
// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>현재 언어 번호와 용어표 수명을 콘텐츠/Session 교체에서 유지한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>HostStartupScene가 설정 전에 감지한 같은 소유자다.</summary>
    private readonly ClientLanguageGlobals _nativeLanguageGlobals;
    /// <summary>같은 Config와 실제 용어표 적재의 구독 수명이다.</summary>
    private readonly ClientLanguageOptions? _nativeLanguageOptions;
    /// <summary>조회 자체로 언어/파일/설정을 변경하지 않는 같은 전역이다.</summary>
    public ClientLanguageGlobals LanguageGlobals => _nativeLanguageGlobals;
    /// <summary>실제 전체 옵션 부모가 원문 위치에서 재사용할 언어 부분 해석이다.</summary>
    public void InterpretNativeLanguageOptions() => (_nativeLanguageOptions ?? throw new InvalidOperationException("현재 언어의 실제 설정 장치 미설치")).Interpret();
    /// <summary>언어 변경 등록에서 한 번 해제할 같은 현재 언어 글꼴 적용 대리자다.</summary>
    private Action? _applyExtendedFontOnLanguageChanged;
    /// <summary>마지막으로 적용한 글꼴 언어 번호다. 같은 언어의 다른 설정 변경에서 확장 캐시를 헛되이 지우지 않는다.</summary>
    private uint? _appliedExtendedFontLanguage;

    /// <summary>현재 설치 언어에 맞춰 확장 글꼴과 한국어·일본어 라틴 일반 굵기를 적용한다.</summary>
    /// <remarks>사용법은 메인 메뉴 글꼴을 만든 직후와 설정의 현재 언어가 바뀔 때 호출한다.
    /// 2026-12-22 DN-FONT-1에서 cpppj 1494~1495의 ApplyExtendedFontForLanguage를 옮겼다.
    /// 한국어·일본어는 모든 슬롯·굵은 스타일에서 weight 400과 갈무리11 일반 파일을 쓰고, 다른 언어는 기존 굵기를 보존한다.
    /// 일본어는 fonts 디렉토리의 Noto Sans JP를 굵기 400으로 쓴다. 파일이 없거나 이 운영체제에서 그릴 수 없으면 일본어 글자도 가진 갈무리11로 대신한다(2026-12-26 DN 2.475, DN-LANG-3).</remarks>
    public void ApplyExtendedFontForLanguage()
    {
        if (_mainMenu is null || _startup is null) return;
        int current = _nativeLanguageGlobals.Current.Value;
        uint number = current >= 0 ? unchecked((uint)current)
            : ClientSurfaceGlobals.RootLanguageNumber(_startup.Configuration.Configuration.Get("currentLanguage"));
        if (_appliedExtendedFontLanguage == number) return;
        _appliedExtendedFontLanguage = number;
        bool regularWeight = RootLanguageNumbers.IsExtended(number);
        if (number == RootLanguageNumbers.Japanese && JapaneseFontFamily.FindFile(AppContext.BaseDirectory) is { } japanese && WindowsBitmapFont.RegisterPrivateFile(japanese))
        {
            _mainMenu.Tree.Fonts.SetExtendedFace(JapaneseFontFamily.Name, japanese, regularWeight: true);
            return;
        }
        _mainMenu.Tree.Fonts.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile, regularWeight);
    }

    /// <summary>메인 메뉴 글꼴에 현재 언어를 적용하고 이후 설정 변경에도 추적한다.</summary>
    /// <remarks>2026-12-22 DN-FONT-1에서 추가했다. 해제는 Dispose에서 같은 대리자를 뺀다.</remarks>
    private void BindExtendedFontLanguage()
    {
        if (_startup is null) return;
        _applyExtendedFontOnLanguageChanged = ApplyExtendedFontForLanguage;
        _startup.Configuration.OnChanged += _applyExtendedFontOnLanguageChanged;
        ApplyExtendedFontForLanguage();
    }

    /// <summary>설정 변경 구독을 해제한다.</summary>
    /// <remarks>2026-12-22 DN-FONT-1에서 추가했다.</remarks>
    private void ReleaseExtendedFontLanguage()
    {
        if (_startup is not null && _applyExtendedFontOnLanguageChanged is not null)
            _startup.Configuration.OnChanged -= _applyExtendedFontOnLanguageChanged;
        _applyExtendedFontOnLanguageChanged = null;
    }
}
