using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 커서 미리보기 그리기에 같은 장기 색표·SHP·글꼴을 빌려준다.
namespace Netstorm.Client.Host;

/// <summary>cpppj <c>client/RawCampaignCursorDisplay.cpp</c>의 Draw 장치 조립이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>원문 005325cc의 다섯 경고 문구 번역 키다.</summary>
    private static readonly string[] CursorWarningKeys =
        ["Priest can't get here.", "Must be placed over constructing artifact", "Cannot place here", "Energy not satisfied", "Only on Controlled Island"];

    /// <summary>현재 파일 팔레트의 경고 흰색·비용 노랑을 커서 글자 색으로 둔다.</summary>
    /// <remarks>사용법은 커서를 설치할 때와 팔레트를 갱신할 때 부른다. 커서를 잡을 때 이 값이 글자 문맥에 복사된다.
    /// 근거: cpppj RawCampaignCursor.cpp의 SetPalette다. 비용·경고 글자가 검게 보이던 것을 고치려고 2026-12-19 2.298에서 추가했다.</remarks>
    private void ApplyNativeCursorTextColors()
    {
        var palette = _driver.Screen.Colors();
        var life = _gameplay.CursorGlobals.Lifecycle;
        life.WarningFont = palette.Basic[7];
        life.CostFont = palette.Basic[5];
    }

    /// <summary>이번 프레임 월드에서 그린 커서 미리보기 항목이다. UI 위에서 다시 그릴 때만 쓴다.</summary>
    /// <remarks>수집을 두 번 하지 않으려고 월드가 제출한 순서 그대로 둔다. 2026-12-27 2.486에서 추가했다.</remarks>
    private readonly List<RenderCollectionEntry> _nativePreviewEntries = [];

    /// <summary>UI를 그린 뒤 포인터가 UI 위에 있으면 든 조각을 화면 전체 범위로 다시 그린다.</summary>
    /// <remarks>
    /// 사용법은 매 프레임 메뉴 트리 그리기 바로 뒤에 한 번 부른다. 같은 불투명 그림을 같은 자리에 덮으므로 두 번 그려도 결과가 같다.
    /// 근거: cpppj는 UI와 미리보기를 한 목록에서 깊이순으로 그린다. 2026-12-27 2.486(DN-EXP-I-16)에서 추가했다.
    /// </remarks>
    private void DrawNativeCursorPreviewAboveUi()
    {
        if (WorldViewActive) DrawWorldViewCursor(); // 3D 화면은 글자만 덮는다. 2027-01-02 threepj TP-2
        if (_nativePreviewEntries.Count == 0) return;
        RenderCollectionEntry[] entries = [.. _nativePreviewEntries];
        _nativePreviewEntries.Clear();
        if (_missionSession is not { } mission || mission.CursorPreviewState is not { } source || !CursorPreviewRender.AboveUi(source)) return;
        byte[] pixels = _driver.Screen.Lock();
        try
        {
            // 월드가 제출한 본체·설명 순서를 그대로 되풀이한다.
            foreach (RenderCollectionEntry entry in entries)
                DrawNativeCursorPreview(mission, entry, pixels, _driver.Screen.Pitch, _driver.Screen.Height, new(0, 0, _driver.Screen.Width, _driver.Screen.Height));
        }
        finally { _driver.Screen.Unlock(); }
    }

    /// <summary>수집한 커서 미리보기 한 항목을 현재 화면에 그린다.</summary>
    /// <param name="session">현재 미션 세션이다.</param>
    /// <param name="entry">월드 목록의 kind 4 항목이다.</param>
    /// <param name="pixels">8비트 화면 버퍼다.</param>
    /// <param name="pitch">한 행의 바이트 수다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="clip">이번 그리기의 클립이다.</param>
    /// <remarks>사용법은 월드 제출의 Preview 분배에서 부른다. 색표는 최초 ColorSort의 표를 그대로 빌린다.
    /// 집은 조각이 커서를 따라 보이지 않던 빈칸을 채우려고 2026-12-19 2.298에서 추가했다.</remarks>
    private void DrawNativeCursorPreview(HostSession session, RenderCollectionEntry entry, byte[] pixels, int pitch, int height, ScreenRect clip)
    {
        if (session.CursorPreviewState is not { } source || _worldShapesDb is not { } database) return;
        var palette = _driver.Screen.Colors();
        var assets = new CursorPreviewAssets
        {
            Database = database,
            OwnerColors = (type, color) =>
            {
                ReadOnlySpan<uint> tokens = ColorSortInput.OwnerTables.Tokens.Span;
                return type < tokens.Length && tokens[(int)type] != 0 && color is >= 0 and <= 8 ? ColorSortInput.OwnerTables.Color(type, (uint)color) : null;
            },
            Destroy = ColorSortInput.Maps[1], Illegal = ColorSortInput.Maps[2], LabelShadow = ColorSortInput.Maps[5],
            GoodColor = unchecked((byte)palette.Basic[7]), BadColor = unchecked((byte)palette.Basic[1]),
            Text = DrawNativeCursorText,
            // 원문 UberGump는 그릴 때마다 현재 화면 비트를 격자 표시 옵션으로 넘긴다. 2026-12-27 2.485 DN-EXP-H-03
            GridOption = _driver.Screen.Flags, Grid = _surfaceGlobals.Construction.PlacementState().Preview.Blocked,
        };
        CursorPreviewRender.Draw(source, assets, entry, pixels, pitch, height, clip);
    }

    /// <summary>커서 경고(번호 0~4) 또는 비용(번호 5) 문구를 원본 글꼴로 쓴다.</summary>
    /// <param name="index">문구 번호다.</param>
    /// <param name="at">글자 기준점이다.</param>
    /// <param name="pixels">8비트 화면 버퍼다.</param>
    /// <param name="pitch">한 행의 바이트 수다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="clip">이번 그리기의 클립이다.</param>
    /// <remarks>사용법은 미리보기 그리기가 부른다. 경고는 현재 언어로 번역하고 비용은 커서를 잡을 때 만든 문자열을 쓴다. 2026-12-19 2.298에서 추가했다.</remarks>
    private void DrawNativeCursorText(int index, ScreenPoint at, byte[] pixels, int pitch, int height, ScreenRect clip)
    {
        if (_mainMenu is null) return;
        var life = _gameplay.CursorGlobals.Lifecycle;
        string text = index == 5 ? life.CostText
            : index >= 0 && index < CursorWarningKeys.Length ? TranslateNativeChatText(CursorWarningKeys[index]) : "";
        int end = text.IndexOf('\0'); if (end >= 0) text = text[..end];
        if (text.Length == 0) return;
        var state = new GumpDrawState(); GumpDraw.SetGumpDrawClip(state, clip);
        var target = new GumpPixelTarget(pixels, pitch, height, state);
        byte[] bytes = [.. Encoding.Latin1.GetBytes(HostSaveFortDialog.DisplayLatin1(text)), 0];
        new GumpTextDraw(_mainMenu.Tree.Fonts, GumpTextDraw.MakeGumpGlyphPixelHooks(target, new GumpGlyphColorState()))
            .Draw(bytes, at, GumpText.DecodeGumpTextContext(index == 5 ? life.CostContext : life.WarningContext));
    }
}
