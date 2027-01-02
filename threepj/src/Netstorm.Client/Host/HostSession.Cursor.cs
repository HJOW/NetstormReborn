using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

using Netstorm.Client.Display;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 실제 입력 경로가 같은 세션 풀·TYPE·게임 커서에서 취득·취소·조회·위치를 실행한다.
public sealed partial class HostSession
{
    /// <summary>같은 실제 풀·TYPE·게임 커서로 조립한 취득·취소 본체다.</summary>
    private RawCursorLifecycle? _cursorLifecycle;

    /// <summary>같은 실제 풀·TYPE·게임 커서로 조립한 내려놓기 조회·준비 본체다.</summary>
    private RawCursorPlacement? _cursorPlacement;
    /// <summary>같은 현재 카메라와 스냅을 빌린 커서 위치 본체다.</summary>
    private RawCursorPosition? _cursorPosition;
    /// <summary>현재 판정 결과에 따라 하드웨어 커서를 고르는 실제 장치다.</summary>
    private Action<uint>? _cursorSelect;
    /// <summary>같은 커서·현재 사정거리 상태를 빌리는 잠금·해제·회전 본체다.</summary>
    private RawCursorActions? _cursorActions;
    /// <summary>같은 실제 Session의 월드·GUI 내려놓기 본체다.</summary>
    private RawCursorDrop? _cursorDrop;
    /// <summary>같은 현재 커서·난수·내용물과 타이머를 사용하는 생산 조각 반환이다.</summary>
    private Action<uint, uint, uint>? _cursorReturnPiece;
    /// <summary>같은 실제 월드에서 로컬 예측과 요청 송신을 수행한다.</summary>
    private Action<ConstructionLocalRequest>? _cursorPlaceLocal;

    /// <summary>실제 입력 경로가 취득·취소를 요청하는 같은 세션 커서 수명이다.</summary>
    public RawCursorLifecycle CursorLifecycle => _cursorLifecycle ?? throw new InvalidOperationException("세션 커서 수명 미연결");

    /// <summary>같은 세션에 실제 포인터 위치 본체가 설치됐는지다.</summary>
    public bool CursorPositionReady => _cursorPosition is not null;

    /// <summary>상태 정리에서 같은 세션의 커서 수명 본체를 사용할 수 있는지 확인한다.</summary>
    public bool HasCursorRuntimeForState => _cursorLifecycle is not null;

    /// <summary>실제 입력 경로가 조회·준비를 요청하는 같은 세션 커서 배치다.</summary>
    public RawCursorPlacement CursorPlacement => _cursorPlacement ?? throw new InvalidOperationException("세션 커서 배치 미연결");

    /// <summary>도달한 누락 장치를 R6 작업으로 미룬다는 명시 실패다.</summary>
    private static T Missing<T>(string name) => throw new InvalidOperationException(name);

    /// <summary>같은 실제 풀·TYPE·게임 커서 상태로 커서 취득·취소·조회·위치 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="effects">호출자가 미리 묶은 수명 장치다. 비어 있으면 세션 실제 장치와 R6 명시 거부로 채운다.</param>
    /// <param name="placement">호출자가 미리 묶은 배치 장치다. 비어 있으면 세션 실제 장치와 R6 명시 거부로 채운다.</param>
    /// <param name="dropEffects">호출자가 미리 묶은 내려놓기 장치다. 비어 있으면 세션 실제 장치와 명시 거부로 채운다.</param>
    /// <param name="returnEffects">호출자가 미리 묶은 현재 조각 반환 설정이다.</param>
    /// <param name="constructionSend">원본 요청을 현재 서버 채널에 보내는 장치다.</param>
    /// <remarks>2026-11-26 1.046에서 DI-3 커서 호출자용으로 추가했다. 근거: cpppj RawCampaignCursor.cpp의 HandleInput 분기(왼쪽 Drop·0x1b Cancel)와 Take·GumpsChanged·Update 결선이다. 커널 프로세스는 같은 Host에 연결하고, 나머지 UI·음향 및 카메라 장치는 호출자가 잇는다.</remarks>
    public void BuildCursorDevices(IReadOnlyList<OriginalTypeRecord> types, CursorLifecycleHooks? effects = null, CursorPlacementHooks? placement = null, CursorDropHooks? dropEffects = null, CursorReturnPieceHooks? returnEffects = null, Action<uint, byte[]>? constructionSend = null)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (returnEffects is not null && ((returnEffects.AllocateTimer is null) != (returnEffects.CreateTimer is null))) throw new ArgumentException("커서 반환 정기 확보와 부착은 함께 연결해야 한다", nameof(returnEffects));
        if (_cursorLifecycle is not null || _cursorPlacement is not null) throw new InvalidOperationException("세션 커서 장치 중복 연결");
        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes)) throw new ArgumentException("세션 커서 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("세션 커서 실제 프로세스 미연결");

        // 커서가 보관한 토큰은 Form SID가 아니라 현재 Kernel 등록 번호다.
        SquidProcess CurrentCursorProcess(uint token)
        {
            RequireWorldEffectLifetime();
            var process = Kernel.Get(token) as SquidProcess;
            if (!processes.IsRegistered(token, process)) throw new InvalidOperationException("현재 커서 프로세스 Host 불일치");
            return process!;
        }
        // 수명과 배치는 같은 커널 토큰의 실제 가상 통지에 전달한다.
        void NotifyCursorProcess(uint token, uint ev, uint info, uint value) => CurrentCursorProcess(token).Notify(ev, info, value);

        CursorDropState drop = Gameplay.Cursor;
        CursorLifecycleState life = Gameplay.CursorGlobals.Lifecycle;
        CursorPlacementState placing = Gameplay.CursorGlobals.Placement;
        CursorPlacementHooks place = placement?.Copy() ?? new();
        place.Describe ??= (ref string _, float _, float _, uint _, uint _) => Missing<uint>("커서 설명 실제 장치 미연결(R6)");
        place.Walk ??= (_, _) => throw new InvalidOperationException("커서 칸 순회 실제 장치 미연결(R6)");
        place.Image ??= (uint _, int _) => Missing<CursorCostImage>("커서 그림 실제 장치 미연결(R6)");
        place.GumpAt ??= (int _, int _) => Missing<uint>("커서 Gump 조회 실제 장치 미연결(R6)");
        place.Accept ??= (uint _, uint _, uint _, uint _, uint _) => Missing<uint>("커서 Gump 수신 실제 장치 미연결(R6)");
        place.Parent ??= (uint _) => Missing<uint>("커서 Gump 부모 실제 장치 미연결(R6)");
        place.MayPlace ??= (_) => Missing<uint>("커서 배치 판정 실제 장치 미연결(R6)");
        place.Source ??= preview => RawContainedLink.CommonContainedParent(Pool, preview);
        // 현재 Session의 같은 기준점 그래프를 원문의 NULL/비NULL 지역 토큰으로 변환한다.
        place.Region ??= sid =>
        {
            RequireWorldEffectLifetime();
            uint graph = (_motionAnchor ?? throw new InvalidOperationException("커서 연결 지역의 실제 기준점 미설치")).GraphFor(unchecked((uint)sid));
            return graph == 254 ? 0 : unchecked((int)(graph + 1));
        };
        place.ProcessEvent ??= NotifyCursorProcess;
        place.Project ??= (float _, float _) => Missing<ScreenPoint>("커서 화면 투영 실제 장치 미연결(DI-4)");
        place.Invalidate ??= (_, _) => throw new InvalidOperationException("커서 화면 dirty 실제 장치 미연결(R6)");
        // 복사 없이 실제 0단계 표면 해시를 빌려 매 판정에서 현재 WORD를 읽는다.
        var surfaceMap = (_terrainHash ?? throw new InvalidOperationException("커서의 실제 표면 해시 미설치")).BorrowEntries(0);
        var placementBody = new RawCursorPlacement(Pool, types, surfaceMap, drop, life, placing, place);

        CursorLifecycleHooks live = effects?.Copy() ?? new();
        live.Highlight ??= _ => throw new InvalidOperationException("커서 강조 실제 장치 미연결(R6)");
        live.SelectCursor ??= _ => throw new InvalidOperationException("커서 종류 선택 실제 장치 미연결(R6)");
        live.PrepareCursor ??= () => placementBody.Prepare();
        live.ClosePopups ??= () => throw new InvalidOperationException("커서 팝업 정리 실제 장치 미연결(R6)");
        // 실제 월드 장치를 도달 시 빌리며 사용자가 직접 공급한 장치는 교체하지 않는다.
        live.CreatePreviews ??= () =>
        {
            RequireWorldEffectLifetime();
            var hooks = new CursorPreviewHooks();
            RawCursorPreviews.BindPlacement(hooks, Pool, placementBody, place);
            var factory = _fortFactory ?? throw new InvalidOperationException("커서 미리보기 실제 공장 미설치");
            var building = _fortBuilding ?? throw new InvalidOperationException("커서 미리보기 실제 건물 미설치");
            var connector = _surfaceStorage is { } storage ? storage.ConnectionsExecutor() : IslandConnections;
            RawCursorPreviews.BindWorld(hooks, Pool, factory, Reward, connector, WorldFrames, BridgeState, building.NotifySurface);
            var owner = RawBridgeConnect.MakeOwnerDispatch(Pool, BridgeState, (sid, player) =>
                (_playerOwner ?? throw new InvalidOperationException("커서 미리보기 실제 소유자 미설치")).Set(sid, player));
            hooks.SetOwner = owner;
            new RawCursorPreviews(Pool, types, drop, life, BridgeState, hooks).Create();
        };
        live.QueryCursor ??= () => placementBody.Query();
        live.Source ??= preview => RawContainedLink.CommonContainedParent(Pool, preview);
        // 현재 VT로 공통 Form과 월드 객체를 구분해 원래 가상 분리·복귀를 선택한다.
        bool CommonCursorForm(int sid)
        {
            uint table = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)); var forms = new RawSquidForms(Pool);
            // 원문의 네 Form 생성자만 같은 공통 가상 몸체를 공유한다.
            foreach (uint type in new uint[] { 1, 2, 3, 6 }) if (table == forms.Vtable(type)) return true;
            return false;
        }
        var notice = new RawContentParentNotice(Pool, NotifyProductionParentContent);
        live.SourceNotice ??= (parent, form, reason) => { RequireWorldEffectLifetime(); notice.Notice(parent, form, reason); };
        live.Detach ??= (sid, flags) =>
        {
            RequireWorldEffectLifetime();
            if (CommonCursorForm(sid)) (_fortFactory ?? throw new InvalidOperationException("커서 Form 공장 미연결")).UnpopForm(sid);
            else UnpopWorldObject(sid, flags);
        };
        live.Unpop ??= (sid, flags) =>
        {
            RequireWorldEffectLifetime();
            if (CommonCursorForm(sid)) { (_fortFactory ?? throw new InvalidOperationException("커서 Form 공장 미연결")).PopForm(sid, flags); return; }
            ReadOnlySpan<byte> raw = Pool.Slot(sid);
            float x = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[14..]));
            float y = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[18..]));
            PopWorldObject(sid, x, y, flags);
        };
        live.Destroy ??= (sid, flags) => DestroyWorldObject(sid, flags);
        live.RemoveProcess ??= (token, flags) => processes.Kill(CurrentCursorProcess(token), flags);
        live.CreateMana ??= (parent, form) => ShowCursorMana(parent, form).Token();
        live.CreateRange ??= (parent, form) =>
        {
            RequireWorldEffectLifetime();
            if (form > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(form), "커서 사정거리 Form WORD 오류");
            RawCursorRange logic = _worldCursorRange ?? throw new InvalidOperationException("실제 커서 사정거리 미설치");
            return RawCursorRange.CreateCursorRangeProcess(processes, logic, parent, unchecked((int)form))?.Token() ?? 0;
        };
        live.ProcessEvent ??= NotifyCursorProcess;
        live.DefaultArgument ??= type => Missing<uint>("커서 기본 인자 실제 장치 미연결(R6)");
        live.TypeNumber ??= type => Missing<uint>("커서 TYPE 번호 실제 장치 미연결(R6)");
        live.HasRange ??= type => RawCursorLifecycle.HasCursorRange(types, type);
        live.Translate ??= value => value;
        live.Measure ??= (string _, ReadOnlyMemory<uint> _) => Missing<(int Width, int Height)>("커서 글자 측정 실제 장치 미연결(R6)");
        live.CostImage ??= (uint _, uint _) => Missing<CursorCostImage>("커서 비용 그림 실제 장치 미연결(R6)");
        live.Mouse ??= () => (Gameplay.Cursor.ScreenX, Gameplay.Cursor.ScreenY);
        RawCursorPosition? positionBody = null;
        // 수명 생성 뒤 완성되는 같은 위치 본체를 Take 꼬리에서 호출한다.
        live.UpdatePosition ??= (x, y) => { RequireWorldEffectLifetime(); (positionBody ?? throw new InvalidOperationException("커서 위치 본체 미연결")).Update(x, y); };
        live.Sound ??= _ => throw new InvalidOperationException("커서 효과음 실제 장치 미연결(R6)");
        // 원본은 같은 보상 장치로 부호 있는 delta를 더해 SP와 AI 지갑을 함께 갱신한다.
        live.AddLocalSp ??= value => { RequireWorldEffectLifetime(); Reward.AddSp(MissionPlayer.BattleOwner, value); };
        live.Assertion ??= (expression, file, line) => throw new InvalidOperationException($"커서 원본 진단: {expression} {file}:{line}");
        _cursorPlacement = placementBody;
        _cursorPreviewTypes = types;
        _cursorSelect = live.SelectCursor;
        _cursorLifecycle = new RawCursorLifecycle(Pool, types, drop, life, live);
        var positionHooks = new CursorPositionHooks { Activate = _cursorLifecycle.Activate, CreatePreviews = live.CreatePreviews, SelectCursor = live.SelectCursor };
        positionBody = new RawCursorPosition(drop, placing, Gameplay.CursorGlobals.SnapToGrid, Gameplay.Camera.Snapshot, positionHooks, Pool.Edition);
        _cursorPosition = positionBody;
        // 회전도 실제 수명·미리보기·음향과 현재 총/사정거리 전역을 사용한다.
        _cursorActions = new RawCursorActions(types, drop, life,
            () => { RequireWorldEffectLifetime(); return (_worldCursorRangeGlobals ?? throw new InvalidOperationException("커서 동작 사정거리 전역 미설치")).Targeting.WindArcherType; },
            () => { RequireWorldEffectLifetime(); return (_worldCursorRangeGlobals ?? throw new InvalidOperationException("커서 동작 사정거리 전역 미설치")).ProcessType; },
            new CursorActionHooks
            {
                Activate = _cursorLifecycle.Activate, SelectCursor = live.SelectCursor, CreatePreviews = live.CreatePreviews, Sound = live.Sound,
                RemoveRange = (parent, type) => { RequireWorldEffectLifetime(); var lookup = new RawContainedLookup(Pool, DestroyWorldObject); _ = lookup.Find(parent, type, 0, true); },
                CreateRange = live.CreateRange,
            });
        // 같은 실제 배치·수명·월드와 현재 GUI 경계를 내려놓기에 연결한다.
        CursorDropHooks dropping = dropEffects?.Copy() ?? new();
        dropping.QueryCursor ??= placementBody.Query; dropping.PrepareCursor ??= placementBody.Prepare; dropping.Highlight ??= live.Highlight;
        dropping.PlayDrop ??= () => live.Sound!("droppiece.wav"); dropping.PreviewSource ??= sid => unchecked((uint)live.Source!(sid));
        dropping.Destroy ??= live.Destroy; dropping.Pop ??= (sid, x, y, flags) => { RequireWorldEffectLifetime(); PopWorldObject(sid, x, y, flags); };
        dropping.Record ??= (_, _, _, _, _, _) => throw new InvalidOperationException("커서 건설 기록기 실제 장치 미연결(R6)");

        dropping.AddLocalSp ??= live.AddLocalSp; dropping.ShowSp ??= (_, _, _, _) => throw new InvalidOperationException("커서 비용 표시 실제 장치 미연결(R6)");
        dropping.BattleRefresh ??= () => throw new InvalidOperationException("커서 재접속 상태 저장 실제 장치 미연결(R6)");
        dropping.InvalidGui ??= _cursorLifecycle.Cancel;
        dropping.GuiFlags ??= _ => throw new InvalidOperationException("커서 GUI 직접 허용 조회 미연결(R6)");
        dropping.GuiParent ??= place.Parent;
        dropping.Detach ??= live.Detach;
        dropping.Attach ??= (sid, parent, flags) => { RequireWorldEffectLifetime(); if (parent == 0 || parent >= Pool.Capacity || parent > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(parent)); AttachSquidMutation(sid, (int)parent, flags); };
        dropping.GuiReceive ??= (_, _) => throw new InvalidOperationException("커서 GUI 직접 수신 미연결(R6)");
        // 반환 본체는 첫 사용에서 실제 내용물 생성기를 빌리고 매 호출마다 같은 현재 커서 타입을 읽는다.
        var returnState = new CursorReturnPieceState(); RawCursorReturnPiece? returnBody = null; RegularProcess? pendingReturn = null;
        CursorReturnPieceHooks returning = returnEffects?.Copy() ?? new();
        returning.ProductTimers ??= () => throw new InvalidOperationException("커서 조각 유지 실제 설정 미연결(R6)");
        returning.FortMode ??= () => { RequireWorldEffectLifetime(); return OwnerMode.Fort ? 1u : 0u; };
        returning.UnitRate ??= () => { RequireWorldEffectLifetime(); return BattleOptions[2]; };
        returning.AllocateTimer ??= size =>
        {
            RequireWorldEffectLifetime(); if (size != 0x28 || pendingReturn is not null) throw new InvalidOperationException("커서 반환 정기 크기 또는 중복 예약 오류");
            try { pendingReturn = new RegularProcess(0, 0); return true; } catch (OutOfMemoryException) { return false; }
        };
        returning.CreateTimer ??= (sid, ev, payload) =>
        {
            RequireWorldEffectLifetime(); RegularProcess pending = pendingReturn ?? throw new InvalidOperationException("커서 반환 정기 예약 누락"); pendingReturn = null;
            pending.InitializeReserved(ev, payload); RegularProcess attached = processes.AttachRegular(pending, sid, false) ?? throw new InvalidOperationException("커서 반환 정기 실제 부착 실패");
            attached.ResetTask(ev, PlayerProcessClock.Now);
        };
        // 커서에 들고 있던 조각을 되돌려 놓는다.
        void ReturnPiece(uint flags, uint source, uint quality)
        {
            RequireWorldEffectLifetime(); returnState.Type = drop.Type; returnState.BridgeType = BridgeState.BridgeType;
            (returnBody ??= new RawCursorReturnPiece(WorldContentCreate, returnState, Game, returning)).Return(flags, source, quality);
        }
        _cursorReturnPiece = ReturnPiece; dropping.ReturnPiece ??= ReturnPiece;
        // 로컬 예측은 현재 실제 공간·TYPE·Canon 역할을 빌리고 선택된 경계에서만 생성한다.
        RawConstructionLocal? localBody = null; ConstructionLocalState? localState = null;
        // 로컬 플레이어의 예측 건설을 요청 위치에 배치한다.
        void PlaceLocal(ConstructionLocalRequest request)
        {
            RequireWorldEffectLifetime();
            var owner = _worldConstructionFailureOwner ?? throw new InvalidOperationException("커서 로컬 건설의 실제 공간 owner 미연결");
            ConstructionFailureWorld world = owner.FailureWorld();
            var storage = _surfaceStorage ?? throw new InvalidOperationException("커서 로컬 건설의 실제 지형 저장소 미연결");
            if (localBody is null)
            {
                var factory = _fortFactory ?? throw new InvalidOperationException("커서 로컬 건설의 실제 공장 미연결");
                localState = new ConstructionLocalState { DecoderDiagnostics = world.Diagnostics };
                localBody = new RawConstructionLocal(Pool, types, world.Frames, storage.Spots, localState, new ConstructionLocalHooks
                {
                    PreviewSource = sid => unchecked((uint)live.Source!(sid)), DestroyPreview = (sid, flags) => live.Destroy!(sid, flags),
                    ReturnPiece = ReturnPiece, Create = (type, flags) => factory.Create(type, (SidAllocation)flags),
                    Place = placeRequest => WorldConstructionPlace.Place(placeRequest), MoveBuilder = (owner, target, low, high) => { _ = WorldConstructionBuilder.Move(owner, target, low, high); },
                    Send = (destination, message) => (constructionSend ?? throw new InvalidOperationException("커서 로컬 건설의 실제 서버 송신 미연결(R11)"))(destination, WriteWorldConstructionRequest(message)),
                });
            }
            localState!.LocalPlayer = drop.LocalPlayer; world.PatternTypes.Span.CopyTo(localState.PatternTypes); localBody.Place(request);
        }
        _cursorPlaceLocal = PlaceLocal; dropping.PlaceLocal ??= PlaceLocal;
        dropping.ActivatePreview ??= _cursorLifecycle.Activate; dropping.SelectCursor ??= live.SelectCursor;
        dropping.Refresh ??= (sid, force, move) => { RequireWorldEffectLifetime(); _ = SelectViaActiveSelection(sid, force, move); };
        dropping.CloseGump ??= NotifyCursorProcess;
        _cursorDrop = new RawCursorDrop(Pool, types, drop, dropping);
    }

    /// <summary>원문 커서 Prepare 위치에서 현재 Session의 로컬 owner·전투·미션 관문을 복사한다.</summary>
    private void PrepareCursorWorldState()
    {
        RequireWorldEffectLifetime(); CursorDropState state = Gameplay.Cursor;
        state.LocalPlayer = MissionPlayer.BattleOwner; state.Battle = OwnerMode.Battle ? 1u : 0u; state.Blocked = WorldGlobals.MissionPost ? 1u : 0u;
    }

    /// <summary>현재 Session의 실제 월드에서 로컬 건설을 예측하고 서버에 요청한다.</summary>
    public void PlaceCursorLocal(ConstructionLocalRequest request) { PrepareCursorWorldState(); (_cursorPlaceLocal ?? throw new InvalidOperationException("세션 커서 로컬 건설 미연결"))(request); }

    /// <summary>현재 Session의 실제 커서 선택 타입을 사용해 생산 조각을 부모에 반환한다.</summary>
    public void ReturnCursorPiece(uint flags, uint source, uint quality) { PrepareCursorWorldState(); (_cursorReturnPiece ?? throw new InvalidOperationException("세션 커서 조각 반환 미연결"))(flags, source, quality); }

    /// <summary>현재 Session의 실제 커서를 원문 월드·GUI 경계에 내려놓는다.</summary>
    public void DropCursor() { PrepareCursorWorldState(); (_cursorDrop ?? throw new InvalidOperationException("세션 커서 내려놓기 미연결")).Drop(); }

    /// <summary>현재 Session의 실제 중첩 커서 잠금을 실행한다.</summary>
    public void LockCursor(uint skipCursor) { PrepareCursorWorldState(); (_cursorActions ?? throw new InvalidOperationException("세션 커서 동작 미연결")).Lock(skipCursor); }
    /// <summary>현재 Session의 실제 중첩 커서 잠금을 해제한다.</summary>
    public void UnlockCursor() { PrepareCursorWorldState(); (_cursorActions ?? throw new InvalidOperationException("세션 커서 동작 미연결")).Unlock(); }
    /// <summary>현재 Session의 실제 커서 방향과 미리보기를 회전한다.</summary>
    public void RotateCursor(int step) { PrepareCursorWorldState(); (_cursorActions ?? throw new InvalidOperationException("세션 커서 동작 미연결")).Rotate(step); }

    /// <summary>잠금 해제된 커서의 오른쪽 버튼과 좌우 키 회전을 원문 입력 순서로 처리한다.</summary>
    /// <param name="input">수신한 실제 입력 사건이다.</param>
    /// <returns>회전 사건을 소비했으면 참이다.</returns>
    public bool TryRotateCursor(InputEvent input)
    {
        if (_cursorActions is null || Gameplay.Cursor.LockDepth != 0 || (input.Code & InputCode.Release) != 0) return false;
        uint code = input.Code & 0x03ffffffu;
        int step = code switch
        {
            InputCode.RightButton => Gameplay.CursorGlobals.RotationMode.Value != 0 ? -2 : 2,
            0x250000 => -2,
            0x270000 => 2,
            _ => 0,
        };
        if (step == 0) return false;
        RotateCursor(step); return true;
    }

    /// <summary>활성 커서의 좌클릭 누름을 실제 내려놓기에 전달한다.</summary>
    /// <param name="input">공통 GUI를 거친 현재 입력 사건이다.</param>
    /// <returns>활성 커서의 좌클릭 누름을 소비했으면 참이다.</returns>
    public bool TryDropCursor(InputEvent input)
    {
        if (_cursorDrop is null || Gameplay.Cursor.LockDepth != 0 || (input.Code & InputCode.Release) != 0 || (input.Code & 0x03ffffffu) != InputCode.LeftButton) return false;
        DropCursor(); return true;
    }

    /// <summary>현재 포인터로 실제 위치를 갱신하고 정지한 경우에도 배치 상태를 재조회한다.</summary>
    public void MoveCursor(int x, int y)
    {
        PrepareCursorWorldState();
        RawCursorPosition position = _cursorPosition ?? throw new InvalidOperationException("세션 커서 위치 미연결");
        float oldX = Gameplay.Cursor.X, oldY = Gameplay.Cursor.Y;
        position.Update(x, y);
        if (Gameplay.Cursor.X == oldX && Gameplay.Cursor.Y == oldY) _ = RefreshCursorPlacement();
    }

    /// <summary>실제 미리보기 SID를 현재 커서에 취득한다. 입력 경로의 Take 호출자다.</summary>
    /// <param name="preview">취득할 미리보기 SID.</param>
    /// <param name="flags">취득 플래그.</param>
    public void TakeCursor(int preview, uint flags) { PrepareCursorWorldState(); CursorLifecycle.Take(preview, flags); }

    /// <summary>현재 월드 객체를 분리하고 실제 내용물 Form을 같은 커서로 취득한다.</summary>
    public void TakeWorldObjectCursor(uint source, uint flags)
    {
        RequireWorldEffectLifetime(); _ = CursorLifecycle;
        CursorObjectPickup.Pickup(Pool, source, flags, new CursorObjectPickupHooks
        {
            Unpop = (sid, requested) => UnpopWorldObject(sid, requested),
            Create = (parent, type, argument, formFlags, attach, quality) => checked((ushort)WorldContentCreate.Create(parent, type, argument, formFlags, attach, quality)),
            Take = (form, requested) => TakeCursor(form, requested),
        });
    }

    /// <summary>상태·내용물 정리 전용 취소이며 일반 입력 준비를 다시 실행하지 않는다.</summary>
    public void CancelCursorForState() { RequireWorldEffectLifetime(); CursorLifecycle.Cancel(); }

    /// <summary>잡은 커서를 실제 놓는다. 입력 경로의 Cancel 호출자다.</summary>
    public void CancelCursor() { PrepareCursorWorldState(); CursorLifecycle.Cancel(); }

    /// <summary>현재 커서 위치의 배치 허용을 다시 조회한다. 입력 경로의 Query 호출자다.</summary>
    public void QueryCursor() { PrepareCursorWorldState(); CursorPlacement.Query(); }

    /// <summary>현재 커서 위치의 dirty 준비를 실행한다. 입력 경로의 Prepare 호출자다.</summary>
    public void PrepareCursor() { PrepareCursorWorldState(); CursorPlacement.Prepare(); }

    /// <summary>입력 프레임마다 활성 커서의 에너지·공간·경고를 재조회한다. 빈/잠금 커서는 건드리지 않는다.</summary>
    public bool RefreshCursorPlacement()
    {
        if (_cursorPlacement is null || Gameplay.Cursor.Preview == 0 || Gameplay.Cursor.LockDepth != 0) return false;
        PrepareCursorWorldState(); _cursorPlacement.Prepare(); _cursorPlacement.Query(); _cursorPlacement.Prepare();
        (_cursorSelect ?? throw new InvalidOperationException("현재 커서 선택 장치 미연결"))(Gameplay.Cursor.LegalGump != 0 ? 3u : 2u);
        return true;
    }

    /// <summary>잡은 커서가 있으면 놓고 참을 돌려준다. 없으면 거짓이다.</summary>
    public bool TryCancelCursor()
    {
        if (Gameplay.Cursor.LockDepth != 0 || Gameplay.Cursor.Preview == 0) return false;
        CancelCursor();
        return true;
    }
}
