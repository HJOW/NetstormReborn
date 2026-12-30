using System.Runtime.InteropServices;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // 실제 Game의 도움말 입력·창·현재 자산을 같은 UI에 연결한다.

/// <summary>원본 전용 도움말 장치를 Game의 공통 UI와 현재 세션에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>전용 창과 부분 생성 노드의 실제 소유자다.</summary>
    private HostQuickHelpNodes? _quickHelpNodes;
    /// <summary>같은 실제 SHP와 공통 출력 등록이다.</summary>
    private HostQuickHelpPictures? _quickHelpPictures;
    /// <summary>전용 창의 원본 입력과 이력이다.</summary>
    private HostQuickHelpInput? _quickHelpInput;
    /// <summary>본문 링크의 실제 현재 수명을 보유한다.</summary>
    private HostQuickHelpRender? _quickHelpRender;
    /// <summary>현재 전용 창과 언어별 파일 캐시다.</summary>
    private HostQuickHelpWindow? _quickHelpWindow;
    /// <summary>현재 전용 도움말 파일 캐시의 언어 이름이다.</summary>
    private string? _quickHelpLanguage;

    /// <summary>현재 문자열을 원본 표시 바이트 문자열로 인코딩한다.</summary>
    private static string QuickHelpBytes(string value) => Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(value));
    /// <summary>원본 표시 바이트 문자열을 현재 Unicode 값으로 해석한다.</summary>
    private static string QuickHelpText(string value) => ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(value));

    /// <summary>현재 도움말의 정적·링크·소유 문자열과 스크립트 고리를 구분한다.</summary>
    private string ResolveNativeQuickHelpText(uint token)
    {
        if (token == 0) return "";
        if (token == NativeKnowledgeThemeHelpToken) return "themeHelp";
        if (token == 0x61000003u) return "F1Help";
        if (token == 0x61000004u) return TranslateNativeChatText("Sky Overview");
        if (token == 0x61000005u) return "minimapGump";
        if (token == 0x61000002u) return _localState.HelpWord.Value ?? throw new InvalidOperationException("도움말 제목의 현재 문자열 없음");
        if (_quickHelpRender?.TryResolveLink(token, out string linked) == true) return linked;
        if (token >= 0x61100000u && token < 0x62000000u) return (_mainMenu ?? throw new InvalidOperationException("도움말 문자열의 실제 트리 없음")).Tree.ReadOwnedText(token);
        return _scriptStrings.Resolve((token & 0xf0000000u) == 0x70000000u ? token & 0x0fffffffu : token);
    }

    /// <summary>현재 도움말 파일의 원본 바이트 또는 BOM UTF-8을 표시 바이트로 읽는다.</summary>
    private string? ReadNativeQuickHelpFile(string name)
    {
        var startup = _startup ?? throw new InvalidOperationException("도움말 파일의 실제 시작 장치 없음");
        byte[]? bytes = QuickHelpLocalizedFile.Read(startup.Files, QuickHelpText(name), AppContext.BaseDirectory); if (bytes is null) return null;
        return bytes.AsSpan().StartsWith(new byte[] { 0xef, 0xbb, 0xbf }) ? QuickHelpBytes(OriginalText.Decode(bytes)) : Encoding.Latin1.GetString(bytes);
    }

    /// <summary>Tell 창의 본문 링크(사용자 제작 캠페인 목록 등)를 창이 보관한 주소에서 읽어 도움말 링크와 같은 분배로 전달한다.</summary>
    /// <param name="token">HTML 창이 소비하는 링크 주소다.</param>
    /// <remarks>2026-12-19 2.286에서 링크를 누르면 "HTML 링크 명령 소비자 미연결"로 게임이 종료되던 결함을 고치려고 추가했다.
    /// 근거: cpppj RawMenuControls.cpp의 ActivateHtmlWindowLink → HelpLink다.</remarks>
    private void DispatchNativeHtmlWindowLink(uint token)
    {
        var parser = _htmlWindows?.Parser ?? throw new InvalidOperationException("HTML 링크의 실제 파서 없음");
        DispatchNativeQuickHelpLink(parser.Resolve(token));
    }

    /// <summary>현재 도움말 링크를 원본 내부 분배와 실제 스크립트 큐로 전달한다.</summary>
    private void DispatchNativeQuickHelpLink(string value)
    {
        HelpLinkPolicy.Dispatch(OriginalEdition.Patch1078, value, new()
        {
            Script = raw => ScriptCommand.QueueScriptCommand(raw, _driver.Input, _scriptStrings,
                new ScriptCommandHooks { Lookup = DialogScriptCommands.Lookup, Unknown = name => System.Diagnostics.Debug.WriteLine("도움말 스크립트 미연결: " + name) }),
            Help = (topic, mode, learn) => { RefreshNativeQuickHelpLanguage(); uint token = _scriptStrings.Store(topic); if (token > 0x0fffffffu) throw new OverflowException("도움말 문자열 별칭 범위 초과");
                (_quickHelpInput ?? throw new InvalidOperationException("도움말 실제 입력 없음")).Open(0x70000000u | token, (int)mode, learn); },
            // 외부 프로토콜(웹·메일 주소 등)은 AGENTS.md의 외부 접속 금지에 따라 실행하지 않고 기록만 남긴다. 게임은 계속한다.
            External = (original, _, _) => ErrorLog.Note("외부 링크 실행 안 함: " + original)
        });
    }

    /// <summary>현재 언어가 바뀌면 이전 창과 파일 캐시를 함께 반납한다.</summary>
    private void RefreshNativeQuickHelpLanguage()
    {
        string current = (_startup ?? throw new InvalidOperationException("도움말 현재 언어 설정 없음")).Configuration.Configuration.Get("currentLanguage") ?? "english";
        if (string.Equals(current, _quickHelpLanguage, StringComparison.OrdinalIgnoreCase)) return;
        if (_quickHelpLanguage is not null)
        {
            (_quickHelpNodes ?? throw new InvalidOperationException("도움말 언어 변경의 실제 노드 없음")).CloseAll();
            (_quickHelpWindow ?? throw new InvalidOperationException("도움말 언어 변경의 실제 창 없음")).InvalidateCache();
        }
        _quickHelpLanguage = current;
    }

    /// <summary>같은 Client의 공통 트리·파일·현재 TYPE와 도움말 창을 연결한다.</summary>
    private void InitializeNativeQuickHelp()
    {
        var menu = _mainMenu ?? throw new InvalidOperationException("도움말의 실제 메뉴 없음");
        var windows = _htmlWindows ?? throw new InvalidOperationException("도움말의 실제 HTML 없음");
        var text = _htmlText ?? throw new InvalidOperationException("도움말의 실제 다중 줄 없음");
        var menus = _htmlMenus ?? throw new InvalidOperationException("도움말의 실제 팝업 없음");
        var startup = _startup ?? throw new InvalidOperationException("도움말의 실제 파일 없음");
        var bodies = new HostQuickHelpBodies(menu, windows, text, _driver.Screen); var nodes = _quickHelpNodes = new(menu.Tree, bodies);
        // 도움말에 쓸 현재 소유자 번호와 소유색 표를 돌려준다.
        (uint Owner, uint[] Maps) CurrentOwner()
        {
            var memory = ColorSortInput.OwnerTables.Tokens;
            if (!MemoryMarshal.TryGetArray(memory, out ArraySegment<uint> segment) || segment.Offset != 0 || segment.Array is null || segment.Count != segment.Array.Length)
                throw new InvalidOperationException("도움말 현재 소유색의 실제 배열 없음");
            return (_gameplay.Player.BattleOwner, segment.Array);
        }
        // 원본 색 표 주소에 해당하는 색 변환 바이트를 돌려준다.
        byte[] Color(uint token) => token switch { 0x556038 => ColorSortInput.Maps[2], 0x556338 => ColorSortInput.Maps[5], 0x556438 => ColorSortInput.Maps[6], _ => ColorSortInput.OwnerTables.ColorToken(token) };
        var pictures = _quickHelpPictures = new(nodes, NativeTextPictures, CurrentOwner, Color);
        // 도움말 원문을 현재 언어로 번역한다.
        string Translate(string raw) => TranslateNativeChatText(QuickHelpText(raw));
        // 설정의 경로 규칙을 치환해 돌려준다.
        string Config(string key) => QuickHelpBytes(startup.Configuration.PathSpec(QuickHelpText(key)));
        // 문자열 안의 설정 변수를 현재 값으로 바꿔 돌려준다.
        string Substitute(string raw) => QuickHelpBytes(startup.Configuration.SubstituteLocal(QuickHelpText(raw)));
        var render = _quickHelpRender = new(bodies, text, startup, windows.Parser?.Globals ?? throw new InvalidOperationException("도움말 공통 HTML 전역 없음"),
            () => (_quickHelpWindow ?? throw new InvalidOperationException("도움말 실제 창 없음")).State, new()
            {
                Type = type => _missionSession is { } session ? session.ReadCurrentQuickHelpType(AssetTables.Definitions, type)
                    : QuickHelpHtml.ReadAssetQuickHelpType(AssetTables.TypeTable.Types, AssetTables.Definitions, type),
                Description = type => TranslateNativeChatText(_surfaceGlobals.Storage.Types[checked((int)type)].Description),
                HitPoints = type => _surfaceGlobals.Storage.Reward().TypeHitPoints(type), Translate = Translate, Config = Config, Substitute = Substitute,
                ManaType = () => checked((uint)NativeTextPictures.FindType("mana")),
                Command = raw => ScriptCommand.QueueScriptCommand(raw, _driver.Input, _scriptStrings,
                    new ScriptCommandHooks { Lookup = KnowledgeMenuScript.KnowledgeScriptCode, Unknown = name => System.Diagnostics.Debug.WriteLine("도움말 HTML 명령 미연결: " + name) }),
                Stream = (_, _) => throw new InvalidOperationException("도움말 목록 파일 스트림 미연결")
            });
        _quickHelpWindow = new(menu, text, _driver.Screen, nodes, bodies, _stateResources.Popup, new()
        {
            Translate = Translate, Config = Config, Substitute = Substitute, Load = ReadNativeQuickHelpFile,
            LoadError = name => ErrorLog.Note("도움말 파일을 읽지 못함: " + name),
            Scripted = () => windows.State.Instances != 0, Render = render.Render,
            HelpFrame = type => type >= 70 && type - 70 < AssetTables.Definitions.Count ? AssetTables.Definitions[(int)type - 70].SpecialFrames.HelpFrame : null,
            Picture = pictures.Construct
        });
        _quickHelpInput = new(menus, _quickHelpWindow, nodes, text, _driver.Screen, _stateResources.Popup, new()
        {
            TypeName = type => _surfaceGlobals.Storage.Types[checked((int)type)].Name, Translate = Translate, Text = ResolveNativeQuickHelpText,
            Lookup = AssetTables.TypeTable.Find, Link = DispatchNativeQuickHelpLink,
            // 원문은 의식의 로컬 기술 획득과 같은 본체를 부른다. 2026-12-27 2.485 DN-EXP-H-04
            Learn = type => LearnNativeDaisLocalTechnology(_missionSession ?? throw new InvalidOperationException("도움말 기술 획득의 현재 Session 없음"), type,
                _menuInput ?? throw new InvalidOperationException("도움말 기술 획득 안내의 실제 메뉴 입력 없음")),
            Queue = (code, first, second) => _driver.Input.PushCommand(code, unchecked((int)_scriptStrings.Store(Encoding.Latin1.GetString(first.Span))), unchecked((int)_scriptStrings.Store(Encoding.Latin1.GetString(second.Span)))),
            Battle = () => _surfaceGlobals.Storage.OwnerMode.Battle, Challenge = () => _surfaceGlobals.Storage.OwnerMode.Challenge,
            ScriptName = () => { byte[] bytes = startup.TellState.Current; int end = Array.IndexOf(bytes, (byte)0); return Encoding.Latin1.GetString(bytes, 0, end < 0 ? bytes.Length : end); },
            AlternateSerial = () => 0, Changed = () => _menuDirty = true
        });
    }

    /// <summary>일반 Help/Request 명령을 현재 전용 창에 전달한다.</summary>
    private bool DispatchNativeQuickHelp(InputEvent input)
    {
        uint code = input.Code & 0x03ffffffu; if (code is not (0x02000017u or 0x02000057u)) return false;
        if ((input.Code & InputCode.Release) == 0)
        {
            RefreshNativeQuickHelpLanguage();
            (_quickHelpInput ?? throw new InvalidOperationException("도움말 실제 입력 미설치")).Open(unchecked((uint)(input.Y != 0 ? input.Y : input.X)), code == 0x02000057u ? 0 : 1, 0);
        }
        return true;
    }
}
