using System.Runtime.Versioning;
using Netstorm.Client.Display;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 제품호스트의 실제 자산/팔레트/소리와 같은 세션 연소를 조립한다.
namespace Netstorm.Client.Host;

/// <summary>원본 연소의 외부 장치만 소유한다. Host/Form/Kernel은 같은 HostSession이 소유한다.</summary>
public sealed class HostMissionBurning : IDisposable
{
    /// <summary>같은 실제 부모체인과 장기HP/난수 owner다.</summary>
    private readonly HostSession _session;
    /// <summary>효과가 공유하는 실제 화면과 현재 클립이다.</summary>
    private readonly Screen _screen;
    /// <summary>파생보다 오래 살아야 하는 실제 색수/인접메모리 소유자다.</summary>
    private readonly ParticlePaletteMemory _memory;
    /// <summary>공유색수와 실제snapshot을 다른 소비자가 복제하지 않게 보관한다.</summary>
    private readonly BurningDrawPalette _palette = new();
    /// <summary>다음 첫색 생성이 병합할 실제 색띠다.</summary>
    private readonly List<ParticleGradient> _gradients = [];
    /// <summary>현재 프레임 게이트가 읽는 호스트 프레임 번호다.</summary>
    private uint _frame;
    /// <summary>R5의 실제 카메라/월드viewport를 연결했는지 구별한다.</summary>
    private bool _viewBound;
    /// <summary>자원 반납 뒤 현재장치 재사용을 막는다.</summary>
    private bool _disposed;

    /// <summary>같은 현재 시각/카메라/바람 입력이다. 아직 없는 월드뷰는0사각형 성공으로 가장하지 않는다.</summary>
    public BurningFrameState FrameState { get; } = new();
    /// <summary>전체Renderer가 받을 때까지 원문순서로 보존할 실제 변경영역이다.</summary>
    public DirtyRegions Dirty { get; }
    /// <summary>같은 실제SHP/현재raw 캡처를 원본대조와 후속 소비자에 빌린다.</summary>
    public RawShapeToBuffer Capture { get; }
    /// <summary>같은 실제 캡처·dirty 큐와 공통 표시 목록을 공유하는 건설 장치다.</summary>
    public HostMissionConstruction Construction => _construction ?? throw new InvalidOperationException("실제 건설 모듈 준비 전 접근");
    /// <summary>원문 Building 위치에서 생성하는 같은 실제 건설 자식이다.</summary>
    private HostMissionConstruction? _construction;
    /// <summary>일반 전투가 같은 실제 자산/음향을 나중에 인계할 생성 장치다. 호출 또는 반납 뒤 비운다.</summary>
    private Func<HostMissionConstruction>? _constructionFactory;
    /// <summary>같은 건설 진행을 요구하는 시설 업그레이드의 실제 후속 연결이다.</summary>
    private Action? _constructionTail;
    /// <summary>실제 건설 자식의 생성 완료 여부이며 연결 성공/NativeLoaded를 뜻하지 않는다.</summary>
    public bool ConstructionPrepared => _construction is not null;
    /// <summary>같은 현재 캡처/dirty/표면을 사용하는 실제 파편 장치다.</summary>
    public HostMissionShrapnel Shrapnel { get; }
    /// <summary>같은 파편 시각/카메라와 캡처/dirty/표면을 쓰는 실제 Dissolve 장치다.</summary>
    public HostMissionDissolve Dissolve { get; }
    /// <summary>같은 현재 시각/카메라·dirty/표면을 공유하는 실제 빔 장치다.</summary>
    public HostMissionLightning Lightning { get; }
    /// <summary>같은 현재 시각·카메라·화면과 빔 색을 쓰는 불꽃 및 Streak다.</summary>
    public HostMissionFieryTail FieryTail { get; }

    /// <summary>같은 시계·카메라와 실제 화면·색을 쓰는 EvilRay다.</summary>
    public HostMissionEvilRay EvilRay { get; }

    /// <summary>같은 실제 타입/프레임·COL·SHP·소리장치를 세션의 단일연소 owner에 연결한다.</summary>
    /// <param name="deferConstruction">일반 전투이면 건설 진행과 의존 장치를 실제 Source Building 단계까지 지연한다. 기존 미션/Editor는 생성 시 연결한다.</param>
    public HostMissionBurning(HostSession session, HostStartupScene startup, Screen screen,
        IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions,
        IReadOnlyList<SquidDisplayShape> shapes, byte[] shp, HostMissionAudio audio, OwnerColorTableState ownerTables, bool deferConstruction = false)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(startup); ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(definitions); ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(shp); ArgumentNullException.ThrowIfNull(audio); ArgumentNullException.ThrowIfNull(ownerTables);
        _memory = new(); _session = session; _screen = screen; Dirty = new(screen.Width, screen.Height);
        var factory = new RawFactoryDraw(session.Pool, session.WorldFrames);
        var bridge = new RawBridgeDraw(session.Pool, () => session.Gameplay.BridgeLifeNumbers.Value);
        var database = new Netstorm.Client.Display.ShapeDatabase(shp);
        // 연소도 화면 표시와 같은 실제 가상 프레임 조회를 사용한다.
        var virtualFrames = new SpriteVirtualFrames(session.Pool, definitions, session.WorldFrames);
        // 정상 생성자의 TYPE/VT 쌍만 새 가상 캡처에 허용하며 손상된 타입 치환은 거부한다.
        bool MatchesCaptureConstructor(ReadOnlySpan<byte> raw) => raw[10] < types.Count
            && OriginalConstructors.Recipe(types[raw[10]].ConstructorAddress)?.Vtable == System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(raw);
        var captureState = new ShapeToBufferState
        {
            AddTypeHotspot = true, CurrentOwnerTypeMaps = () => ownerTables.Tokens,
            OwnerColors = (type, owner) =>
            {
                int color = session.BridgeState.OwnerColors[checked((int)owner)];
                if (color < 0 || color > 8) throw new ArgumentOutOfRangeException(nameof(owner), "연소 현재 소유자 색 범위");
                return ownerTables.Color(type, (uint)color);
            },
            MainFrame = sid =>
            {
                ReadOnlySpan<byte> raw = session.Pool.Slot(sid);
                if (System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(raw) == RawBridgeDraw.Vtable) return bridge.MainFrame(sid);
                if (factory.Handles(sid)) return factory.MainFrame(sid);
                if (!RawPlainUnitCapture.Matches(raw) && !RawPlainBuildingCapture.Matches(raw))
                {
                    if (!MatchesCaptureConstructor(raw)) throw new InvalidOperationException("연소 다른 파생의 실제 주그림 TYPE/VT 불일치");
                    // 빈 추가 그림은 독립 검증된 plain 지원표만 허용하고 다른 TYPE로 일반화하지 않는다.
                    uint additionalAddress = SpriteVtableLookup.Read(session.Pool, sid).Additional;
                    if (additionalAddress == 0x0041c100) throw new InvalidOperationException("연소 다른 파생의 실제 주그림 미연결");
                    // 다이스의 기본 캡처는 비어 있고 확인된 추가 그림만 그리는 원문 경로다.
                    if (additionalAddress == 0x004484b0) return -1;
                    return virtualFrames.Read(sid);
                }
                return definitions[raw[10] - 70].SpecialFrames.BaseFrame;
            },
            Additional = (sid, image, x, y) =>
            {
                if (System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(sid)) == RawBridgeDraw.Vtable)
                {
                    bridge.Additional(sid, x, y); return;
                }
                if (factory.Handles(sid))
                {
                    factory.Additional(sid, x, y, (px, py, type, frame) =>
                        VfxDraw.DrawShape(image.Pixels, image.Width, image.Height, database, checked((int)type) - 70, frame,
                            px, py, new(0, 0, image.Width - 1, image.Height - 1)));
                    return;
                }
                ReadOnlySpan<byte> raw = session.Pool.Slot(sid);
                if (!RawPlainUnitCapture.Matches(raw) && !RawPlainBuildingCapture.Matches(raw))
                {
                    if (!MatchesCaptureConstructor(raw)) throw new InvalidOperationException("연소 다른 파생의 실제 추가그림 TYPE/VT 불일치");
                    // 확인된 +a4의 동일 본체를 캡처 버퍼에 그리며 미복원·추상 경계를 일반 그림으로 대신하지 않는다.
                    var additional = new SpriteVirtualAdditional(session.Pool, session.WorldFrames, request =>
                    {
                        if (request.Mode != SpriteShapeMode.Plain) throw new InvalidOperationException("연소 파생 캡처의 추상 색상 미연결");
                        VfxDraw.DrawShape(image.Pixels, image.Width, image.Height, database, checked((int)request.Type) - 70,
                            checked((int)request.Frame), request.Position.X, request.Position.Y, new(0, 0, image.Width - 1, image.Height - 1));
                    }, types: types, definitions: definitions, localOwner: () => unchecked((uint)session.MissionPlayer.BattleOwner), shapes: shapes);
                    additional.Draw(sid, new(x, y));
                }
                // 원문이 명시한 유닛/건물의+a4=41c100은 인자를 읽지 않는 빈ret8이다.
            },
        };
        Capture = new(session.Pool, types, shapes, database, captureState);
        BurningFrameHooks frame = BurningFrameCapture.Make(Capture, session.Pool, new() { StopSound = audio.StopEffect });
        Func<int, ConstructionVisualImage> actualCapture = frame.Capture!;
        frame.Capture = sid =>
        {
            if (!_viewBound) throw new InvalidOperationException("연소 실제 카메라/월드viewport 미연결(R5)");
            return actualCapture(sid);
        };
        var hooks = new BurningSystemHooks
        {
            Visual = new()
            {
                // 실제 입자배열/공유색표 소유자가 저장소를 확보한다. 원문 요청 종류도 검증한다.
                Reserve = bytes => bytes is 3600 or 8 ? true : throw new InvalidOperationException("연소 실제 확보량 오류"),
                CreatePalette = static () => 4,
                Gradient = (from, to, count, width) =>
                {
                    var logical = new uint[256];
                    // 원본 게임COL RGBX의 실제 번호 순서를 유지한다.
                    for (int index = 0; index < logical.Length; index++)
                    {
                        PaletteColor color = startup.Palette.Color((byte)index);
                        logical[index] = color.Red | ((uint)color.Green << 8) | ((uint)color.Blue << 16);
                    }
                    _gradients.Add(ParticleGradients.Build(logical, from, to, checked((int)count), width));
                },
                BuildPalette = token =>
                {
                    if (token != 4 || _gradients.Count != 1) throw new InvalidOperationException("연소 첫색표 토큰/색띠 오류");
                    _memory.Assign(ParticleGradients.Merge(_gradients.ToArray())); _palette.Count = _memory.Count;
                    _palette.Readable = _memory.Snapshot(); _gradients.Clear();
                },
            },
            Frame = frame, Invalidate = rect => Dirty.Add(new(rect.Left, rect.Top, rect.Right, rect.Bottom)),
            Clip = () =>
            {
                if (!_viewBound) throw new InvalidOperationException("연소 실제 출력clip 미연결(R5)");
                ScreenRect clip = screen.Clip; return new(clip.Left, clip.Top, clip.Right, clip.Bottom);
            },
            Pixel = (x, y, color) =>
            {
                if ((uint)x >= (uint)screen.Pitch || (uint)y >= (uint)screen.Height) throw new ArgumentOutOfRangeException(nameof(x), "연소 실제 표면 좌표 범위");
                byte[] pixels = screen.Lock(); try { pixels[y * screen.Pitch + x] = color; } finally { screen.Unlock(); }
            },
            Release = static _ => { }, // 실제관리배열/등록/Kernel이 소유버퍼와객체를 반납한다.
        };
        session.BuildBurningWorldDevices(FrameState, _palette, () => _frame, hooks, audio.BulfHurt);
        _constructionFactory = () => new(session, startup, screen, Capture, Dirty, () => _viewBound, audio, definitions);
        if (!deferConstruction) PrepareConstruction();
        session.BuildFlareWorldDevices(audio.PlayEffectAt);
        // 시설 업그레이드는 실제 건설 진행이 존재하는 위치까지 함께 지연한다.
        Action upgrade = () => session.BuildFactoryUpgradeWorldDevices(audio.FactoryUpgradeHooks((kind, text) => ErrorLog.Note($"미션 업그레이드 종류{kind}: {text}")));
        if (!deferConstruction) upgrade();
        Shrapnel = new(session, screen, Capture, Dirty, () => _viewBound, audio, deferConstruction);
        if (deferConstruction) _constructionTail = () => { upgrade(); Shrapnel.PrepareConstructionEffects(); };
        // 원본 RawCampaignParticles처럼 분해18도 파편과 같은 현재 시각/카메라/캡처/표면을 빌린다.
        Dissolve = new(session, screen, Capture, Dirty, () => _viewBound, Shrapnel.FrameState);
        Lightning = new(session, startup, screen, Dirty, () => _viewBound, audio);
        FieryTail = new(session, startup, Dirty, Lightning);
        EvilRay = new(session, startup, screen, Dirty, () => _viewBound, audio, definitions, FieryTail.FrameState);
    }
    /// <summary>같은 실제 건설/진행 모듈을 한 번 생성한다. 일반 전투는 Source 준비의 Building 위치에서 호출한다.</summary>
    public void PrepareConstruction()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_construction is not null) throw new InvalidOperationException("실제 건설 모듈 중복 준비");
        var create = _constructionFactory ?? throw new InvalidOperationException("실제 건설 모듈 생성 장치 누락 또는 앞선 실패");
        _constructionFactory = null; _construction = create();
        if (_constructionTail is { } finish) { _constructionTail = null; finish(); }
    }
    /// <summary>실제 프레임 준비 위치에서 현재 원문시각/프레임번호를 공급한다. 커널 실행은 수행하지 않는다.</summary>
    public void PrepareFrame(double now, uint frame)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!double.IsFinite(now)) throw new ArgumentOutOfRangeException(nameof(now), "연소 현재 게임시각 오류");
        FrameState.Now = now; Construction.FrameState.Now = now; Shrapnel.FrameState.Now = now; Lightning.FrameState.Now = now; FieryTail.FrameState.Now = now; _frame = frame;
    }
    /// <summary>R5가 실제 카메라/월드viewport를 준비한 뒤 호출한다. 전체화면 크기를 임의 월드뷰로 쓰지 않는다.</summary>
    public void SetView(float cameraX, float cameraY, DisplayRect viewport, bool inset = false)
    {
        AssignView(cameraX, cameraY, viewport, inset);
        // 같은 snapshot의 픽셀/월드/float 사본을 실제497490 본체로 함께 갱신한다.
        RawCameraView.SetPixels(_session.Gameplay.Camera.Snapshot, unchecked((int)cameraX), unchecked((int)cameraY));
    }

    /// <summary>적재 중 캡처는 기존 실제 snapshot을 읽고 viewport만 결합한다. 카메라/시계 값을 새로 쓰지 않는다.</summary>
    public void BindCurrentView(DisplayRect viewport)
    {
        var camera = _session.Gameplay.Camera.Snapshot;
        AssignView(camera.Pixels[0], camera.Pixels[1], viewport, false);
    }

    /// <summary>같은 실제 캡처·연소·건설·파편 장치가 공유하는 view 입력을 갱신한다.</summary>
    private void AssignView(float cameraX, float cameraY, DisplayRect viewport, bool inset)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        FrameState.CameraX = cameraX; FrameState.CameraY = cameraY; FrameState.Viewport = viewport; FrameState.InsetViewport = inset; _viewBound = true;
        Construction.FrameState.CameraX = cameraX; Construction.FrameState.CameraY = cameraY;
        Shrapnel.FrameState.CameraX = cameraX; Shrapnel.FrameState.CameraY = cameraY;
        Lightning.FrameState.CameraX = cameraX; Lightning.FrameState.CameraY = cameraY;
        FieryTail.FrameState.CameraX = cameraX; FieryTail.FrameState.CameraY = cameraY;
    }
    /// <summary>수집한 공통 효과를 현재 dirty 클립에 출력하고 이전 화면 클립을 복원한다.</summary>
    /// <param name="token">같은 공통 등록소의 현재 효과 토큰이다.</param>
    /// <param name="clip">현재 제출 중인 화면 dirty 영역이다.</param>
    public void DrawCollected(uint token, ScreenRect clip)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ScreenRect previous = _screen.Clip;
        _screen.SetClip(clip.Left, clip.Top, clip.Right, clip.Bottom);
        try { FieryTail.RefreshPalettes(); _session.WorldRendering.DrawToken(token); }
        finally { _screen.SetClip(previous.Left, previous.Top, previous.Right, previous.Bottom); }
    }

    /// <summary>카메라를 잠시 옮겨 효과 하나만 화면 왼쪽 위에 그린다. 3D 화면이 효과를 그림 조각으로 떠 갈 때 쓴다.</summary>
    /// <param name="token">효과의 등록 번호다.</param>
    /// <param name="left">화면 왼쪽 끝에 올 월드 픽셀이다.</param>
    /// <param name="top">화면 위쪽 끝에 올 월드 픽셀이다.</param>
    /// <param name="clip">그릴 범위다.</param>
    /// <remarks>2027-01-02 threepj TP-2에서 추가했다.</remarks>
    public void DrawAt(uint token, int left, int top, ScreenRect clip)
    {
        var (x, y, viewport, inset, bound) = (FrameState.CameraX, FrameState.CameraY, FrameState.Viewport, FrameState.InsetViewport, _viewBound);
        AssignView(left, top, new DisplayRect(clip.Left, clip.Top, clip.Right, clip.Bottom), false);
        _session.EffectCamera = (left, top);
        try { DrawCollected(token, clip); }
        finally { AssignView(x, y, viewport, inset); _viewBound = bound; _session.EffectCamera = null; }
    }

    /// <summary>같은 Host의 연소를 먼저 없앤 뒤 외부 실제팔레트 메모리를 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _constructionFactory = null; _constructionTail = null;
        EvilRay.Dispose(); FieryTail.Dispose(); Lightning.Dispose(); Dissolve.Dispose(); Shrapnel.Dispose(); _construction?.Dispose(); _session.ReleaseBurningWorld(); _memory.Dispose(); _disposed = true;
    }
}
