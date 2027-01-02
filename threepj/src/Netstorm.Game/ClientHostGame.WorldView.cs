using System.Diagnostics;
using System.Numerics;
using Microsoft.Xna.Framework.Input;
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Three.Scene;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

// 게임 호스트와 3D 월드 화면을 잇는 부분이다. 2027-01-02 TP-2에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 월드를 2D 그림 대신 3D로 그린다. 메뉴·창·생산 덱은 원래 8비트 화면에 그려 그 위에 덮는다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>
    /// 8비트 화면에서 3D 장면이 비쳐 보일 팔레트 번호다. 252번은 76번과 색이 같아 그림에 쓰이지 않는다.
    /// </summary>
    private const byte WorldKey = SceneFrame.AtlasKey;
    /// <summary>휠 단추로 끌 때 1픽셀에 도는 각도다.</summary>
    private const float OrbitSpeed = 0.006f;
    /// <summary>2D 카메라의 이동량을 그대로 쓰는 카메라 높이다. 더 높으면 그만큼 빨리 움직인다.</summary>
    private const float PanHeight = 30;
    /// <summary>원본의 소유자 색 번호별 선택 표시 색(팔레트 번호)이다.</summary>
    private static readonly byte[] OwnerPaletteColors = [84, 84, 249, 184, 140, 150, 112, 156, 222];

    /// <summary>3D 월드 화면이다.</summary>
    private readonly WorldView3D _worldView = new();
    /// <summary>마지막으로 그린 세션이다. 바뀌면 객체별 기억을 버린다.</summary>
    private HostSession? _worldViewSession;
    /// <summary>현재 월드의 타입 정의다.</summary>
    private IReadOnlyList<RiftTypeDefinition> _worldDefinitions = [];
    /// <summary>이번 갱신에서 3D 장면을 만들었는지다.</summary>
    private bool _worldViewReady;
    /// <summary>앞 프레임의 시각과 마우스 휠, 휠 단추 위치다.</summary>
    private long _worldViewStamp;
    /// <summary>앞 프레임의 마우스 상태다.</summary>
    private MouseState _orbitMouse;
    /// <summary>팔레트를 RGBA로 바꾼 값이다.</summary>
    private readonly uint[] _worldPalette = new uint[256];
    /// <summary>장면 만들기, 내보내기, 화면 간격의 시간 표본(밀리초)이다. NETSTORM_GFX_DIAG=1일 때만 300장마다 표준 오류에 적는다.</summary>
    private readonly List<double> _worldBuildTimes = [], _worldPresentTimes = [], _worldIntervals = [];
    /// <summary>앞 화면을 내보낸 시각이다.</summary>
    private long _worldPresentStamp;
    /// <summary>시간 표본을 모을지다.</summary>
    private readonly bool _worldTiming = Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1";

    /// <summary>지금 화면이 3D 월드인지다. 대전 준비 지도(메타맵)는 원래 2D로 보인다.</summary>
    private bool WorldViewActive => _vulkan is not null && _missionSession is { } session && !session.OwnerMode.Challenge && _worldPrelude is not null;

    /// <summary>출력 장치를 다시 만든 뒤 모델을 다시 올리게 한다.</summary>
    private void ResetWorldView() => _worldView.Reset();

    /// <summary>현재 월드로 3D 장면을 만들고, 8비트 화면은 3D가 비쳐 보이게 비운다. 메뉴는 이 뒤에 그려진다.</summary>
    /// <param name="mission">현재 미션 세션이다.</param>
    private void BuildWorldView(HostSession mission)
    {
        long started = Stopwatch.GetTimestamp();
        if (!ReferenceEquals(_worldViewSession, mission)) { _worldView.Reset(); _worldViewSession = mission; }
        _worldView.Prepare(_vulkan!);
        NativeRenderer.ClearDirty();
        SyncWorldCamera(mission);
        float seconds = _worldViewStamp == 0 ? 0 : (float)Math.Min(0.1, Stopwatch.GetElapsedTime(_worldViewStamp, started).TotalSeconds);
        _worldViewStamp = started;
        ReadOnlySpan<ScreenColor> palette = _driver.Screen.Palette;
        // 셰이더가 읽을 RGBA 256개로 바꾼다
        for (int i = 0; i < 256; i++) _worldPalette[i] = i < palette.Length ? palette[i].Red | (uint)palette[i].Green << 8 | (uint)palette[i].Blue << 16 | 0xff000000u : 0xff000000u;
        var previews = new HashSet<int>();
        bool legal = false;
        if (mission.CursorPreviewState is { } cursor && cursor.Drop.LockDepth == 0 && cursor.Lifecycle.CurrentGump == 0)
        {
            // 커서가 든 조각의 객체 번호를 모은다
            for (int i = 0; i < cursor.Lifecycle.PreviewCount && i < cursor.Lifecycle.Previews.Length; i++) previews.Add((ushort)cursor.Lifecycle.Previews[i]);
            legal = cursor.Placement.PlacementAllowed != 0;
        }
        RawSurfaceStorage storage = _surfaceGlobals.Storage;
        _worldView.Build(new WorldReading(mission, storage.Types, _worldDefinitions, storage.Shapes, mission.MissionPlayer.BattleOwner, _clientClock.Frame.Value.Game, seconds, OwnerRgb(mission), previews, legal), _driver.Screen.Width, _driver.Screen.Height, NativeMapView());
        if (_worldSprites is { } sprites && _worldSpriteState is { } state) _worldView.AddSprites(sprites, state, (uint)mission.Pool.SlotStride, mission.Pool);
        CollectWorldEffects(mission);
        byte[] pixels = _driver.Screen.Lock();
        try { Array.Fill(pixels, WorldKey); }
        finally { _driver.Screen.Unlock(); }
        _worldViewReady = true;
        if (_worldTiming) _worldBuildTimes.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    /// <summary>불길·파편·번개 같은 원본 효과를 하나씩 8비트 화면 구석에 그린 뒤 그림 조각으로 떠 온다.</summary>
    private void CollectWorldEffects(HostSession mission)
    {
        if (_missionBurning is not { } effects) return;
        Netstorm.Client.Display.Screen screen = _driver.Screen;
        RenderProcessSystem rendering = mission.WorldRendering;
        // 등록된 효과를 원본 순서대로 본다
        foreach (uint token in rendering.Slots.ToArray())
        {
            if (token == 0 || rendering.Lookup(token) is not { } fields || fields.Parent <= 0 || fields.Parent >= mission.Pool.Capacity || mission.IsConstructionEffect(token)) continue;
            if (!float.IsFinite(fields.Left + fields.Right + fields.Top + fields.Bottom) || !(fields.Right > fields.Left) || !(fields.Bottom > fields.Top)) continue;
            if (!_worldView.Near((fields.Left + fields.Right) / 2, (fields.Top + fields.Bottom) / 2)) continue;
            int left = (int)MathF.Floor(fields.Left) - 4, top = (int)MathF.Floor(fields.Top) - 4;
            int width = Math.Min(screen.Width, (int)MathF.Ceiling(fields.Right) + 4 - left), height = Math.Min(screen.Height, (int)MathF.Ceiling(fields.Bottom) + 4 - top);
            byte[] buffer = screen.Lock();
            try { for (int y = 0; y < height; y++) buffer.AsSpan(y * screen.Pitch, width).Fill(WorldKey); } // 그릴 자리를 비운다
            finally { screen.Unlock(); }
            effects.DrawAt(token, left, top, new ScreenRect(0, 0, width, height));
            bool beam = mission.IsBeamEffect(token);
            _worldView.AddEffect(mission.Pool.Slot(fields.Parent), left, top, width, height, screen.Pixels, screen.Pitch, WorldKey, beam, beam ? 1.5f : 0);
        }
    }

    /// <summary>화면 점 하나가 3D 화면에서 가리키는 객체다. 원본 선택 규칙의 좌표와 그림 판정을 대신한다.</summary>
    private readonly struct WorldAim
    {
        /// <summary>판정에 쓰는 화면이다.</summary>
        private readonly WorldView3D _view;
        /// <summary>현재 세션과 타입 표다.</summary>
        private readonly HostSession _session;
        /// <summary>타입 표다.</summary>
        private readonly IReadOnlyList<OriginalTypeRecord> _types;
        /// <summary>화면 점과, 모델에 맞은 객체 번호다.</summary>
        private readonly int _x, _y, _sid;

        /// <summary>3D 화면인지다. 거짓이면 원본 그림 판정을 쓴다.</summary>
        public bool Active { get; }

        /// <summary>한 점을 조준한다.</summary>
        /// <param name="game">게임 호스트다.</param>
        /// <param name="session">현재 세션이다.</param>
        /// <param name="types">타입 표다.</param>
        /// <param name="x">가로 점이다.</param>
        /// <param name="y">세로 점이다.</param>
        public WorldAim(ClientHostGame game, HostSession session, IReadOnlyList<OriginalTypeRecord> types, int x, int y)
        {
            (_view, _session, _types, _x, _y) = (game._worldView, session, types, x, y);
            Active = RawCameraView.Pointer is not null;
            _sid = Active ? _view.Pick(x, y) : 0;
        }

        /// <summary>맞은 객체의 발자국 한가운데다. 맞은 것이 없으면 null이다.</summary>
        public (float X, float Y)? Point => _sid == 0 ? null : WorldView3D.PickPoint(_session.Pool.Slot(_sid), _types);

        /// <summary>객체가 이 점에 맞았는지다. 모델에 맞은 것이 없으면 다리 칸만 지면으로 판정한다.</summary>
        /// <param name="sid">볼 객체다.</param>
        public bool Hits(int sid) => _sid != 0 ? sid == _sid : _view.HitsGround(sid, _x, _y, _session, _types);
    }

    /// <summary>손에 든 조각의 경고와 비용 글자를 그린다. 포인터가 메뉴 위면 조각 그림도 메뉴 위에 그린다. 메뉴를 그린 뒤 부른다.</summary>
    private void DrawWorldViewCursor()
    {
        if (_missionSession?.CursorPreviewState is not { } source || source.Drop.LockDepth != 0 || source.Lifecycle.PreviewCount == 0) return;
        if (source.Lifecycle.CurrentGump != 0)
        {
            _nativePreviewEntries.Clear();
            _nativePreviewEntries.AddRange(CursorPreviewRender.Collect(source, 5000));
            return;
        }
        ReadOnlySpan<byte> raw = source.Pool.Slot((ushort)source.Lifecycle.Previews[0]);
        OriginalTypeRecord record = source.Types[raw[10]];
        ScreenPoint at = _worldView.Project(System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(raw[14..]) - record.FootX / 2f, System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(raw[18..]));
        var (message, cost) = CursorPreviewRender.Labels(source);
        byte[] pixels = _driver.Screen.Lock();
        try
        {
            ScreenRect clip = NativeMapView();
            CursorLifecycleState life = source.Lifecycle;
            if (message != 0) DrawNativeCursorText(message, new(at.X - life.WarningWidths[message] / 2, at.Y - 40), pixels, _driver.Screen.Pitch, _driver.Screen.Height, clip);
            if (cost) DrawNativeCursorText(5, new(at.X - life.CostTextWidth / 2, at.Y + 4), pixels, _driver.Screen.Pitch, _driver.Screen.Height, clip);
        }
        finally { _driver.Screen.Unlock(); }
    }

    /// <summary>소유자 번호별 색이다.</summary>
    private Vector3[] OwnerRgb(HostSession mission) => [.. mission.BridgeState.OwnerColors.Select(color =>
    {
        uint value = _worldPalette[OwnerPaletteColors[(uint)color < OwnerPaletteColors.Length ? color : 0]];
        return new Vector3(value & 255, value >> 8 & 255, value >> 16 & 255) / 255;
    })];

    /// <summary>게임의 2D 카메라가 보는 지도 한가운데를 3D 카메라의 초점으로 삼는다. 미니맵·자동 이동·저장 위치가 그대로 통한다.</summary>
    private void SyncWorldCamera(HostSession mission)
    {
        RawCameraViewState camera = mission.Gameplay.Camera.Snapshot;
        ScreenRect map = NativeMapView();
        _worldView.Camera.LookAt(new Vector3((camera.Pixels[0] + (map.Left + map.Right) / 2f) / 16, 0, (camera.Pixels[1] + (map.Top + map.Bottom) / 2f) / 11));
    }

    /// <summary>화면 기준 이동량을 3D 카메라의 방향과 높이에 맞춘 2D 카메라 이동량으로 바꾼다.</summary>
    /// <param name="dx">오른쪽 이동 픽셀이다.</param>
    /// <param name="dy">아래쪽 이동 픽셀이다.</param>
    private (int X, int Y) TurnCameraDelta(int dx, int dy)
    {
        if (!WorldViewActive) return (dx, dy);
        Vector3 move = (_worldView.Camera.Right * (dx / 16f) - _worldView.Camera.Forward * (dy / 11f)) * MathF.Max(0.35f, _worldView.Camera.Height / PanHeight);
        return ((int)MathF.Round(move.X * 16), (int)MathF.Round(move.Z * 11));
    }

    /// <summary>휠 단추로 끌면 보는 방향을, 휠을 돌리면 카메라 높이를 바꾼다.</summary>
    /// <param name="mouse">이번 프레임의 마우스다.</param>
    /// <param name="client">창 안쪽 영역이다.</param>
    private void PumpOrbit(MouseState mouse, Rectangle client)
    {
        if (WorldViewActive && IsActive && mouse.X >= 0 && mouse.Y >= 0 && mouse.X < client.Width && mouse.Y < client.Height)
        {
            if (mouse.MiddleButton == ButtonState.Pressed && _orbitMouse.MiddleButton == ButtonState.Pressed)
                _worldView.Camera.Turn((mouse.X - _orbitMouse.X) * OrbitSpeed, (mouse.Y - _orbitMouse.Y) * OrbitSpeed);
            if (mouse.ScrollWheelValue != _orbitMouse.ScrollWheelValue) _worldView.Camera.Lift((mouse.ScrollWheelValue - _orbitMouse.ScrollWheelValue) / 120f);
        }
        _orbitMouse = mouse;
    }

    /// <summary>MCP 요청대로 3D 카메라를 돌리고 현재 값을 돌려준다.</summary>
    /// <param name="arguments">yaw, pitch(도), height(칸)다. 없는 값은 그대로 둔다.</param>
    private System.Text.Json.Nodes.JsonObject TurnWorldCamera(System.Text.Json.Nodes.JsonObject arguments)
    {
        CameraRig camera = _worldView.Camera;
        // 숫자로 준 값만 읽는다
        float? Read(string name) => arguments[name] is { } value && float.TryParse(value.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture, out float number) ? number : null;
        if (Read("yaw") is { } yaw) camera.Turn(yaw * MathF.PI / 180 - camera.Yaw, 0);
        if (Read("pitch") is { } pitch) camera.Turn(0, pitch * MathF.PI / 180 - camera.Pitch);
        if (Read("height") is { } height) camera.Lift(MathF.Log(MathF.Max(1, height) / camera.Height) / MathF.Log(0.88f));
        return new() { ["active"] = WorldViewActive, ["yaw"] = MathF.Round(camera.Yaw * 180 / MathF.PI, 1), ["pitch"] = MathF.Round(camera.Pitch * 180 / MathF.PI, 1), ["height"] = MathF.Round(camera.Height, 1) };
    }

    /// <summary>만들어 둔 3D 장면에 8비트 화면을 덮어 내보낸다.</summary>
    /// <param name="output">창 안에서 그릴 사각형이다.</param>
    /// <param name="client">창 안쪽 영역이다.</param>
    /// <returns>내보냈으면 참이다. 3D 장면이 없으면 거짓이며 2D 출력을 계속한다.</returns>
    private bool PresentWorldView(ScreenRect output, Rectangle client)
    {
        if (!_worldViewReady || !WorldViewActive) { RawCameraView.Pointer = null; return false; }
        Netstorm.Client.Display.Screen screen = _driver.Screen;
        long started = Stopwatch.GetTimestamp();
        bool antiAlias = _startup?.Configuration.Configuration.Get("antiAliasing")?.Trim() != "0";
        PresentWithRecovery(presenter =>
        {
            _worldView.Prepare(presenter);
            presenter.PresentScene(_worldView.Frame, new SceneOverlay(screen.Pixels.ToArray(), screen.Pitch, screen.Width, screen.Height, _worldPalette, WorldKey), output, client.Width, client.Height, antiAlias);
        });
        if (_worldTiming) NoteWorldTiming(started);
        return true;
    }

    /// <summary>화면 시간을 모아 300장마다 가운데 값과 느린 1%를 적는다.</summary>
    /// <param name="started">이번에 내보내기 시작한 시각이다.</param>
    private void NoteWorldTiming(long started)
    {
        _worldPresentTimes.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        if (_worldPresentStamp != 0) _worldIntervals.Add(Stopwatch.GetElapsedTime(_worldPresentStamp, started).TotalMilliseconds);
        _worldPresentStamp = started;
        if (_worldIntervals.Count < 300) return;
        Console.Error.WriteLine($"3D 시간(ms) 간격 {Spread(_worldIntervals)} 장면 {Spread(_worldBuildTimes)} 내보내기 {Spread(_worldPresentTimes)} 물체 {_worldView.Frame.Draws.Count}");

        // 가운데 값과 99% 값을 적고 표본을 비운다
        static string Spread(List<double> samples)
        {
            samples.Sort();
            string text = samples.Count == 0 ? "-" : $"{samples[samples.Count / 2]:0.0}/{samples[samples.Count * 99 / 100]:0.0}";
            samples.Clear();
            return text;
        }
    }

    /// <summary>지금 장면을 한 번 더 내보내면서 창 그림을 PNG로 받는다.</summary>
    /// <returns>PNG 바이트다. 3D 월드가 없으면 null이다.</returns>
    private byte[]? CaptureWorldView()
    {
        if (!_worldViewReady || !WorldViewActive || _vulkan is null) return null;
        string path = Path.Combine(Path.GetTempPath(), $"netstorm3d-{Environment.ProcessId}.png");
        _vulkan.CaptureNext(path);
        Rectangle client = Window.ClientBounds;
        if (!PresentWorldView(OutputRect(client.Width, client.Height), client) || !File.Exists(path)) return null;
        byte[] png = File.ReadAllBytes(path);
        File.Delete(path);
        return png;
    }
}
