// 메타 클릭 사건의 우회·가드·모드·챌린지·일반 선택을 같은 실제 장치에 연결한다.
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 MetaEventHooks, MetaEventDispatch 형식이 있다.
namespace Netstorm.Client.Input;

// 원문 ClientMetaPointerInput::Event의 분기 순서와 같은 현재 장치 묶음이다.
public sealed record MetaEventHooks
{
    /// <summary>현재 정지 여부다.</summary>
    public bool Paused { get; init; }
    /// <summary>현재 선택 모드다.</summary>
    public int Mode { get; init; }
    /// <summary>현재 특수 추상 값이다.</summary>
    public uint Special { get; init; }
    /// <summary>현재 편집 모드다.</summary>
    public uint Editor { get; init; }
    /// <summary>현재 챌린지 모드인가.</summary>
    public bool Challenge { get; init; }
    /// <summary>현재 참가자 인식 여부다.</summary>
    public bool PlayerKnown { get; init; }
    /// <summary>내 참가자 기록 +0xa4이며 전투 중이면 0이 아니다.</summary>
    public uint OwnBattleFlag { get; init; }
    /// <summary>현재 선택 SID다.</summary>
    public uint Selected { get; init; }
    /// <summary>조각을 든 깊이다.</summary>
    public uint LockDepth { get; init; }
    /// <summary>현재 회전 모드다.</summary>
    public uint RotateMode { get; init; }
    /// <summary>현재 메타 지도 영역이다.</summary>
    public ScreenRect View { get; init; }
    /// <summary>앞선 폴링한 화면 가로다.</summary>
    public int MouseX { get; init; }
    /// <summary>앞선 폴링한 화면 세로다.</summary>
    public int MouseY { get; init; }
    /// <summary>현재 전투 섬 종류 값이다.</summary>
    public uint BattleType { get; init; }
    /// <summary>현재 구역 표식 종류 값이다.</summary>
    public uint ZoneType { get; init; }
    /// <summary>설정 정수 조회이며 없으면 0이다.</summary>
    public Func<string, int>? ReadConfig { get; init; }
    /// <summary>스냅 DWORD 쓰기다.</summary>
    public Action<uint>? WriteSnap { get; init; }
    /// <summary>배치 불가 표시 쓰기다.</summary>
    public Action<uint>? WriteFlags { get; init; }
    /// <summary>실제 내려놓기 본체다.</summary>
    public Action? Drop { get; init; }
    /// <summary>실제 회전 본체다.</summary>
    public Action<int>? RotateCursor { get; init; }
    /// <summary>실제 취소 본체다.</summary>
    public Action? Cancel { get; init; }
    /// <summary>팝업 닫기 효과다.</summary>
    public Action? ClosePopups { get; init; }
    /// <summary>현재 생산 단축 장치다.</summary>
    public ProductionShortcutHooks? Production { get; init; }
    /// <summary>현재 선택 키 장치다.</summary>
    public SelectionKeyInputHooks? SelectionKeys { get; init; }
    /// <summary>실제 객체 선택이다.</summary>
    public Func<InputEvent, uint, uint>? Pick { get; init; }
    /// <summary>실제 SID 물리 범위 판정이다.</summary>
    public Func<uint, bool>? Valid { get; init; }
    /// <summary>같은 실제 선택 본체다.</summary>
    public Func<uint, uint, uint, uint>? Select { get; init; }
    /// <summary>현재 강조 모드 쓰기다.</summary>
    public Action<uint>? Highlight { get; init; }
    /// <summary>편집 모드의 실제 owner 따라가기다.</summary>
    public Action<uint>? Follow { get; init; }
    /// <summary>현재 객체 메뉴 열기다.</summary>
    public Action<uint, InputEvent>? Open { get; init; }
    /// <summary>화면점을 월드점으로 바꾸는 실제 역투영이다.</summary>
    public Func<int, int, (float X, float Y)>? Project { get; init; }
    /// <summary>빈 바다 항해 메뉴 열기다.</summary>
    public Action<uint, InputEvent>? OpenSail { get; init; }
    /// <summary>객체 원문 +10의 1바이트 종류 읽기다.</summary>
    public Func<uint, uint>? ReadType { get; init; }
    /// <summary>객체 원문 +0xc의 2바이트 읽기다.</summary>
    public Func<uint, uint>? ReadWord { get; init; }
    /// <summary>구역 기록의 실제 DWORD 읽기다.</summary>
    public Func<uint, uint>? ReadZoneRecord { get; init; }
    /// <summary>같은 실제 입력 FIFO 예약이다.</summary>
    public Action<uint, int, int>? PushCommand { get; init; }
    /// <summary>Shift 때 현재 다중 선택 확장이다.</summary>
    public Action<uint, uint>? Extend { get; init; }
    /// <summary>현재 다중 선택의 실제 운반체 전송이다.</summary>
    public Action<uint, uint, Action<uint, uint, uint>>? MoveMultiple { get; init; }
    /// <summary>같은 운반체 입력 본체의 실제 이동 요청이다.</summary>
    public Action<uint, RawPathPoint>? Commit { get; init; }
    /// <summary>같은 세션 커서의 실제 조각 취득이다.</summary>
    public Action<uint, uint>? Take { get; init; }
    /// <summary>현재 월드 음향의 실제 이름 재생이다.</summary>
    public Action<string, uint, int, int, uint, int>? Play { get; init; }
    /// <summary>현재 special 지점 진단 장치다.</summary>
    public SpecialPointerTraceHooks? Trace { get; init; }
    /// <summary>현재 편집 후처리 장치다.</summary>
    public ObjectOwnerCommands.EditorPrimarySelectionHooks? Edit { get; init; }
    /// <summary>현재 Tell UI 예약이다.</summary>
    public Action<string>? Tell { get; init; }
}

// 원문 Event의 마우스·모드·챌린지·일반 선택 분기를 같은 순서로 잇는다.
public static class MetaEventDispatch
{
    /// <summary>도달한 실제 장치만 요구한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("메타 사건 조립의 실제 장치 미연결");

    /// <summary>도달한 실제 묶음만 요구한다.</summary>
    private static T NeedRef<T>(T? value) where T : class => value ?? throw new InvalidOperationException("메타 사건 조립의 실제 장치 묶음 미연결");

    /// <summary>원문 Event의 전체 클릭 분배다.</summary>
    /// <param name="evt">이번 입력 사건이다.</param>
    /// <param name="hooks">같은 현재 장치 묶음이다.</param>
    /// <returns>소비하면 참, 키·문자면 거짓이다.</returns>
    /// <remarks>사용법은 공통 GUI·모달 뒤 호출한다. 우회·초반 가드·마우스·우클릭·모드·챌린지·일반 선택을 원문 순서로 수행한다. cpppj client/ClientMetaPointerInput.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchMetaEvent(InputEvent evt, MetaEventHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (ClientMetaPointerInput.ShouldBypassMetaEvent(evt.Code, hooks.Paused)) return ClientMetaPointerInput.IsMetaPointerButton(evt.Code);
        if (ClientMetaPointerInput.DispatchMetaEarlyGuards(evt, hooks.Paused, Need(hooks.ReadConfig), Need(hooks.WriteSnap), Need(hooks.WriteFlags), hooks.LockDepth, hooks.RotateMode, Need(hooks.Drop), Need(hooks.RotateCursor), Need(hooks.Cancel), Need(hooks.ClosePopups), NeedRef(hooks.Production), NeedRef(hooks.SelectionKeys))) return true;
        if (!ClientMetaPointerInput.IsMetaPointerButton(evt.Code)) return false;
        if ((evt.Code & 0x03ffffffu) == InputCode.RightButton) return ClientMetaPointerInput.DispatchMetaRightClick(evt, hooks.Mode, hooks.Special, hooks.Editor, hooks.Challenge, hooks.PlayerKnown, hooks.OwnBattleFlag, Need(hooks.Pick), Need(hooks.Valid), Need(hooks.Select), Need(hooks.Highlight), Need(hooks.Follow), Need(hooks.Open), Need(hooks.Project), Need(hooks.OpenSail));
        if (hooks.Mode == 2 || hooks.Mode == 5) return ClientMetaPointerInput.DispatchMetaMoveMode(evt, hooks.Special, hooks.Selected, Need(hooks.Project), Need(hooks.Pick), Need(hooks.Extend), Need(hooks.PushCommand), Need(hooks.MoveMultiple), Need(hooks.Commit));
        if (hooks.Mode == 1) return ClientMetaPointerInput.DispatchMetaModeOne(evt, e => Need(hooks.Pick)(e, 0), Need(hooks.Take), Need(hooks.Play), Need(hooks.Highlight));
        if (hooks.Mode == 6) return ClientMetaPointerInput.DispatchMetaModeSix(evt, hooks.View, hooks.MouseX, hooks.MouseY, Need(hooks.Project), Need(hooks.PushCommand), Need(hooks.Highlight));
        if (hooks.Challenge)
        {
            if (ClientMetaPointerInput.DispatchMetaChallengeObject(evt, hooks.Special, hooks.Editor, Need(hooks.Pick), Need(hooks.Valid), Need(hooks.ReadType), hooks.BattleType, hooks.ZoneType, Need(hooks.Open), Need(hooks.ReadWord), Need(hooks.ReadZoneRecord), Need(hooks.PushCommand))) return true;
            ClientMetaPointerInput.DispatchMetaSail(evt, ClientMetaPointerInput.IsInsideMetaView(hooks.View, hooks.MouseX, hooks.MouseY), hooks.PlayerKnown, hooks.OwnBattleFlag, Need(hooks.Project), Need(hooks.PushCommand), Need(hooks.Tell));
        }

        bool control = (evt.Code & InputCode.Control) != 0;
        uint force = control && hooks.Special != 0 ? 1u : 0u;
        uint sid = Need(hooks.Pick)(evt, force);
        ClientMetaPointerInput.DispatchMetaPrimary(sid, force, control, hooks.Special, evt, Need(hooks.Select), NeedRef(hooks.Trace), NeedRef(hooks.Edit));
        return true;
    }
}
