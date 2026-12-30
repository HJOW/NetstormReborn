// 메타 포인터의 폴링 강조와 모드6 바다 클릭 예약을 같은 실제 입력 FIFO에 연결한다.
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 ClientMetaPointerInput 형식이 있다.
namespace Netstorm.Client.Input;

// 원문 ClientMetaPointerInput의 화면 밖·잠금·모드 분기를 현재 선택·커서 장치에 연결한다.
public static class ClientMetaPointerInput
{
    /// <summary>항해 위치 예약 명령(chalsailpos)이다.</summary>
    /// <remarks>사용법은 모드6 분배 때 큐에 넣는다. cpppj client/GameMenuCommands.cpp의 chalsailpos와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint MetaSailPositionCommand = 0x0200006cu;

    /// <summary>원문 Pack의 사건 좌표 역투영 포장이다.</summary>
    /// <param name="x">역투영한 월드 가로다.</param>
    /// <param name="y">역투영한 월드 세로다.</param>
    /// <returns>가로 상위·세로 하위 WORD를 포장한 값이다.</returns>
    /// <remarks>사용법은 모드6 분배 때 호출한다. 원문처럼 유한·범위 밖은 0으로 자르고 하위 DWORD만 쓴 뒤 가로를 16비트 왼쪽으로 민다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint PackMetaSail(float x, float y)
    {
        uint lowX = unchecked((uint)RawCameraView.FtolLow(x));
        uint lowY = unchecked((uint)RawCameraView.FtolLow(y));
        return unchecked((lowX << 16) | (lowY & 0xffffu));
    }

    /// <summary>원문 Inside의 현재 폴링 좌표 영역 판정이다.</summary>
    /// <param name="view">현재 메타 지도 영역이다.</param>
    /// <param name="mouseX">현재 폴링한 화면 가로다.</param>
    /// <param name="mouseY">현재 폴링한 화면 세로다.</param>
    /// <returns>영역 안이면 참이다.</returns>
    /// <remarks>사용법은 모드6 분배 때 확인한다. 사건 좌표가 아니라 앞선 폴링 좌표를 읽는 원문 순서를 지킨다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsInsideMetaView(ScreenRect view, int mouseX, int mouseY)
    {
        return view.Left <= mouseX && mouseX < view.Right && view.Top <= mouseY && mouseY < view.Bottom;
    }

    /// <summary>원문 모드6의 빈 바다 클릭 분배다.</summary>
    /// <param name="evt">이번 클릭 사건이다.</param>
    /// <param name="view">현재 메타 지도 영역이다.</param>
    /// <param name="mouseX">앞선 폴링한 화면 가로다.</param>
    /// <param name="mouseY">앞선 폴링한 화면 세로다.</param>
    /// <param name="project">화면점을 월드점으로 바꾸는 실제 역투영이다.</param>
    /// <param name="pushCommand">같은 실제 입력 FIFO 예약이다.</param>
    /// <param name="highlight">현재 강조 모드 쓰기다.</param>
    /// <returns>모드6은 영역 밖에서도 소비하므로 항상 참이다.</returns>
    /// <remarks>사용법은 선택 모드가 6일 때 호출한다. 영역 안에서만 사건 좌표를 역투영·포장해 0x0200006c를 x=0·y=값으로 예약하고 강조를 끈다. 물리 입력이나 상태 직접 변경 대신 FIFO만 쓴다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMetaModeSix(InputEvent evt, ScreenRect view, int mouseX, int mouseY, Func<int, int, (float X, float Y)> project, Action<uint, int, int> pushCommand, Action<uint> highlight)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(pushCommand);
        ArgumentNullException.ThrowIfNull(highlight);
        if (IsInsideMetaView(view, mouseX, mouseY))
        {
            (float worldX, float worldY) = project(evt.X, evt.Y);
            uint packed = PackMetaSail(worldX, worldY);
            pushCommand(MetaSailPositionCommand, 0, unchecked((int)packed));
            highlight(0);
        }

        return true;
    }

    /// <summary>이동 목적지 예약 명령(WorldDestSelected)이다.</summary>
    /// <remarks>사용법은 모드2·5 분배 때 큐에 넣는다. cpppj client/RawUserSelection.h의 kWorldDestinationSelectedCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint MetaWorldDestinationCommand = 0x02000044u;

    /// <summary>원문 모드2·5의 운반체 이동 분배다.</summary>
    /// <param name="evt">이번 클릭 사건이다.</param>
    /// <param name="special">현재 특수 추상 값이며 0이 아니면 Ctrl 강제와 함께 1을 쓴다.</param>
    /// <param name="selected">현재 선택 SID다.</param>
    /// <param name="project">사건 좌표를 월드점으로 바꾸는 실제 역투영이다.</param>
    /// <param name="pick">Ctrl 강제를 반영한 실제 객체 선택이다.</param>
    /// <param name="extend">Shift 때 현재 다중 선택 확장이다.</param>
    /// <param name="pushCommand">같은 실제 입력 FIFO 예약이다.</param>
    /// <param name="moveMultiple">현재 다중 선택의 실제 운반체 전송이다.</param>
    /// <param name="commit">같은 운반체 입력 본체의 실제 이동 요청이다.</param>
    /// <returns>모드2·5는 항상 소비하므로 참이다.</returns>
    /// <remarks>사용법은 선택 모드가 2·5일 때 호출한다. Shift면 확장만 하고, 아니면 사건 좌표를 절삭해 목적지 통지(Ftol 정수)·다중 전송(원본 float 비트)·현재 선택 이동을 원문 순서로 수행한다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMetaMoveMode(InputEvent evt, uint special, uint selected, Func<int, int, (float X, float Y)> project, Func<InputEvent, uint, uint> pick, Action<uint, uint> extend, Action<uint, int, int> pushCommand, Action<uint, uint, Action<uint, uint, uint>> moveMultiple, Action<uint, RawPathPoint> commit)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(pick);
        ArgumentNullException.ThrowIfNull(extend);
        ArgumentNullException.ThrowIfNull(pushCommand);
        ArgumentNullException.ThrowIfNull(moveMultiple);
        ArgumentNullException.ThrowIfNull(commit);
        bool control = (evt.Code & InputCode.Control) != 0;
        uint force = control && special != 0 ? 1u : 0u;
        uint sid = pick(evt, force);
        if ((evt.Code & InputCode.Shift) != 0)
        {
            extend(sid, force);
            return true;
        }

        (float worldX, float worldY) = project(evt.X, evt.Y);
        (float truncatedX, float truncatedY) = RawCursorPosition.TruncatePoint(worldX, worldY);
        uint fixedX = unchecked((uint)RawCameraView.FtolLow(truncatedX));
        uint fixedY = unchecked((uint)RawCameraView.FtolLow(truncatedY));
        pushCommand(MetaWorldDestinationCommand, unchecked((int)fixedX), unchecked((int)fixedY));
        uint bitX = BitConverter.SingleToUInt32Bits(truncatedX);
        uint bitY = BitConverter.SingleToUInt32Bits(truncatedY);
        moveMultiple(bitX, bitY, (number, x, y) => commit(number, new RawPathPoint(BitConverter.UInt32BitsToSingle(x), BitConverter.UInt32BitsToSingle(y))));
        commit(selected, new RawPathPoint(truncatedX, truncatedY));
        return true;
    }

    /// <summary>원문 Event 진입의 마우스 판정이다.</summary>
    /// <param name="code">검사할 사건 코드다.</param>
    /// <returns>좌·우 버튼이면 참이다.</returns>
    /// <remarks>사용법은 정지·뗌 우회와 모드 분기 전에 호출한다. 수식 비트를 걷어낸 뒤 좌·우 버튼만 구별한다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsMetaPointerButton(uint code)
    {
        uint masked = code & 0x03ffffffu;
        return masked == InputCode.LeftButton || masked == InputCode.RightButton;
    }

    /// <summary>원문 Event 진입의 정지·뗌 우회 판정이다.</summary>
    /// <param name="code">검사할 사건 코드다.</param>
    /// <param name="paused">현재 정지 여부다.</param>
    /// <returns>우회하면 참이다.</returns>
    /// <remarks>사용법은 마우스 판정 뒤 호출한다. 우회 때는 마우스 여부만 돌려주고 포인터·키 처리를 건너뛴다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool ShouldBypassMetaEvent(uint code, bool paused)
    {
        return (code & InputCode.Release) != 0 || paused;
    }

    /// <summary>원문 ESC의 선택 해제 본체다.</summary>
    /// <param name="select">같은 실제 선택 본체다.</param>
    /// <remarks>사용법은 ESC 때 호출한다. 정지 중에도 enabled·demo·정리·가상 통지 순서를 같은 Select(0,0,0) 몸체로 실행한다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void DispatchMetaResetSelection(Func<uint, uint, uint, uint> select)
    {
        ArgumentNullException.ThrowIfNull(select);
        _ = select(0, 0, 0);
    }

    /// <summary>원문 모드1의 조각 줍기 분배다.</summary>
    /// <param name="evt">이번 클릭 사건이다.</param>
    /// <param name="pick">강제 0으로 고정한 실제 객체 선택이다.</param>
    /// <param name="take">같은 세션 커서의 실제 조각 취득이다.</param>
    /// <param name="play">현재 월드 음향의 실제 이름 재생이다.</param>
    /// <param name="highlight">현재 강조 모드 쓰기다.</param>
    /// <returns>모드1은 항상 소비하므로 참이다.</returns>
    /// <remarks>사용법은 선택 모드가 1일 때 호출한다. 객체가 있을 때만 취득·선택 음향을 재생하고 강조는 항상 끈다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMetaModeOne(InputEvent evt, Func<InputEvent, uint> pick, Action<uint, uint> take, Action<string, uint, int, int, uint, int> play, Action<uint> highlight)
    {
        ArgumentNullException.ThrowIfNull(pick);
        ArgumentNullException.ThrowIfNull(take);
        ArgumentNullException.ThrowIfNull(play);
        ArgumentNullException.ThrowIfNull(highlight);
        uint sid = pick(evt);
        if (sid != 0)
        {
            take(sid, 0);
            play("selectTab.wav", 0, 0, 0, 0, 0);
        }

        highlight(0);
        return true;
    }

    /// <summary>원문 우클릭 분배다.</summary>
    /// <param name="evt">이번 클릭 사건이다.</param>
    /// <param name="mode">현재 선택 모드이며 0이 아니면 해제만 한다.</param>
    /// <param name="special">현재 특수 추상 값이다.</param>
    /// <param name="editor">현재 편집 모드이며 0이 아니면 선택·따라가기를 한다.</param>
    /// <param name="challenge">현재 챌린지 모드인가.</param>
    /// <param name="playerKnown">현재 참가자 인식이 됐는가.</param>
    /// <param name="ownBattleFlag">내 참가자 기록 +0xa4이며 전투 중이면 0이 아니다.</param>
    /// <param name="pick">Ctrl 강제·특수/편집을 반영한 실제 객체 선택이다.</param>
    /// <param name="valid">실제 SID 물리 범위 판정이다.</param>
    /// <param name="select">같은 실제 선택 본체다.</param>
    /// <param name="highlight">현재 강조 모드 쓰기다.</param>
    /// <param name="follow">편집 모드의 실제 owner 따라가기다.</param>
    /// <param name="open">현재 객체 메뉴 열기다.</param>
    /// <param name="project">사건 좌표를 월드점으로 바꾸는 실제 역투영이다.</param>
    /// <param name="openSail">빈 바다 항해 메뉴 열기며 번역 결선은 세션이 묶는다.</param>
    /// <returns>우클릭은 항상 소비하므로 참이다.</returns>
    /// <remarks>사용법은 오른쪽 버튼 때 호출한다. 모드가 있으면 강조·선택을 끄고, 유효 객체는 편집이면 선택·따라가기 뒤 메뉴를 열며, 빈 곳은 비챌린지·미인식이면 선택을 끄고 항해 가능이면 항해 메뉴를 연다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMetaRightClick(InputEvent evt, int mode, uint special, uint editor, bool challenge, bool playerKnown, uint ownBattleFlag, Func<InputEvent, uint, uint> pick, Func<uint, bool> valid, Func<uint, uint, uint, uint> select, Action<uint> highlight, Action<uint> follow, Action<uint, InputEvent> open, Func<int, int, (float X, float Y)> project, Action<uint, InputEvent> openSail)
    {
        ArgumentNullException.ThrowIfNull(pick);
        ArgumentNullException.ThrowIfNull(valid);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(highlight);
        ArgumentNullException.ThrowIfNull(follow);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(openSail);
        if (mode != 0)
        {
            highlight(0);
            _ = select(0, 0, 0);
            return true;
        }

        bool control = (evt.Code & InputCode.Control) != 0;
        uint force = control && (special != 0 || editor != 0) ? 1u : 0u;
        uint sid = pick(evt, force);
        if (valid(sid))
        {
            if (editor != 0)
            {
                _ = select(sid, 0, 0);
                follow(sid);
            }

            open(sid, evt);
            return true;
        }

        if (!challenge || !playerKnown)
        {
            _ = select(0, 0, 0);
        }
        else if (ownBattleFlag == 0)
        {
            (float worldX, float worldY) = project(evt.X, evt.Y);
            uint packed = PackMetaSail(worldX, worldY);
            openSail(packed, evt);
        }

        return true;
    }

    /// <summary>구역 기록 조회 예약 명령(querydecendtochallevel)이다.</summary>
    /// <remarks>사용법은 챌린지 구역 표식 클릭 때 큐에 넣는다. cpppj client/GameMenuCommands.cpp의 querydecendtochallevel과 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint MetaDescendCommand = 0x020000e8u;

    /// <summary>원문 챌린지 객체 클릭 분배다.</summary>
    /// <param name="evt">이번 클릭 사건이다.</param>
    /// <param name="special">현재 특수 추상 값이다.</param>
    /// <param name="editor">현재 편집 모드이며 0이 아니면 강제한다.</param>
    /// <param name="pick">Ctrl 강제·특수/편집을 반영한 실제 객체 선택이다.</param>
    /// <param name="valid">실제 SID 물리 범위 판정이다.</param>
    /// <param name="readType">객체 원문 +10의 1바이트 종류 읽기다.</param>
    /// <param name="battleType">현재 전투 섬 종류 값이다.</param>
    /// <param name="zoneType">현재 구역 표식 종류 값이다.</param>
    /// <param name="open">현재 객체 메뉴 열기다.</param>
    /// <param name="readWord">객체 원문 +0xc의 2바이트 읽기다.</param>
    /// <param name="readZoneRecord">구역 기록의 실제 DWORD 읽기다.</param>
    /// <param name="pushCommand">같은 실제 입력 FIFO 예약이다.</param>
    /// <returns>전투·구역이면 소비하므로 참, 아니면 거짓이다.</returns>
    /// <remarks>사용법은 챌린지 모드에서 모드 분배 뒤 호출한다. 전투 섬은 메뉴를 열고, 구역 표식은 기록을 읽어 0x020000e8을 x=0·y=값으로 예약한다. 그 밖은 거짓을 돌려 항해·일반 선택으로 넘긴다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMetaChallengeObject(InputEvent evt, uint special, uint editor, Func<InputEvent, uint, uint> pick, Func<uint, bool> valid, Func<uint, uint> readType, uint battleType, uint zoneType, Action<uint, InputEvent> open, Func<uint, uint> readWord, Func<uint, uint> readZoneRecord, Action<uint, int, int> pushCommand)
    {
        ArgumentNullException.ThrowIfNull(pick);
        ArgumentNullException.ThrowIfNull(valid);
        ArgumentNullException.ThrowIfNull(readType);
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(readWord);
        ArgumentNullException.ThrowIfNull(readZoneRecord);
        ArgumentNullException.ThrowIfNull(pushCommand);
        bool control = (evt.Code & InputCode.Control) != 0;
        uint force = control && (special != 0 || editor != 0) ? 1u : 0u;
        uint sid = pick(evt, force);
        if (!valid(sid))
        {
            return false;
        }

        uint type = readType(sid);
        if (type == battleType)
        {
            open(sid, evt);
            return true;
        }

        if (type == zoneType)
        {
            uint at = unchecked(readWord(sid) * 144u);
            uint record = readZoneRecord(at);
            pushCommand(MetaDescendCommand, 0, unchecked((int)record));
            return true;
        }

        return false;
    }

    /// <summary>원문 챌린지 빈 바다 항해 분배다.</summary>
    /// <param name="evt">이번 클릭 사건이다.</param>
    /// <param name="inside">앞선 폴링 좌표가 지도 영역 안인가.</param>
    /// <param name="playerKnown">현재 참가자 인식이 됐는가.</param>
    /// <param name="ownBattleFlag">내 참가자 기록 +0xa4이며 전투 중이면 0이 아니다.</param>
    /// <param name="project">사건 좌표를 월드점으로 바꾸는 실제 역투영이다.</param>
    /// <param name="pushCommand">같은 실제 입력 FIFO 예약이다.</param>
    /// <param name="tell">현재 Tell UI 예약이다.</param>
    /// <remarks>사용법은 챌린지 객체 분배 뒤·일반 선택 전에 호출한다. 영역·인식 안에서만 사건 좌표를 역투영·포장해 전투 중이 아니면 0x0200006c를 x=0·y=값으로 예약하고 전투 중이면 QueryLeaveChalBattle(값)을 알린다. 소비 여부를 돌려주지 않고 일반 선택으로 넘어간다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void DispatchMetaSail(InputEvent evt, bool inside, bool playerKnown, uint ownBattleFlag, Func<int, int, (float X, float Y)> project, Action<uint, int, int> pushCommand, Action<string> tell)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(pushCommand);
        ArgumentNullException.ThrowIfNull(tell);
        if (!inside || !playerKnown)
        {
            return;
        }

        (float worldX, float worldY) = project(evt.X, evt.Y);
        uint packed = PackMetaSail(worldX, worldY);
        if (ownBattleFlag == 0)
        {
            pushCommand(MetaSailPositionCommand, 0, unchecked((int)packed));
            return;
        }

        tell("QueryLeaveChalBattle(" + unchecked((int)packed).ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
    }

    /// <summary>원문 일반 좌클릭 선택 후처리다.</summary>
    /// <param name="sid">선택할 대상 SID다.</param>
    /// <param name="force">원문의 비선택·추상 관문 우회 값이다.</param>
    /// <param name="control">Ctrl 누름 여부다.</param>
    /// <param name="special">현재 특수 추상 값이다.</param>
    /// <param name="evt">이번 클릭 사건이다.</param>
    /// <param name="select">같은 실제 선택 본체다.</param>
    /// <param name="trace">현재 special 지점 진단 장치다.</param>
    /// <param name="edit">현재 편집 후처리 장치다.</param>
    /// <remarks>사용법은 챌린지·항해 분배 뒤 일반 좌클릭 때 호출한다. 선택 뒤 현재 special 지점 진단·편집 후처리를 원문 순서로 실행한다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void DispatchMetaPrimary(uint sid, uint force, bool control, uint special, InputEvent evt, Func<uint, uint, uint, uint> select, SpecialPointerTraceHooks trace, ObjectOwnerCommands.EditorPrimarySelectionHooks edit)
    {
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentNullException.ThrowIfNull(edit);
        _ = select(sid, force, 1);
        SpecialPointerTrace.TraceSpecialPointer(control, special, evt, trace);
        ObjectOwnerCommands.FinishEditorPrimarySelection(control, edit);
    }

    /// <summary>원문 클릭 메뉴 열기와 열기 음향이다.</summary>
    /// <param name="sid">열 대상 객체 SID다.</param>
    /// <param name="evt">이번 클릭 사건이다.</param>
    /// <param name="openMenu">현재 객체 메뉴 열기이며 열면 참이다.</param>
    /// <param name="play">현재 월드 음향의 실제 이름 재생이다.</param>
    /// <returns>메뉴를 열면 참이다.</returns>
    /// <remarks>사용법은 유효 객체 클릭·챌린지 전투 섬 클릭 때 호출한다. 현재 실제 +ac가 비영이면 메뉴 없이 입력만 예약해도 원문 열기 음향을 재생한다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMetaOpen(uint sid, InputEvent evt, Func<uint, InputEvent, bool> openMenu, Action<string, uint, int, int, uint, int> play)
    {
        ArgumentNullException.ThrowIfNull(openMenu);
        ArgumentNullException.ThrowIfNull(play);
        if (openMenu(sid, evt))
        {
            play("opengump.wav", 0, 0, 0, 0, 0);
            return true;
        }

        return false;
    }

    /// <summary>원문 Event 초반 가드 분배다.</summary>
    /// <param name="evt">이번 입력 사건이다.</param>
    /// <param name="paused">현재 정지 여부다.</param>
    /// <param name="readConfig">설정 정수 조회이며 없으면 0이다.</param>
    /// <param name="writeSnap">스냅 DWORD 쓰기다.</param>
    /// <param name="writeFlags">배치 불가 표시 쓰기다.</param>
    /// <param name="lockDepth">조각을 든 깊이이다.</param>
    /// <param name="rotateMode">현재 회전 모드이다.</param>
    /// <param name="drop">실제 내려놓기 본체다.</param>
    /// <param name="rotate">실제 회전 본체다.</param>
    /// <param name="cancel">실제 취소 본체다.</param>
    /// <param name="closePopups">팝업 닫기 효과다.</param>
    /// <param name="production">현재 생산 단축 장치다.</param>
    /// <param name="selection">현재 선택 키 장치다.</param>
    /// <returns>소비하면 참, 마우스 판정으로 넘기면 거짓이다.</returns>
    /// <remarks>사용법은 정지·뗌 우회 뒤 호출한다. 설정 읽기·커서 입력·생산 단축·선택 키를 원문 순서로 수행하고 마우스 검사는 호출자가 잇는다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMetaEarlyGuards(InputEvent evt, bool paused, Func<string, int> readConfig, Action<uint> writeSnap, Action<uint> writeFlags, uint lockDepth, uint rotateMode, Action drop, Action<int> rotate, Action cancel, Action closePopups, ProductionShortcutHooks production, SelectionKeyInputHooks selection)
    {
        ArgumentNullException.ThrowIfNull(readConfig);
        ArgumentNullException.ThrowIfNull(writeSnap);
        ArgumentNullException.ThrowIfNull(writeFlags);
        ArgumentNullException.ThrowIfNull(drop);
        ArgumentNullException.ThrowIfNull(rotate);
        ArgumentNullException.ThrowIfNull(cancel);
        ArgumentNullException.ThrowIfNull(closePopups);
        ArgumentNullException.ThrowIfNull(production);
        ArgumentNullException.ThrowIfNull(selection);
        int snap = readConfig("cursorSnapToGrid");
        int cannot = readConfig("cursorShowCannotPlace");
        writeSnap(unchecked((uint)snap));
        writeFlags(unchecked((uint)cannot));
        if (lockDepth == 0 && RawCursorHandleInput.DispatchCursorHandleInput(evt, lockDepth, rotateMode, drop, rotate, cancel, closePopups))
        {
            return true;
        }

        if (ProductionShortcuts.Queue(evt, paused, production))
        {
            return true;
        }

        if (SelectionKeyInput.DispatchSelectionKeyInput(evt, selection))
        {
            return true;
        }

        return false;
    }

    /// <summary>원문 Poll의 현재 이동 강조·실제 활성 커서 갱신이다.</summary>
    /// <param name="pointer">현재 폴링 사건이다.</param>
    /// <param name="lockDepth">조각을 든 깊이이며 0이면 미리보기가 없다.</param>
    /// <param name="mode">현재 선택 모드다.</param>
    /// <param name="selected">현재 선택 SID다.</param>
    /// <param name="mouseX">현재 폴링한 화면 가로다.</param>
    /// <param name="mouseY">현재 폴링한 화면 세로다.</param>
    /// <param name="updateCursor">조각이 없을 때 실제 커서 위치 갱신이다.</param>
    /// <param name="project">폴링 좌표를 월드점으로 바꾸는 실제 역투영이다.</param>
    /// <param name="highlight">모드2·5에서 같은 운반체 강조 본체다.</param>
    /// <remarks>사용법은 오버레이 뒤 매 프레임 호출한다. 창 밖이면 갱신하지 않고, 잠금이 풀리면 커서만 갱신하며, 모드2·5에서만 폴링 좌표를 절삭해 같은 선택 강조를 호출한다. 별도 프레임·통신 진행은 하지 않는다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void PollMetaPointer(InputEvent pointer, uint lockDepth, int mode, uint selected, int mouseX, int mouseY, Action<int, int> updateCursor, Func<int, int, (float X, float Y)> project, Action<uint, RawPathPoint, uint> highlight)
    {
        if ((pointer.Code & InputCode.Outside) != 0)
        {
            return;
        }

        if (lockDepth == 0)
        {
            ArgumentNullException.ThrowIfNull(updateCursor);
            updateCursor(pointer.X, pointer.Y);
            return;
        }

        if (mode == 2 || mode == 5)
        {
            ArgumentNullException.ThrowIfNull(project);
            ArgumentNullException.ThrowIfNull(highlight);
            (float worldX, float worldY) = project(mouseX, mouseY);
            (float truncatedX, float truncatedY) = RawCursorPosition.TruncatePoint(worldX, worldY);
            highlight(selected, new RawPathPoint(truncatedX, truncatedY), 0);
        }
    }

    /// <summary>원문 LongPressAt의 메타 사실 조회다.</summary>
    /// <param name="evt">이번 입력 사건이다.</param>
    /// <param name="view">현재 메타 지도 영역이다.</param>
    /// <param name="mode">현재 선택 모드다.</param>
    /// <param name="paused">현재 정지 여부다.</param>
    /// <param name="special">현재 특수 추상 값이다.</param>
    /// <param name="editor">현재 편집 모드이다.</param>
    /// <param name="challenge">현재 챌린지 모드인가.</param>
    /// <param name="playerKnown">현재 참가자 인식이 됐는가.</param>
    /// <param name="ownBattleFlag">내 참가자 기록 +0xa4이며 전투 중이면 0이 아니다.</param>
    /// <param name="lockDepth">조각을 든 깊이다. 0이고 미리보기가 있으면 조각을 든 상태다.</param>
    /// <param name="preview">현재 커서 미리보기 값이다.</param>
    /// <param name="pick">Ctrl 강제를 반영한 실제 객체 선택이다.</param>
    /// <param name="valid">실제 SID 물리 범위 판정이다.</param>
    /// <returns>판정에 필요한 사실만 채운다. 선택·메뉴·통신은 실행하지 않는다.</returns>
    /// <remarks>사용법은 길게 누르기 판정 때 실제 Pick/항해 관문만 읽는다. cpppj client/ClientMetaPointerInput.cpp의 LongPressAt과 같고 2026-12-13 DN-LPRC-3b에서 추가됐다.</remarks>
    public static LongPressFacts QueryMetaLongPressFacts(InputEvent evt, ScreenRect view, int mode, bool paused, uint special, uint editor, bool challenge, bool playerKnown, uint ownBattleFlag, uint lockDepth, uint preview, Func<InputEvent, uint, uint> pick, Func<uint, bool> valid)
    {
        ArgumentNullException.ThrowIfNull(pick);
        ArgumentNullException.ThrowIfNull(valid);
        var facts = new LongPressFacts();
        if (!IsInsideMetaView(view, evt.X, evt.Y))
        {
            return facts;
        }

        facts.Surface = LongPressSurface.Meta;
        facts.InputMode = unchecked((uint)mode);
        facts.PieceHeld = lockDepth == 0 && preview != 0;
        if (paused || facts.InputMode != 0)
        {
            return facts;
        }

        bool control = (evt.Code & InputCode.Control) != 0;
        uint force = control && (special != 0 || editor != 0) ? 1u : 0u;
        facts.PickedObject = valid(pick(evt, force));
        facts.MetaSailMenu = challenge && playerKnown && ownBattleFlag == 0;
        return facts;
    }
}
