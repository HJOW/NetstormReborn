// 메타 NSInfo의 실제 참가자 등록 명부 정렬·행 작성을 같은 CS/Gump 저장소에 수행한다.
// cpppj/src/client/HudNsInfoMeta.h·cpp 의 HudNsInfoMetaGlobals/HudNsInfoMetaHooks/RefreshNsInfoRoster(0047e630) 를 이식한다.
// 0.906에서 RU-3 NSInfo HUD 묶음용으로 추가됐다.
// LayoutMetaNsInfo(0047e9d0 일반 앞단/관문 뒤 전체 본문)는 0.907에서 이었다.
// LayoutMetaPlayerInfo(00479fb0 기존 일반 부착/관문 뒤 전체 메타 본문)는 0.909에서 이었다.
using System.Text;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 창과 단추 같은 화면 요소의 네임스페이스다. 이 파일에는 HudNsInfoMetaGlobals, HudNsInfoMetaHooks, HudNsInfoMetaRoster 등 형식이 있다.
namespace Netstorm.Client.Gump;

// 메타 NSInfo 모듈을 담는 네임스페이스다. 0.906에서 추가됐다.

// 두 원문 몸체가 현재 위치에서 읽는 실제 전역이다. 0.906에서 추가됐다.
public sealed class HudNsInfoMetaGlobals
{
    /// <summary>같은 CS 참가자40·전투10 기록을 소유한다. 0.906에서 추가됐다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }

    /// <summary>같은 005930b0 정렬 표/현재 NSInfo를 소유한다. 0.906에서 추가됐다.</summary>
    public required ClientNsInfoGlobals Info { get; init; }

    /// <summary>같은 594fc8의 현재 메타맵 모드를 빌린다. 0.906에서 추가됐다.</summary>
    public required Func<uint> Metamap { get; init; }

    /// <summary>같은 595344의 현재 플레이어 인식 값을 빌린다. 0.906에서 추가됐다.</summary>
    public required Func<uint> Known { get; init; }

    /// <summary>같은 540c70의 현재 로컬 소유자를 빌린다. 0.906에서 추가됐다.</summary>
    public required Func<uint> Owner { get; init; }
}

// 실제 UI 처리기·현재 색/기술 값만 선택된 위치에서 호출한다. 0.906에서 추가됐다.
public sealed class HudNsInfoMetaHooks
{
    /// <summary>같은 0xd8 NSInfo 노드다. 0.906에서 추가됐다.</summary>
    public Func<uint, HudNsInfoNode?>? Root { get; set; }

    /// <summary>004bc250 모드0의 실제 문자열 처리다. 0.906에서 추가됐다.</summary>
    public Action<uint, string>? Replace { get; set; }

    /// <summary>004ba210의 같은 버퍼 noWrap 쓰기다. 0.906에서 추가됐다.</summary>
    public Action<uint, uint>? Wrap { get; set; }

    /// <summary>현재 팔레트색/metadataMode의 원문 DWORD를 읽는다. 0.906에서 추가됐다.</summary>
    public Func<uint, uint>? Read { get; set; }

    /// <summary>같은 Pool의 실제 SID+22 BYTE다. 0.906에서 추가됐다.</summary>
    public Func<uint, uint>? ObjectOwner { get; set; }

    /// <summary>0042b210의 현재 TYPE 기술 합계다. 0.906에서 추가됐다.</summary>
    public Func<ReadOnlyMemory<byte>, uint>? Weight { get; set; }

    /// <summary>004ba0f0의 길이-1/실제 정렬행 metadata다. 0.906에서 추가됐다.</summary>
    public Action<uint, string, uint[], uint>? Append { get; set; }

    /// <summary>현재 실제 공통 노드/크기/위치를 빌린다. 0.907에서 추가됐다.</summary>
    public Func<uint, GumpCreateNode?>? Node { get; set; }

    /// <summary>같은 0xbc PlayerInfo 노드다. 0.907에서 추가됐다.</summary>
    public Func<uint, HudPlayerInfoNode?>? Player { get; set; }

    /// <summary>같은 0x16c BattleInfo 노드다. 0.907에서 추가됐다.</summary>
    public Func<uint, HudBattleInfoNode?>? Battle { get; set; }

    /// <summary>가상+18의 실제 Push다. 0.907에서 추가됐다.</summary>
    public Action<uint>? Push { get; set; }

    /// <summary>004b9f80의 같은 실제 내용 맞춤이다. 0.907에서 추가됐다.</summary>
    public Action<uint>? FitHeight { get; set; }

    /// <summary>각 파생의 실제 가상+20이다. 0.907에서 추가됐다.</summary>
    public Action<uint, float, float, uint, uint>? Attach { get; set; }

    /// <summary>004ba8f0의 같은 실제 문자열 처리다. 0.907에서 추가됐다.</summary>
    public Action<uint, string>? Parse { get; set; }

    /// <summary>header의 번역→zone 캡처→현재 server 조회→256BYTE 서식이다. 0.907에서 추가됐다.</summary>
    public Func<bool, string>? Header { get; set; }

    /// <summary>00464ed0의 실제 소유 문자열 교체다. 0.907에서 추가됐다.</summary>
    public Action<uint, string>? HelpText { get; set; }

    /// <summary>00464f80의 실제 소유 단어 교체다. 0.907에서 추가됐다.</summary>
    public Action<uint, string>? HelpWord { get; set; }

    /// <summary>현재 표시 바이트 언어 번역이다. 0.907에서 추가됐다.</summary>
    public Func<string, string>? Translate { get; set; }

    /// <summary>같은 ScrollingText+d0의 현재 플래그를 빌린다. 0.909에서 추가됐다.</summary>
    public Func<uint, UIntBox>? TextFlags { get; set; }

    /// <summary>+c0 현재색/+c4 체크그림값을 쓰는 같은 특수 버튼이다. 0.909에서 추가됐다.</summary>
    public Func<uint, HudPlayerButtonNode?>? ReadyButton { get; set; }

    /// <summary>실제 Button 가상+3c의 활성화/Redraw다. 0.909에서 추가됐다.</summary>
    public Action<uint, bool>? Enabled { get; set; }

    /// <summary>실제 Button 가상+40의 값/돌배경/Redraw다. 0.909에서 추가됐다.</summary>
    public Action<uint, uint>? Value { get; set; }

    /// <summary>004ba360(0)의 같은 실제 스크롤 요청이다. 0.909에서 추가됐다.</summary>
    public Action<uint>? RequestTop { get; set; }

    /// <summary>004b9fb0(0,0)의 같은 실제 내용 맞춤이다. 0.909에서 추가됐다.</summary>
    public Action<uint>? FitContent { get; set; }

    /// <summary>004ba090은 현재 기본 문맥으로 문자열/metadata0을 추가한다. 0.909에서 추가됐다.</summary>
    public Action<uint, string>? AppendDefault { get; set; }

    /// <summary>같은 24DWORD 랭크 변환의 실제 슬롯 필드 읽기다. 0.909에서 추가됐다.</summary>
    public Func<ReadOnlyMemory<byte>, int, int>? SlotRank { get; set; }

    /// <summary>0042f480의 같은 현재 icon B/C와 전체 256BYTE 처리다. 0.909에서 추가됐고 0.910의 배틀 패널 본문에서 함께 쓴다.</summary>
    public Func<int, string>? RankPicture { get; set; }

    /// <summary>004ba230의 같은 현재 스크롤 상태다. 0.910에서 추가됐다.</summary>
    public Action<uint, uint>? Scrollable { get; set; }

    /// <summary>004ba1b0의 같은 현재 슬라이더 상태다. 0.910에서 추가됐다.</summary>
    public Action<uint, uint>? Slider { get; set; }

    /// <summary>같은 24DWORD 랭크 변환의 실제 선택 문자열이다. 0.910에서 추가됐다.</summary>
    public Func<ReadOnlyMemory<byte>, int, string>? OptionValueText { get; set; }

    /// <summary>같은 실제 선택 이름이다. 0.910에서 추가됐다.</summary>
    public Func<int, string>? OptionNameText { get; set; }

    /// <summary>0049a840→0049af80의 현재 TYPE 설명/번역/80BYTE 설정 치환이다. 0.910에서 추가됐다.</summary>
    public Func<uint, string>? Describe { get; set; }
}

// 0047e630 전체의 39명 초기 순서·원문 쌍교환 정렬·이름/문맥/행 metadata다. 0.906에서 추가됐다.
public static class HudNsInfoMetaRoster
{
    /// <summary>선택된 실제 장치만 요구하며 가짜 성공으로 대신하지 않는다. 0.906에서 추가됐다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("NSInfo 메타의 실제 선택 장치 미연결");

    /// <summary>지정한 실제 폭만 읽고 원문 필드 밖 접근은 그 위치에서 거부한다. 0.906에서 추가됐다.</summary>
    private static uint ReadField(ReadOnlySpan<byte> bytes, int offset, int width = 4)
    {
        // 낮은 BYTE부터 원문 폭만 조립한다.
        if (offset < 0 || offset > bytes.Length || width > bytes.Length - offset)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "NSInfo 메타의 실제 CS 필드 부족");
        }

        uint value = 0;
        // width바이트를 리틀 엔디언으로 합쳐 정수값을 만든다.
        for (int index = 0; index < width; index++)
        {
            value |= (uint)bytes[offset + index] << (8 * index);
        }

        return value;
    }

    /// <summary>현재 레코드의 실제 첫 NUL을 찾으며 임의 길이로 이름을 잘라 성공시키지 않는다. 0.906에서 추가됐다.</summary>
    private static string ParticipantName(ReadOnlySpan<byte> record)
    {
        ReadOnlySpan<byte> text = record.Slice(0x26);
        int end = text.IndexOf((byte)0);
        if (end < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(record), "NSInfo 이름의 실제 NUL 없음");
        }

        return Encoding.Latin1.GetString(text[..end]);
    }

    /// <summary>원문은 정렬되지 않은 유효표를 표준 sort가 아닌 전체 39×39 쌍교환으로 재배치한다. 0.906에서 추가됐다.</summary>
    /// <param name="token">같은 0xd8 NSInfo 노드 토큰이다.</param>
    /// <param name="globals">두 원문 몸체가 현재 위치에서 읽는 실제 전역이다.</param>
    /// <param name="hooks">실제 UI 처리기·현재 색/기술 값이다.</param>
    public static void Refresh(uint token, HudNsInfoMetaGlobals globals, HudNsInfoMetaHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        ArgumentNullException.ThrowIfNull(globals.Challenge);
        ArgumentNullException.ThrowIfNull(globals.Info);
        if (Need(globals.Metamap)() == 0 || Need(globals.Known)() == 0)
        {
            return;
        }

        uint shade = Need(hooks.Read)(0x5c78d0u);
        uint yellow = Need(hooks.Read)(0x59afd8u);
        uint[] ownContext = [2, 0, yellow, 0, 0, shade, 1, 1];
        HudNsInfoNode root = Need(hooks.Root)(token) ?? throw new InvalidOperationException("NSInfo 메타의 실제 Root 없음");
        Need(hooks.Replace)(root.Roster, "");
        Need(hooks.Wrap)(root.Roster, 0);
        // 0번을 보존하며 005930b4..314f의 39DWORD만 초기 순서로 쓴다.
        for (uint index = 1; index < 40; index++)
        {
            globals.Info.RosterOrder[index] = index;
        }

        // 바깥 현재 후보는 교환 직후 새 참가자로 재조회한다.
        for (uint outer = 1; outer < 40; outer++)
        {
            ReadOnlyMemory<byte> current = globals.Challenge.Participant(globals.Info.RosterOrder[outer]);
            if ((ReadField(current.Span, 0x64, 1) & 1u) == 0)
            {
                continue;
            }

            // 유효한 상대의 레벨 BYTE를 먼저 비교하고 동률 때만 상대→현재 순서로 기술 합계를 읽는다.
            for (uint inner = 1; inner < 40; inner++)
            {
                ReadOnlyMemory<byte> other = globals.Challenge.Participant(globals.Info.RosterOrder[inner]);
                if ((ReadField(other.Span, 0x64, 1) & 1u) == 0)
                {
                    continue;
                }

                uint level = ReadField(current.Span, 0x58, 1);
                uint otherLevel = ReadField(other.Span, 0x58, 1);
                bool exchange = level < otherLevel;
                if (level == otherLevel)
                {
                    uint otherWeight = Need(hooks.Weight)(other.Slice(0x54, 10));
                    uint currentWeight = Need(hooks.Weight)(current.Slice(0x54, 10));
                    exchange = currentWeight < otherWeight;
                }

                if (exchange)
                {
                    (globals.Info.RosterOrder[outer], globals.Info.RosterOrder[inner]) = (globals.Info.RosterOrder[inner], globals.Info.RosterOrder[outer]);
                    current = globals.Challenge.Participant(globals.Info.RosterOrder[outer]);
                }
            }
        }

        // 유효행만 추가하되 metadata는 실제 참가자 번호가 아닌 정렬 배열의 1..39행 번호다.
        for (uint row = 1; row < 40; row++)
        {
            ReadOnlyMemory<byte> record = globals.Challenge.Participant(globals.Info.RosterOrder[row]);
            if ((ReadField(record.Span, 0x64, 1) & 1u) == 0)
            {
                continue;
            }

            bool own = Need(hooks.ObjectOwner)(ReadField(record.Span, 0xb8)) == Need(globals.Owner)();
            uint rank = Need(hooks.Weight)(record.Slice(0x54, 10));
            string text = $" {ReadField(record.Span, 0x58, 1) + 1u}.{rank} " + ParticipantName(record.Span) + '\n';
            if (Encoding.Latin1.GetByteCount(text) >= 120)
            {
                throw new ArgumentOutOfRangeException(nameof(record), "NSInfo 참가자행의 실제120BYTE 범위");
            }

            uint minor = ReadField(record.Span, 0xb2, 2);
            uint[] context = [0, 0, minor == 78 ? 0xc4u : 0xdfu, 0, 0, 0, 1, 1];
            if (minor > 78)
            {
                context = [0, 0, 0x9du, 0, 0, 0, 1, 1];
            }

            context[0] |= 2u;
            context[5] = Need(hooks.Read)(0x5c78d0u);
            context[6] = 1;
            context[7] = 1;
            uint[] selected = own && Need(hooks.Read)(0x5c85c8u) != 0 ? ownContext : context;
            Need(hooks.Append)(root.Roster, text, selected, row);
        }
    }
}

// 일반 부착/모드 관문은 HudNsInfo가 실행했다. 여기서는 그 뒤 원문 큰 본문만 수행한다.
// cpppj/src/client/HudNsInfoMeta.cpp 의 LayoutMetaNsInfo(0047e9d0) 를 이식한다.
// 0.907에서 RU-3 NSInfo HUD 묶음용으로 추가됐다.
public static class HudNsInfoMetaLayout
{
    /// <summary>선택된 실제 장치만 요구하며 가짜 성공으로 대신하지 않는다. 0.907에서 추가됐다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 선택 장치 미연결");

    /// <summary>지정한 실제 폭만 읽고 원문 필드 밖 접근은 그 위치에서 거부한다. 0.907에서 추가됐다.</summary>
    private static uint ReadField(ReadOnlySpan<byte> bytes, int offset, int width = 4)
    {
        // 낮은 BYTE부터 원문 폭만 조립한다.
        if (offset < 0 || offset > bytes.Length || width > bytes.Length - offset)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "NSInfo 메타 배치의 실제 CS 필드 부족");
        }

        uint value = 0;
        // width바이트를 리틀 엔디언으로 합쳐 정수값을 만든다.
        for (int index = 0; index < width; index++)
        {
            value |= (uint)bytes[offset + index] << (8 * index);
        }

        return value;
    }

    /// <summary>원문 현재 자식의 기본폭을 쓰뒤 같은 배율의 float 결과만 저장한다. 0.907에서 추가됐다.</summary>
    private static void SetWidth(uint token, double width, HudNsInfoMetaHooks hooks)
    {
        GumpCreateNode node = Need(hooks.Node)(token) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 자식 없음");
        node.BaseWidth = (float)width;
        node.Width = (float)(width * node.Scale);
    }

    /// <summary>원문 현재 자식의 기본높이를 쓰뒤 같은 배율의 float 결과만 저장한다. 0.907에서 추가됐다.</summary>
    private static void SetHeight(uint token, double height, HudNsInfoMetaHooks hooks)
    {
        GumpCreateNode node = Need(hooks.Node)(token) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 자식 없음");
        node.BaseHeight = (float)height;
        node.Height = (float)(height * node.Scale);
    }

    /// <summary>다른 Gump 플래그는 보존하고 표시 비트만 바꾼다. 0.907에서 추가됐다.</summary>
    private static void SetVisible(uint token, bool visible, HudNsInfoMetaHooks hooks)
    {
        GumpCreateNode node = Need(hooks.Node)(token) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 자식 없음");
        if (visible)
        {
            node.Flags |= 1u;
        }
        else
        {
            node.Flags &= ~1u;
        }
    }

    /// <summary>바뀐 대상 또는 0대상에서만 +b8을 지우며 고정 PlayerInfo의 현재 +b0을 그대로 둔다. 0.907에서 추가됐다.</summary>
    private static void Select(uint token, uint participant, HudNsInfoMetaHooks hooks)
    {
        HudPlayerInfoNode node = Need(hooks.Player)(token) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 PlayerInfo 없음");
        if (node.Player != participant || participant == 0)
        {
            node.Reserved = 0;
        }

        node.Player = participant;
    }

    /// <summary>실제 현재 도움말 제목/키를 각각 빈 문자열 교체 뒤에 쓴다. 0.907에서 추가됐다.</summary>
    private static void Help(uint token, bool battle, HudNsInfoMetaHooks hooks)
    {
        Need(hooks.HelpText)(token, "");
        string title = Need(hooks.Translate)(battle ? "Battle Status Window" : "Player List Window");
        Need(hooks.HelpText)(token, title);
        Need(hooks.HelpWord)(token, "");
        Need(hooks.HelpWord)(token, battle ? "battleStatusView" : "playerListView");
    }

    /// <summary>일반 앞단/관문 뒤 전체 본문이다. 실제 자식 Attach가 Player/Battle 후속을 선택한다. 0.907에서 추가됐다.</summary>
    /// <param name="token">같은 0xd8 NSInfo 노드 토큰이다.</param>
    /// <param name="globals">두 원문 몸체가 현재 위치에서 읽는 실제 전역이다.</param>
    /// <param name="hooks">실제 UI 처리기·현재 색/기술 값이다.</param>
    public static void Layout(uint token, HudNsInfoMetaGlobals globals, HudNsInfoMetaHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        ArgumentNullException.ThrowIfNull(globals.Challenge);
        HudNsInfoNode root = Need(hooks.Root)(token) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 Root 없음");
        ReadOnlyMemory<byte> own = globals.Challenge.Participant(Need(globals.Owner)());
        if (ReadField(own.Span, 0xa4) == 0)
        {
            HudBattleInfoNode noBattle = Need(hooks.Battle)(root.Battle) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 BattleInfo 없음");
            noBattle.Bytes[0] = 0;
            Need(hooks.Push)(root.Title);
            SetVisible(root.Title, true, hooks);
            Need(hooks.Replace)(root.Title, "");
            string header = Need(hooks.Header)(false);
            Need(hooks.Parse)(root.Title, header);
            SetWidth(root.Title, root.BaseWidth, hooks);
            Need(hooks.FitHeight)(root.Title);
            Need(hooks.Push)(root.UpperDivider);
            SetVisible(root.UpperDivider, true, hooks);
            SetWidth(root.UpperDivider, root.BaseWidth, hooks);
            Need(hooks.Push)(root.Roster);
            SetVisible(root.Roster, true, hooks);
            SetWidth(root.Roster, root.BaseWidth, hooks);
            GumpCreateNode titleNode = Need(hooks.Node)(root.Title) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 제목 없음");
            GumpCreateNode dividerNode = Need(hooks.Node)(root.UpperDivider) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 구분선 없음");
            SetHeight(root.Roster, (double)root.BaseHeight - titleNode.BaseHeight - dividerNode.BaseHeight, hooks);
            HudNsInfoMetaRoster.Refresh(token, globals, hooks);
            Need(hooks.Attach)(root.Title, 0, 0, root.Background, 0);
            Need(hooks.Attach)(root.UpperDivider, 0, titleNode.BaseHeight, root.Background, 0);
            Need(hooks.Attach)(root.Roster, 0, titleNode.BaseHeight + dividerNode.BaseHeight, root.Background, 0);
            Need(hooks.Push)(root.LowerDivider);
            SetVisible(root.LowerDivider, false, hooks);
            SetWidth(root.LowerDivider, root.BaseWidth, hooks);
            GumpCreateNode backgroundNode = Need(hooks.Node)(root.Background) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 배경 없음");
            Need(hooks.Attach)(root.LowerDivider, 0, backgroundNode.BaseHeight * 0.5f, root.Background, 0);
            Need(hooks.Push)(root.Battle);
            SetVisible(root.Battle, false, hooks);
            HudBattleInfoNode hiddenBattle = Need(hooks.Battle)(root.Battle) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 BattleInfo 없음");
            hiddenBattle.Battle = ReadField(own.Span, 0xa4);
            hiddenBattle.Changed = 0;
            SetWidth(root.Battle, root.BaseWidth, hooks);
            GumpCreateNode lowerDividerNode = Need(hooks.Node)(root.LowerDivider) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 아래 구분선 없음");
            Need(hooks.Attach)(root.Battle, 0, backgroundNode.BaseHeight * 0.5f + lowerDividerNode.BaseHeight, root.Background, 0);
            Help(token, false, hooks);
            return;
        }

        SetVisible(root.Roster, false, hooks);
        Need(hooks.Push)(root.Title);
        Need(hooks.Replace)(root.Title, "");
        string battleHeader = Need(hooks.Header)(true);
        Need(hooks.Parse)(root.Title, battleHeader);
        SetVisible(root.Title, true, hooks);
        SetWidth(root.Title, root.BaseWidth, hooks);
        Need(hooks.FitHeight)(root.Title);
        Need(hooks.Push)(root.UpperDivider);
        SetVisible(root.UpperDivider, true, hooks);
        SetWidth(root.UpperDivider, root.BaseWidth, hooks);
        Need(hooks.Attach)(root.Title, 0, 0, root.Background, 0);
        GumpCreateNode battleTitleNode = Need(hooks.Node)(root.Title) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 제목 없음");
        Need(hooks.Attach)(root.UpperDivider, 0, battleTitleNode.BaseHeight, root.Background, 0);
        ReadOnlyMemory<byte> battle = globals.Challenge.Battle(ReadField(own.Span, 0xa4));
        GumpCreateNode battleUpperDivider = Need(hooks.Node)(root.UpperDivider) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 위 구분선 없음");
        int y = RawCameraView.FtolLow((double)battleTitleNode.BaseHeight + battleUpperDivider.BaseHeight);
        uint used = 0;
        bool master = false;
        // 같은 전투 8슬롯에서 첫 마스터 하나만 별도 0번 패널에 놓는다. 마스터가 없으면 used 0을 유지한다.
        for (uint slot = 0; slot < 8; slot++)
        {
            uint participant = ReadField(battle.Span, 0x38 + (int)slot * 4);
            if (participant == 0 || (ReadField(globals.Challenge.Participant(participant).Span, 0x64, 1) & 4u) == 0)
            {
                continue;
            }

            Need(hooks.Push)(root.Players[0]);
            SetWidth(root.Players[0], root.BaseWidth, hooks);
            Select(root.Players[0], participant, hooks);
            SetVisible(root.Players[0], true, hooks);
            Need(hooks.Attach)(root.Players[0], 3, y, root.Background, 0);
            GumpCreateNode firstPanel = Need(hooks.Node)(root.Players[0]) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 0번 패널 없음");
            y = RawCameraView.FtolLow((double)firstPanel.Y + firstPanel.BaseHeight + 2.0);
            used = 1;
            master = true;
            break;
        }

        // 원문 슬롯 순서로 비마스터만 추가하고 다음 Y는 저장된 현재 정수 Y·실제 후행 높이+2를 ftol한다.
        for (uint slot = 0; slot < 8; slot++)
        {
            uint participant = ReadField(battle.Span, 0x38 + (int)slot * 4);
            if (participant == 0 || (ReadField(globals.Challenge.Participant(participant).Span, 0x64, 1) & 4u) != 0)
            {
                continue;
            }

            if (used >= root.Players.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), "NSInfo PlayerInfo 실제8패널 범위");
            }

            uint panel = root.Players[(int)used++];
            Need(hooks.Push)(panel);
            SetWidth(panel, root.BaseWidth, hooks);
            Select(panel, participant, hooks);
            SetVisible(panel, true, hooks);
            float point = y;
            Need(hooks.Attach)(panel, 3, point, root.Background, 0);
            GumpCreateNode panelNode = Need(hooks.Node)(panel) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 패널 없음");
            y = RawCameraView.FtolLow(point + panelNode.BaseHeight + 2.0f);
        }

        Need(hooks.Push)(root.LowerDivider);
        SetVisible(root.LowerDivider, master, hooks);
        SetWidth(root.LowerDivider, root.BaseWidth, hooks);
        GumpCreateNode backgroundNode2 = Need(hooks.Node)(root.Background) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 배경 없음");
        Need(hooks.Attach)(root.LowerDivider, 3, backgroundNode2.BaseHeight * 0.5f, root.Background, 0);
        Need(hooks.Push)(root.Battle);
        SetVisible(root.Battle, master, hooks);
        HudBattleInfoNode info = Need(hooks.Battle)(root.Battle) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 BattleInfo 없음");
        info.Battle = ReadField(own.Span, 0xa4);
        info.Changed = ReadField(own.Span, 0x64) & 4u;
        SetWidth(root.Battle, root.BaseWidth, hooks);
        GumpCreateNode lowerDividerNode2 = Need(hooks.Node)(root.LowerDivider) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 아래 구분선 없음");
        SetHeight(root.Battle, (double)backgroundNode2.BaseHeight * 0.5f - lowerDividerNode2.BaseHeight, hooks);
        Need(hooks.Attach)(root.Battle, 3, backgroundNode2.BaseHeight * 0.5f + lowerDividerNode2.BaseHeight, root.Background, 0);
        Help(token, true, hooks);
        // 남은 패널도 숨긴 뒤 실제 Attach를 호출한다. 미복원 자식 본문을 빈 성공으로 우회하지 않는다.
        for (uint index = used; index < 8; index++)
        {
            uint panel = root.Players[(int)index];
            Need(hooks.Push)(panel);
            SetWidth(panel, root.BaseWidth, hooks);
            HudPlayerInfoNode player = Need(hooks.Player)(panel) ?? throw new InvalidOperationException("NSInfo 메타 배치의 실제 PlayerInfo 없음");
            player.Reserved = 0;
            player.Player = 0;
            SetVisible(panel, false, hooks);
            Need(hooks.Attach)(panel, 0, 0, root.Background, 0);
        }
    }
}

// 일반Attach/현재meta/known관문은 HudNsInfoCreate가 먼저 수행한다. 여기서는 그 뒤 원문 큰 본문만 수행한다.
// cpppj/src/client/HudNsInfoMeta.cpp 의 LayoutMetaPlayerInfo(00479fb0) 를 이식한다.
// 0.909에서 RU-3 NSInfo HUD 묶음용으로 추가됐다.
public static class HudNsInfoMetaPlayer
{
    /// <summary>선택된 실제 장치만 요구하며 가짜 성공으로 대신하지 않는다. 0.909에서 추가됐다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 선택 장치 미연결");

    /// <summary>지정한 실제 폭만 읽고 원문 필드 밖 접근은 그 위치에서 거부한다. 0.909에서 추가됐다.</summary>
    private static uint ReadField(ReadOnlySpan<byte> bytes, int offset, int width = 4)
    {
        // 낮은 BYTE부터 원문 폭만 조립한다.
        if (offset < 0 || offset > bytes.Length || width > bytes.Length - offset)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "NSInfo 플레이어 배치의 실제 CS 필드 부족");
        }

        uint value = 0;
        // width바이트를 리틀 엔디언으로 합쳐 정수값을 만든다.
        for (int index = 0; index < width; index++)
        {
            value |= (uint)bytes[offset + index] << (8 * index);
        }

        return value;
    }

    /// <summary>현재 레코드의 실제 첫 NUL을 찾으며 임의 길이로 이름을 잘라 성공시키지 않는다. 0.909에서 추가됐다.</summary>
    private static string ParticipantName(ReadOnlySpan<byte> record)
    {
        ReadOnlySpan<byte> text = record.Slice(0x26);
        int end = text.IndexOf((byte)0);
        if (end < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(record), "NSInfo 플레이어 이름의 실제 NUL 없음");
        }

        return Encoding.Latin1.GetString(text[..end]);
    }

    /// <summary>바뀐 대상 또는 0대상에서만 +b8을 지우며 고정 PlayerInfo의 현재 +b0을 그대로 둔다. 0.909에서 추가됐다.</summary>
    private static void Select(uint token, uint participant, HudNsInfoMetaHooks hooks)
    {
        HudPlayerInfoNode node = Need(hooks.Player)(token) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 PlayerInfo 없음");
        if (node.Player != participant || participant == 0)
        {
            node.Reserved = 0;
        }

        node.Player = participant;
    }

    /// <summary>다른 Gump 플래그는 보존하고 표시 비트만 바꾼다. 0.909에서 추가됐다.</summary>
    private static void SetVisible(uint token, bool visible, HudNsInfoMetaHooks hooks)
    {
        GumpCreateNode node = Need(hooks.Node)(token) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 자식 없음");
        if (visible)
        {
            node.Flags |= 1u;
        }
        else
        {
            node.Flags &= ~1u;
        }
    }

    /// <summary>원문 현재 자식의 기본폭을 쓰뒤 같은 배율의 float 결과만 저장한다. 0.909에서 추가됐다.</summary>
    private static void SetWidth(uint token, double width, HudNsInfoMetaHooks hooks)
    {
        GumpCreateNode node = Need(hooks.Node)(token) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 자식 없음");
        node.BaseWidth = (float)width;
        node.Width = (float)(width * node.Scale);
    }

    /// <summary>원문 "+T숫자" 서식을 만든다. 0.909에서 추가됐다.</summary>
    private static string T(int number) => "~[T" + number.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";

    /// <summary>같은 실제 문맥 배열을 유지한 채 현재 8DWORD를 덮어쓴다. 0.909에서 추가됐다.</summary>
    private static void CopyContext(GumpCreateNode node, uint[] context)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(context);
        if (context.Length != node.TextContext.Length)
        {
            throw new ArgumentException("NSInfo 문맥의 실제 8DWORD 폭 불일치", nameof(context));
        }

        Array.Copy(context, node.TextContext, context.Length);
    }

    /// <summary>기존 일반 부착/관문 뒤 전체 메타 본문이다. 실제 이름/버튼/아이콘과 최종 높이를 쓴다. 0.909에서 추가됐다.</summary>
    /// <param name="token">같은 0xbc PlayerInfo 노드 토큰이다.</param>
    /// <param name="globals">두 원문 몸체가 현재 위치에서 읽는 실제 전역이다.</param>
    /// <param name="hooks">실제 UI 처리기·현재 색/기술 값이다.</param>
    public static void Layout(uint token, HudNsInfoMetaGlobals globals, HudNsInfoMetaHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        ArgumentNullException.ThrowIfNull(globals.Challenge);
        HudPlayerInfoNode panel = Need(hooks.Player)(token) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 PlayerInfo 없음");
        Need(hooks.Push)(panel.Text);
        Need(hooks.Push)(panel.Button);
        Need(hooks.Push)(panel.Start);
        Need(hooks.Push)(panel.Master);
        UIntBox textFlags = Need(hooks.TextFlags)(panel.Text) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 편집 플래그 없음");
        if ((ReadField(globals.Challenge.Participant(Need(globals.Owner)()).Span, 0x64, 1) & 4u) != 0)
        {
            textFlags.Value |= 8u;
        }
        else
        {
            textFlags.Value &= ~8u;
        }

        uint white = Need(hooks.Read)(0x5bec2cu);
        uint yellow = Need(hooks.Read)(0x59afd8u);
        // 원문 초기 흰 문맥의 색은 후행 이름색으로 덮어쓰지만 선행 getter 조회는 유지한다.
        _ = white;
        uint[] emptyContext = [0, 0, yellow, 0, 0, 0, 1, 1];
        float extraHeight = 0;
        if (panel.Player == 0)
        {
            Need(hooks.Replace)(panel.Text, "");
            Need(hooks.Append)(panel.Text, "Slot empty\n", emptyContext, 0);
            Need(hooks.Enabled)(panel.Button, false);
            Need(hooks.Value)(panel.Button, 0);
            Need(hooks.Enabled)(panel.Start, false);
            Need(hooks.Value)(panel.Start, 0);
        }
        else
        {
            ReadOnlyMemory<byte> participant = globals.Challenge.Participant(panel.Player);
            ReadOnlyMemory<byte> options = globals.Challenge.Battle(ReadField(participant.Span, 0xa4)).Slice(0x59);
            bool ownMaster = (ReadField(globals.Challenge.Participant(Need(globals.Owner)()).Span, 0x64) & 4u) != 0;
            Need(hooks.TextFlags)(panel.Text).Value &= ~0x10u;
            Need(hooks.Enabled)(panel.Start, false);
            SetVisible(panel.Start, false, hooks);
            SetVisible(panel.Master, false, hooks);
            uint metadata = 0;
            Need(hooks.Enabled)(panel.Button, true);
            SetVisible(panel.Button, true, hooks);
            uint targetMaster = ReadField(participant.Span, 0x64) & 4u;
            if (targetMaster != 0 && !ownMaster)
            {
                SetVisible(panel.Master, true, hooks);
                GumpCreateNode targetMasterNode = Need(hooks.Node)(panel.Master) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 마스터 문자 없음");
                extraHeight = targetMasterNode.BaseHeight;
            }
            else if (ownMaster)
            {
                if (targetMaster != 0)
                {
                    SetVisible(panel.Start, true, hooks);
                    Need(hooks.Enabled)(panel.Start, true);
                    ReadOnlyMemory<byte> battle = globals.Challenge.Battle(ReadField(participant.Span, 0xa4));
                    // 실제 8슬롯을 원문 순서로 읽고 첫 미준비 참가자에서만 시작 버튼을 끈다.
                    for (uint slotIndex = 0; slotIndex < 8; slotIndex++)
                    {
                        uint other = ReadField(battle.Span, 0x38 + (int)slotIndex * 4);
                        if (other == 0)
                        {
                            continue;
                        }

                        uint flags = ReadField(globals.Challenge.Participant(other).Span, 0x64);
                        if ((flags & 2u) == 0 || (flags & 0x2000u) == 0)
                        {
                            Need(hooks.Enabled)(panel.Start, false);
                            SetVisible(panel.Start, false, hooks);
                            break;
                        }
                    }

                    metadata = panel.Player;
                    GumpCreateNode startNode = Need(hooks.Node)(panel.Start) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 Start 버튼 없음");
                    extraHeight = startNode.BaseHeight;
                }
                else
                {
                    metadata = panel.Player;
                }

                Need(hooks.TextFlags)(panel.Text).Value |= 0x10u;
            }

            HudPlayerButtonNode readyButton = Need(hooks.ReadyButton)(panel.Button) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 특수 버튼 없음");
            if ((ReadField(participant.Span, 0x64, 1) & 2u) == 0)
            {
                readyButton.Entry = 0;
                Need(hooks.Value)(panel.Button, 0);
            }
            else
            {
                Need(hooks.Value)(panel.Button, 1);
                readyButton.Entry = (ReadField(participant.Span, 0x64) & 0x2000u) != 0 ? 1u : 0u;
            }

            if (panel.Player != Need(globals.Owner)())
            {
                Need(hooks.Enabled)(panel.Button, false);
            }

            Need(hooks.Replace)(panel.Text, "");
            uint slot = ReadField(participant.Span, 0xa8);
            uint colorAddress = 0x5c78b0u + slot * 4u;
            uint nameColor = Need(hooks.Read)(colorAddress);
            uint[] iconContext = [2, 0, Need(hooks.Read)(0x5b5e58u), 1, 0, Need(hooks.Read)(0x5bec2cu), 1, 1];
            HudPlayerButtonNode colorButton = Need(hooks.ReadyButton)(panel.Button) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 특수 버튼 없음");
            colorButton.UntouchedC0 = (ReadField(participant.Span, 0x64) & 0x2000u) != 0 ? Need(hooks.Read)(0x5accfcu + slot * 4u) : Need(hooks.Read)(0x5bec3cu);
            bool special = ReadField(options.Span, 0x3f + (int)ReadField(participant.Span, 0xa8), 1) != 0;
            GumpCreateNode textNode = Need(hooks.Node)(panel.Text) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 본문 없음");
            uint[] saved = (uint[])textNode.TextContext.Clone();
            CopyContext(textNode, iconContext);
            Need(hooks.Parse)(panel.Text, T(unchecked((int)(panel.Player + 100u))));
            Need(hooks.Parse)(panel.Text, special ? "~[IfortGump.L10]" : "~[IfortGump.L9]");
            Need(hooks.Parse)(panel.Text, "~[T0]");
            if (!special)
            {
                Need(hooks.Parse)(panel.Text, T(unchecked((int)(panel.Player + 200u))));
                Need(hooks.Parse)(panel.Text, "~[IfortGump.L" + ((int)ReadField(options.Span, 0x47 + (int)ReadField(participant.Span, 0xa8), 1) + 11).ToString(System.Globalization.CultureInfo.InvariantCulture) + "]");
                Need(hooks.Parse)(panel.Text, "~[T0]");
            }

            CopyContext(textNode, saved);
            // 두 상태 아이콘은 각각 현재 문맥을 새로 보관/대입하고 정상 파싱 뒤에만 복원한다.
            foreach (uint flag in new uint[] { 0x800u, 0x200u })
            {
                if ((ReadField(participant.Span, 0x64) & flag) == 0)
                {
                    continue;
                }

                saved = (uint[])textNode.TextContext.Clone();
                CopyContext(textNode, iconContext);
                Need(hooks.Parse)(panel.Text, flag == 0x800u ? "~[IfortGump.L1]" : "~[IfortGump.L0]");
                CopyContext(textNode, saved);
            }

            if (!special)
            {
                Need(hooks.Parse)(panel.Text, T(unchecked((int)(panel.Player + 300u))));
                int rank = Need(hooks.SlotRank)(options, unchecked((int)ReadField(participant.Span, 0xa8)));
                string pictures = Need(hooks.RankPicture)(rank);
                Need(hooks.Parse)(panel.Text, pictures);
                Need(hooks.Parse)(panel.Text, "~[T0]");
            }

            uint[] nameContext = [2, 0, (ReadField(participant.Span, 0x64) & 0x2000u) != 0 ? nameColor : Need(hooks.Read)(0x5bec3cu), 0, 0, 0, 1, 1];
            if ((ReadField(participant.Span, 0x64, 1) & 4u) != 0)
            {
                Need(hooks.Append)(panel.Text, ParticipantName(participant.Span), nameContext, metadata);
            }
            else
            {
                string name = ParticipantName(participant.Span);
                Need(hooks.Parse)(panel.Text, T(unchecked((int)(panel.Player + 400u))) + "~B~E~[C." + nameContext[2].ToString(System.Globalization.CultureInfo.InvariantCulture) + "]" + name + "~[T0]");
            }
        }

        Need(hooks.AppendDefault)(panel.Text, "\n");

        Need(hooks.Attach)(panel.Button, 0, 0, 0, 0);
        Need(hooks.RequestTop)(panel.Text);
        Need(hooks.FitContent)(panel.Text);
        GumpCreateNode buttonNode = Need(hooks.Node)(panel.Button) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 버튼 없음");
        SetWidth(panel.Text, (double)panel.BaseWidth - buttonNode.BaseWidth - 2.0, hooks);
        GumpCreateNode startNode2 = Need(hooks.Node)(panel.Start) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 Start 버튼 없음");
        GumpCreateNode textNode2 = Need(hooks.Node)(panel.Text) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 본문 없음");
        Need(hooks.Attach)(panel.Text, (float)((double)buttonNode.BaseWidth + 2.0), 0, 0, 0);
        Need(hooks.Attach)(panel.Start, (float)(((double)panel.BaseWidth - startNode2.BaseWidth) * 0.5), (float)((double)textNode2.BaseHeight + 2.0), 0, 0);
        GumpCreateNode attachMasterNode = Need(hooks.Node)(panel.Master) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 마스터 문자 없음");
        Need(hooks.Attach)(panel.Master, 0, (float)((double)textNode2.BaseHeight + 2.0), 0, 0);
        SetPanelHeight(token, (double)extraHeight + textNode2.BaseHeight + 2.0, hooks);
    }

    /// <summary>원문 PanelHeight의 실제 자식 기본높이/배율 쓰기다. 0.909에서 추가됐다.</summary>
    private static void SetPanelHeight(uint token, double height, HudNsInfoMetaHooks hooks)
    {
        GumpCreateNode node = Need(hooks.Node)(token) ?? throw new InvalidOperationException("NSInfo 플레이어 배치의 실제 패널 없음");
        node.BaseHeight = (float)height;
        node.Height = (float)(height * node.Scale);
    }
}

// 일반 부착/두 현재 관문 뒤에는 비활성 전투도 공통 스크롤/자식 배치를 수행한다.
// cpppj/src/client/HudNsInfoMeta.cpp 의 LayoutMetaBattleInfo(0047b480) 를 이식한다.
// 0.910에서 RU-3 NSInfo HUD 묶음용으로 추가됐다.
public static class HudNsInfoMetaBattle
{
    /// <summary>선택된 실제 장치만 요구하며 가짜 성공으로 대신하지 않는다. 0.910에서 추가됐다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("NSInfo 배틀 배치의 실제 선택 장치 미연결");

    /// <summary>지정한 실제 폭만 읽고 원문 필드 밖 접근은 그 위치에서 거부한다. 0.910에서 추가됐다.</summary>
    private static uint ReadField(ReadOnlySpan<byte> bytes, int offset, int width = 4)
    {
        // 낮은 BYTE부터 원문 폭만 조립한다.
        if (offset < 0 || offset > bytes.Length || width > bytes.Length - offset)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "NSInfo 배틀 배치의 실제 CS 필드 부족");
        }

        uint value = 0;
        // width바이트를 리틀 엔디언으로 합쳐 정수값을 만든다.
        for (int index = 0; index < width; index++)
        {
            value |= (uint)bytes[offset + index] << (8 * index);
        }

        return value;
    }

    /// <summary>원문 현재 자식의 기본폭을 쓰뒤 같은 배율의 float 결과만 저장한다. 0.910에서 추가됐다.</summary>
    private static void SetWidth(uint token, double width, HudNsInfoMetaHooks hooks)
    {
        GumpCreateNode node = Need(hooks.Node)(token) ?? throw new InvalidOperationException("NSInfo 배틀 배치의 실제 자식 없음");
        node.BaseWidth = (float)width;
        node.Width = (float)(width * node.Scale);
    }

    /// <summary>원문 0047b430은 원문 범위에 맞는 고정 그림 문자열을 반환하며 현재 언어 번역을 추가하지 않는다. 0.910에서 추가됐다.</summary>
    private static string Category(int option)
    {
        if (option > 0 && option < 5)
        {
            return "~[I93.110]";
        }

        if (option > 4 && option < 11)
        {
            return "~[I93.117]";
        }

        if (option > 10 && option < 14)
        {
            return "~[I93.116]";
        }

        if (option >= 14 && option <= 21)
        {
            return "~[I93.115]";
        }

        return "~[I93.112]";
    }

    /// <summary>파생 +b4..163의 실제 현재 DWORD를 주소 순서가 아닌 원문 쓰기 순서로 지정한다. 0.910에서 추가됐다.</summary>
    private static void Setting(HudBattleInfoNode node, int offset, uint value)
    {
        ArgumentNullException.ThrowIfNull(node);
        int relative = offset - 0xb4;
        node.Settings[relative / 8, (relative % 8) / 4] = value;
    }

    /// <summary>일부 현재 설정 쌍을 보존하는 원문 분기를 전체 초기화로 대체하지 않는다. 0.910에서 추가됐다.</summary>
    /// <param name="node">같은 0x16c BattleInfo 노드다.</param>
    /// <param name="gameType">게임 종류 번호다.</param>
    public static void PrepareSettings(HudBattleInfoNode node, uint gameType)
    {
        ArgumentNullException.ThrowIfNull(node);
        switch (gameType)
        {
            case 1:
                Setting(node, 0xd4, 2);
                Setting(node, 0xe4, 1);
                Setting(node, 0x138, 0);
                Setting(node, 0x144, 1);
                break;
            case 2:
                Setting(node, 0xd4, 3);
                Setting(node, 0xe0, 1);
                Setting(node, 0xe4, 2);
                Setting(node, 0x100, 1);
                Setting(node, 0x128, 1);
                Setting(node, 0x138, 1);
                Setting(node, 0x140, 1);
                Setting(node, 0x144, 2);
                Setting(node, 0x148, 1);
                goto extra;
            case 3:
                Setting(node, 0xd4, 3);
                Setting(node, 0xe0, 0);
                Setting(node, 0xe4, 2);
                Setting(node, 0x100, 0);
                Setting(node, 0x128, 0);
                Setting(node, 0x138, 0);
                Setting(node, 0x140, 0);
                Setting(node, 0x144, 0);
                Setting(node, 0x148, 0);
                Setting(node, 0x154, 2);
                Setting(node, 0x158, 1);
                Setting(node, 0x15c, 1);
                Setting(node, 0x160, 2);
                goto lower;
            case 4:
                Setting(node, 0xd4, 3);
                Setting(node, 0xe0, 1);
                Setting(node, 0xe4, 2);
                Setting(node, 0x100, 1);
                Setting(node, 0x128, 1);
                Setting(node, 0x138, 1);
                Setting(node, 0x140, 1);
                Setting(node, 0x144, 2);
                Setting(node, 0x148, 1);
                Setting(node, 0x150, 1);
                Setting(node, 0x154, 0);
                Setting(node, 0x158, 1);
                Setting(node, 0x15c, 0);
                Setting(node, 0x160, 1);
                goto common;
            default:
                Setting(node, 0xd4, 3);
                Setting(node, 0xe4, 2);
                Setting(node, 0x138, 1);
                Setting(node, 0x144, 2);
                break;
        }

        Setting(node, 0xe0, 0);
        Setting(node, 0x100, 0);
        Setting(node, 0x128, 0);
        Setting(node, 0x140, 0);
        Setting(node, 0x148, 0);
    extra:
        Setting(node, 0x154, 0);
        Setting(node, 0x158, 0);
        Setting(node, 0x15c, 0);
        Setting(node, 0x160, 0);
    lower:
        Setting(node, 0x150, 0);
    common:
        Setting(node, 0xbc, 2);
        Setting(node, 0xc4, 2);
        Setting(node, 0x12c, 2);
        Setting(node, 0x134, 2);
        Setting(node, 0x14c, 2);
        Setting(node, 0xc0, 1);
        Setting(node, 0xc8, 1);
        Setting(node, 0xcc, 0);
        Setting(node, 0xd0, 0);
        Setting(node, 0xd8, 1);
        Setting(node, 0xdc, 0);
        Setting(node, 0xe8, 1);
        Setting(node, 0xec, 1);
        Setting(node, 0xf0, 1);
        Setting(node, 0xf4, 1);
        Setting(node, 0xf8, 1);
        Setting(node, 0xfc, 0);
        Setting(node, 0x104, 0);
        Setting(node, 0x108, 0);
        Setting(node, 0x10c, 1);
        Setting(node, 0x110, 1);
        Setting(node, 0x114, 0);
        Setting(node, 0x118, 1);
        Setting(node, 0x11c, 1);
        Setting(node, 0x120, 1);
        Setting(node, 0x124, 1);
        Setting(node, 0x130, 1);
        Setting(node, 0x13c, 1);
    }

    /// <summary>일반 부착/두 현재 관문 뒤에는 비활성 전투도 공통 스크롤/자식 배치를 수행한다. 0.910에서 추가됐다.</summary>
    /// <param name="token">같은 0x16c BattleInfo 노드 토큰이다.</param>
    /// <param name="globals">두 원문 몸체가 현재 위치에서 읽는 실제 전역이다.</param>
    /// <param name="hooks">실제 UI 처리기·현재 색/기술 값이다.</param>
    public static void Layout(uint token, HudNsInfoMetaGlobals globals, HudNsInfoMetaHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        ArgumentNullException.ThrowIfNull(globals.Challenge);
        HudBattleInfoNode panel = Need(hooks.Battle)(token) ?? throw new InvalidOperationException("NSInfo 배틀 배치의 실제 BattleInfo 없음");
        Need(hooks.Push)(panel.Title);
        Need(hooks.Push)(panel.Body);
        Need(hooks.Push)(panel.Summary);
        Need(hooks.Replace)(panel.Title, "");
        UIntBox titleFlags = Need(hooks.TextFlags)(panel.Title) ?? throw new InvalidOperationException("NSInfo 배틀 배치의 실제 제목 플래그 없음");
        titleFlags.Value &= ~8u;
        Need(hooks.TextFlags)(panel.Title).Value &= ~0x10u;
        Need(hooks.Scrollable)(panel.Title, 1);
        Need(hooks.Slider)(panel.Title, 1);
        Need(hooks.Replace)(panel.Body, "");
        Need(hooks.TextFlags)(panel.Body).Value &= ~8u;
        Need(hooks.TextFlags)(panel.Body).Value &= ~0x10u;
        if (panel.Battle != 0)
        {
            ReadOnlyMemory<byte> battle = globals.Challenge.Battle(panel.Battle);
            if ((ReadField(battle.Span, 0, 1) & 1u) != 0)
            {
                Need(hooks.TextFlags)(panel.Title).Value |= 8u;
                ReadOnlyMemory<byte> options = battle.Slice(0x59);
                PrepareSettings(panel, ReadField(options.Span, 0, 1));
                Need(hooks.Parse)(panel.Title, "~y~E~[T1]Game Type~[T0]\n");
                string type = Need(hooks.OptionValueText)(options, 0);
                Need(hooks.Parse)(panel.Title, "~a~[T1]~w~E" + type + "~[T0]\n");
                Need(hooks.Parse)(panel.Title, "~y~E~[T23]Game Options~[T0]~w~[T24]  (~sSort By~w)~[T0]\n");
                // mode2는 활성 전체 값/편집 태그를 쓰고 그 외는 현재 값이 기준과 다른 활성행만 쓴다.
                for (uint option = 1; option < 22; option++)
                {
                    if (panel.Mode == 2)
                    {
                        if (panel.Settings[(int)option, 1] == 0)
                        {
                            continue;
                        }

                        string value = Need(hooks.OptionValueText)(options, unchecked((int)option));
                        string name = Need(hooks.OptionNameText)(unchecked((int)option));
                        Need(hooks.Parse)(panel.Title, Category(unchecked((int)option)) + "~[T" + (option + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + "]~w~E" + name + ": ~[T0]~[T" + (option + 27).ToString(System.Globalization.CultureInfo.InvariantCulture) + "]~i" + value + "~[T0]\n");
                    }
                    else
                    {
                        if (ReadField(options.Span, (int)option, 1) == panel.Settings[(int)option, 0] || panel.Settings[(int)option, 1] == 0)
                        {
                            continue;
                        }

                        string value = Need(hooks.OptionValueText)(options, unchecked((int)option));
                        string name = Need(hooks.OptionNameText)(unchecked((int)option));
                        Need(hooks.Parse)(panel.Title, Category(unchecked((int)option)) + "~[T" + (option + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + "]~w~E" + name + ": ~[T0]~i" + value + "~[T0]\n");
                    }
                }

                if (panel.Mode == 1)
                {
                    Need(hooks.Parse)(panel.Title, "~w~E~[T23]Click To Add~[T0]\n");
                }

                Need(hooks.Parse)(panel.Title, "~y~E~[T1000]Excluded:~[T0]\n");
                uint excluded = 0;
                // 원문은 count를 매회 다시 읽는다. 첫 행 번호 1과 TYPE+122 태그를 사용하고 실제 배열 밖은 명시 거부한다.
                while (excluded < ReadField(options.Span, 0x16, 1))
                {
                    uint typeNumber = ReadField(options.Span, 0x17 + (int)excluded, 1);
                    string name = Need(hooks.Describe)(typeNumber);
                    uint tag = ReadField(options.Span, 0x17 + (int)excluded, 1) + 122u;
                    Need(hooks.Parse)(panel.Title, "~j~E" + (excluded + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ") ~[T" + tag.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]~N~w" + name + "~[T0]\n");
                    excluded++;
                }

                if (excluded + 122u < 162u)
                {
                    string add = Need(hooks.Translate)("Click To Add");
                    Need(hooks.Parse)(panel.Title, "~j~E" + (excluded + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ") ~[T1000]~N~w" + add + "~[T0]\n");
                }
            }
        }

        SetWidth(panel.Summary, panel.BaseWidth, hooks);
        SetWidth(panel.Title, panel.BaseWidth, hooks);
        SetPanelHeight(panel.Title, panel.BaseHeight, hooks);
        if (panel.Bytes[0] == 0)
        {
            Need(hooks.RequestTop)(panel.Title);
            Need(hooks.RequestTop)(panel.Body);
            panel.Bytes[0] = 1;
        }

        Need(hooks.Attach)(panel.Title, 0, 0, token, 0);
        GumpCreateNode summaryNode = Need(hooks.Node)(panel.Summary) ?? throw new InvalidOperationException("NSInfo 배틀 배치의 실제 요약 없음");
        GumpCreateNode titleNode = Need(hooks.Node)(panel.Title) ?? throw new InvalidOperationException("NSInfo 배틀 배치의 실제 제목 없음");
        Need(hooks.Attach)(panel.Summary, (float)(((double)panel.BaseWidth - summaryNode.BaseWidth) * 0.5), (float)((double)titleNode.BaseHeight + 2.0), token, 0);
        Need(hooks.Attach)(panel.Body, 0, (float)((double)summaryNode.Y + summaryNode.BaseHeight + 2.0), token, 0);
    }

    /// <summary>원문 PanelHeight의 실제 자식 기본높이/배율 쓰기다. 0.910에서 추가됐다.</summary>
    private static void SetPanelHeight(uint token, double height, HudNsInfoMetaHooks hooks)
    {
        GumpCreateNode node = Need(hooks.Node)(token) ?? throw new InvalidOperationException("NSInfo 배틀 배치의 실제 패널 없음");
        node.BaseHeight = (float)height;
        node.Height = (float)(height * node.Scale);
    }
}
