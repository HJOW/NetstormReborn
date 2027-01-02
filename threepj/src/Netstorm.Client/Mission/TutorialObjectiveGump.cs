using Netstorm.Client.Display;
using Netstorm.Core.Original;

namespace Netstorm.Client.Mission; // 튜토리얼 목표의 지도 우측 하단 표시 노드 수명 영역이다.

/// <summary>공통 글자 노드의 생성·조회·표시 전용·삭제·출력·부착 경계다.</summary>
public sealed class TutorialObjectiveGumpHosts
{
    /// <summary>현재 색으로 새 글자 줄 노드를 만들고 토큰을 돌려준다.</summary>
    public required Func<byte, uint> Create { get; init; }
    /// <summary>현재 토큰의 생성 serial과 생존 여부를 조회한다. 없으면 null이다.</summary>
    public required Func<uint, (uint Serial, bool Alive)?> TryGetNode { get; init; }
    /// <summary>같은 생성 serial의 표시 전용 노드만 포인터 선택에서 제외하거나 해제한다.</summary>
    public required Action<uint, uint, bool> SetDisplayOnly { get; init; }
    /// <summary>현재 토큰의 노드를 삭제한다.</summary>
    public required Action<uint> Kill { get; init; }
    /// <summary>현재 토큰에 표시 바이트를 문맥과 함께 추가한다.</summary>
    public required Action<uint, byte[], uint[], int> AppendText { get; init; }
    /// <summary>현재 토큰의 내용을 측정해 크기를 맞춘다.</summary>
    public required Action<uint, int, int> Fit { get; init; }
    /// <summary>현재 토큰을 부모 아래에 부착한다.</summary>
    public required Action<uint, float, float, uint, uint> Attach { get; init; }
}

/// <summary>배경이나 입력 영역 없이 기존 TextGump 노드만 소유 식별한다. 실제 메모리는 공통 등록표가 관리한다.
/// 근거: cpppj/src/client/TutorialObjective.h·TutorialObjective.cpp의 TutorialObjectiveGump(CP1372 54~85행).</summary>
public sealed class TutorialObjectiveGump
{
    /// <summary>지도 오른쪽·아래 여백이다.</summary>
    private const int Margin = 8;
    /// <summary>최대 글자 줄 폭이다.</summary>
    private const int MaximumWidth = 440;
    /// <summary>줄 사이 여백이다.</summary>
    private const int LineSpacing = 2;
    /// <summary>각 글자 줄의 공통 토큰과 생성 serial이다.</summary>
    private readonly List<(uint Token, uint Serial)> _nodes = [];
    /// <summary>현재 제출한 표시 바이트다. 같은 안내의 매 프레임 재생성을 막는다.</summary>
    private byte[] _text = [];
    /// <summary>마지막 지도 영역이다. 해상도와 HUD 도킹 변경을 감지한다.</summary>
    private ScreenRect _viewport;
    /// <summary>실제 현재 루트 토큰이다. UI 루트 교체 뒤 새 부모에 부착한다.</summary>
    private uint _root;
    /// <summary>마지막 실제 글꼴 참조다. 캐시 재생성 뒤 새 폭을 계산한다.</summary>
    private BitmapFont? _font;
    /// <summary>마지막 팔레트의 본문 색 번호다.</summary>
    private byte _color;
    /// <summary>마지막 팔레트의 그림자 색 번호다.</summary>
    private byte _shadow;

    /// <summary>실제 serial이 일치하는 자기 글자만 Kill하고 표시 식별자를 비운다. 다른 노드의 재사용 번호는 건드리지 않는다.</summary>
    /// <param name="hosts">공통 등록표·글꼴·수명·부분 갱신 경계다.</param>
    public void Clear(TutorialObjectiveGumpHosts hosts)
    {
        ArgumentNullException.ThrowIfNull(hosts);
        // 매 줄의 현재 등록 상태를 조회한 뒤 자기 생존 노드만 삭제 요청한다.
        foreach ((uint token, uint serial) in _nodes)
        {
            hosts.SetDisplayOnly(token, serial, false);
            if (hosts.TryGetNode(token) is { Alive: true })
                hosts.Kill(token);
        }
        _nodes.Clear(); _text = []; _root = 0; _font = null;
    }

    /// <summary>현재 안내/지도 영역이 바뀔 때만 기존 글자를 지우고 새 줄을 부착한다.</summary>
    /// <param name="hosts">공통 등록표·글꼴·수명·부분 갱신 경계다.</param>
    /// <param name="root">실제 현재 루트 토큰이다.</param>
    /// <param name="font">마지막 실제 글꼴이다.</param>
    /// <param name="bytes">현재 표시 바이트다.</param>
    /// <param name="viewport">실제 지도 영역이다.</param>
    /// <param name="color">본문 색 번호다.</param>
    /// <param name="shadow">그림자 색 번호다.</param>
    /// <param name="top">참이면 지도 위쪽 가운데에 놓는다. 21차 캠페인의 웨이브 표시가 쓴다. 2026-12-29 DN 2.495(DN-KYIS-03)에서 추가했다.</param>
    public void Sync(TutorialObjectiveGumpHosts hosts, uint root, BitmapFont font, byte[] bytes, ScreenRect viewport, byte color, byte shadow, bool top = false)
    {
        ArgumentNullException.ThrowIfNull(hosts); ArgumentNullException.ThrowIfNull(font); ArgumentNullException.ThrowIfNull(bytes);
        // 부모가 먼저 정리한 노드도 다시 생성할 수 있다.
        bool alive = true;
        // 각 기록의 현재 생존을 모두 확인한다.
        foreach ((uint token, uint serial) in _nodes)
        {
            if (hosts.TryGetNode(token) is not { } node || node.Serial != serial || !node.Alive)
            {
                alive = false; break;
            }
        }
        if (BytesEqual(bytes, _text) && root == _root && ReferenceEquals(font, _font) && color == _color && shadow == _shadow && viewport.Equals(_viewport) && alive) return;
        Clear(hosts);
        if (bytes.Length == 0 || root == 0 || viewport.Right - viewport.Left <= 2 * Margin || viewport.Bottom - viewport.Top <= 2 * Margin) return;
        // 생산 패널 밖의 실제 지도 너비만 사용한다.
        int width = Math.Min(MaximumWidth, viewport.Right - viewport.Left - 2 * Margin);
        IReadOnlyList<byte[]> lines = TutorialObjectiveWrap.Wrap(bytes, width, value => font.Measure(value));
        // 외부 비트맵 한글/일본어와 원본 영문 모두 수용한다.
        int lineHeight = Math.Max(font.Height(), font.ExtendedAdvance()) + LineSpacing;
        if (lines.Count * lineHeight > viewport.Bottom - viewport.Top - 2 * Margin) throw new InvalidOperationException("튜토리얼 안내가 지도 표시 높이를 초과했습니다");
        _text = (byte[])bytes.Clone(); _viewport = viewport; _root = root; _font = font; _color = color; _shadow = shadow;
        // 배경 없이 한 픽셀 그림자와 보통체 글리프만 출력한다.
        uint[] context = [2, 0, color, 0, 0, shadow, 1, 1];
        // 마지막 줄 아래에 지도 여백을 남긴다.
        int y = top ? viewport.Top + Margin : viewport.Bottom - Margin - lines.Count * lineHeight;
        // 실제 공통 노드마다 한 줄을 넣어 오른쪽 정렬하고 입력 후보에서는 제외한다.
        foreach (byte[] line in lines)
        {
            uint token = hosts.Create(color);
            if (hosts.TryGetNode(token) is not { } created) throw new InvalidOperationException("튜토리얼 안내 글자 노드 없음");
            _nodes.Add((token, created.Serial)); hosts.SetDisplayOnly(token, created.Serial, true);
            hosts.AppendText(token, line, context, line.Length);
            hosts.Fit(token, 2, 2);
            int x = top ? (viewport.Left + viewport.Right - font.Measure(line)) >> 1 : viewport.Right - Margin - font.Measure(line) - 2;
            hosts.Attach(token, (float)x, (float)y, root, 1);
            y += lineHeight;
        }
    }

    /// <summary>실제 화면에 제출한 현재 표시 바이트를 돌려준다. 미션/게임 상태와 별도의 UI 관측용이다.</summary>
    /// <returns>현재 표시 바이트 사본이다.</returns>
    public byte[] Text() => (byte[])_text.Clone();

    /// <summary>표시 바이트의 내용 동등을 확인한다.</summary>
    /// <param name="left">비교할 바이트다.</param>
    /// <param name="right">비교할 바이트다.</param>
    /// <returns>길이와 내용이 같으면 참이다.</returns>
    private static bool BytesEqual(byte[] left, byte[] right)
    {
        // 길이가 다르면 다른 안내다.
        if (left.Length != right.Length) return false;
        // 각 바이트를 순서대로 비교한다.
        for (int index = 0; index < left.Length; index++)
            if (left[index] != right[index]) return false;
        return true;
    }
}
