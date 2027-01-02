using System.Buffers.Binary;
using System.Text.Json.Nodes;
using Netstorm.Client.Automation;
using Netstorm.Client.Display;

// 4차 로컬 MCP가 읽는 DN 게임 보기다(cpppj McpServer의 StatusJson·Report에 해당). 게임 스레드에서만 쓴다.
// (2026-12-24 DN 2.424 DN-MCP-01에서 추가)
namespace Netstorm.Client.Host;

/// <summary>게임 창을 담당하는 부분 클래스다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>MCP 도구의 상태·보고·배치 후보 조회를 같은 게임 장치에 연결한다.</summary>
    /// <param name="game">현재 게임이다.</param>
    /// <remarks>사용법은 초기화 때 <see cref="HostFrameDriver.BindMcpView"/>에 넘긴다. 2026-12-24 DN 2.424에서 추가했다.</remarks>
    private sealed class NativeMcpView(ClientHostGame game) : IMcpGameView
    {
        /// <summary>현재 논리 화면이다.</summary>
        public Screen Screen => game._driver.Screen;

        /// <summary>3D 월드 화면을 그대로 찍는다.</summary>
        public byte[]? ScenePng() => game.CaptureWorldView();

        /// <summary>원본 Native State 다섯 블록의 첫 DWORD와 월드 상태를 요약한다.</summary>
        public JsonObject StatusExtras()
        {
            var state = game._localState.State;
            // 상태 블록의 첫 32비트 값을 읽는다.
            uint First(ReadOnlyMemory<byte> block) => BinaryPrimitives.ReadUInt32LittleEndian(block.Span);
            var status = new JsonObject
            {
                ["phase"] = First(state.Phase), ["old"] = First(state.Old), ["immediate"] = First(state.Immediate), ["current"] = First(state.Current), ["next"] = First(state.Next),
                ["mission"] = game._missionSession is not null, ["player_known"] = game._gameplay.Player.PlayerKnown,
            };
            // 인트로 재생 중에만 화면에 나온 프레임·소리 시각·자막 줄 수를 덧붙인다. 2026-12-29 DN 2.494(DN-SUB-03)에서 추가했다.
            if (game._nativeMovies is { Active: true } movies)
                status["movie"] = new JsonObject { ["file"] = Path.GetFileName(movies.CurrentSourcePath), ["frame"] = movies.Snapshot().BufferFrame, ["audio_seconds"] = movies.AudioSeconds, ["subtitle_lines"] = movies.SubtitleLines.Count };
            return status;
        }

        /// <summary>DN은 cpppj Report 대신 같은 프레임의 session-dump 본문을 돌려준다. cameraOnly면 카메라와 상태만이다.</summary>
        public string Report(bool cameraOnly)
        {
            var camera = game._gameplay.Camera.Snapshot;
            string head = $"frame\t{game._driver.Frame}\ncamera\t{camera.Pixels[0]}\t{camera.Pixels[1]}\n";
            if (cameraOnly) return head;
            if (game._missionSession is { NativeLoaded: true, PlayerRecordViewsReleased: false } loaded)
            {
                // 세션 덤프에 이어지지 않는 편집 월드도 cpppj 보고서의 raw_object처럼 객체 번호·TYPE·소유자·프레임을 싣는다. 2026-12-27 DN 2.484
                var objects = new System.Text.StringBuilder(head);
                // 일반 슬롯을 돌며 살아 있는 객체를 보고서 줄로 덧붙인다.
                for (int sid = 5; sid < loaded.Pool.Capacity; sid++)
                {
                    ReadOnlySpan<byte> raw = loaded.Pool.Slot(sid);
                    if (raw[10] != 0 && (raw[11] & 3) == 0) objects.Append(System.Globalization.CultureInfo.InvariantCulture, $"raw_object\t{sid}\t{raw[10]}\t{raw[34]}\t{System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(raw[36..])}\n");
                }
                head = objects.ToString();
            }
            string path = Path.Combine(Path.GetTempPath(), $"netstorm-mcp-{Environment.ProcessId}.tsv");
            try { game._sessionDump!.Write(path); return head + File.ReadAllText(path); } finally { try { File.Delete(path); } catch (IOException) { } }
        }

        /// <summary>덱에서 고른 다리/유닛의 커서 주변 배치 가능 화면 좌표다(DN-MCP-04).</summary>
        public JsonObject PlacementCandidates(int radius, int limit) => game.NativeMcpPlacementCandidates(radius, limit);
        /// <summary>떠 있는 메시지 창과 정지 여부다(DN-MCP-05). 2026-12-29 DN 2.502에서 추가했다.</summary>
        public JsonObject Dialog() => game.NativeMcpDialog();
        /// <summary>3D 카메라를 돌린다. 2027-01-02 threepj TP-2에서 추가했다.</summary>
        public JsonObject Camera(JsonObject arguments) => game.TurnWorldCamera(arguments);
        /// <summary>플레이에 필요한 상태다(DN-MCP-07). 2026-12-29 DN 2.502에서 추가했다.</summary>
        public JsonObject View(JsonObject arguments) => game.NativeMcpViewState(arguments);
    }

    /// <summary>덱에서 고른 다리/유닛의 커서 주변 배치 가능 화면 좌표를 거리순으로 찾는다(DN-MCP-04, webpj findPlacementCandidates와 같은 칸 순서·좌표식). 2026-12-24 DN 2.425에서 구현했다.</summary>
    /// <param name="radius">탐색 반경이다.</param>
    /// <param name="limit">최대 후보 수다.</param>
    private JsonObject NativeMcpPlacementCandidates(int radius, int limit)
    {
        // webpj findPlacementCandidates와 같은 반경(칸)·수 범위다.
        if (radius < 1 || radius > 24) throw new ArgumentOutOfRangeException(nameof(radius), "반경은 1~24 칸이다");
        if (limit < 1 || limit > 200) throw new ArgumentOutOfRangeException(nameof(limit), "후보 수는 1~200이다");
        if (_missionSession is not { } session || !session.CursorPositionReady) return new JsonObject { ["holding"] = false, ["reason"] = "noWorld", ["candidates"] = new JsonArray() };
        var drop = session.Gameplay.Cursor; var placement = session.Gameplay.CursorGlobals.Placement;
        if (drop.LockDepth != 0 || drop.Preview == 0) return new JsonObject { ["holding"] = false, ["reason"] = "notHolding", ["candidates"] = new JsonArray() };
        uint type = drop.Type; var types = _surfaceGlobals.Storage.Types; string? typeName = type < (uint)types.Count ? types[(int)type].Name : null;
        int centerX = (int)Math.Floor(drop.X + 0.5), centerY = (int)Math.Floor(drop.Y + 0.5), width = _driver.Screen.Width, height = _driver.Screen.Height;
        var cells = new List<(int X, int Y, int Distance)>();
        // 중심 둘레의 정사각 범위를 모은다(지도 1~255 칸만).
        // 중심에서 반지름 안의 지도 칸을 거리와 함께 후보로 모은다.
        for (int dy = -radius; dy <= radius; dy++) for (int dx = -radius; dx <= radius; dx++)
        {
            int x = centerX + dx, y = centerY + dy; if (x >= 1 && x <= 255 && y >= 1 && y <= 255) cells.Add((x, y, dx * dx + dy * dy));
        }
        cells.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
        var candidates = new JsonArray(); var seen = new HashSet<(int, int)>();
        // 칸 중심에 미리보기 기준점이 오는 마우스 좌표를 계산하고 커서의 순수 판정으로 허용을 읽는다.
        foreach ((int cellX, int cellY, int distance) in cells)
        {
            if (candidates.Count >= limit) break;
            int mouseX = cellX * 16 - placement.CurrentOriginX() - placement.HotspotX + placement.ImageWidth / 2, mouseY = cellY * 11 - placement.CurrentOriginY() - placement.HotspotY + placement.ImageHeight / 2;
            if (WorldViewActive)
            {
                // 3D 화면에서는 기준점이 그 칸에 오는 지면을 화면에 비춘다. 2027-01-02 threepj TP-2
                ScreenPoint aim = _worldView.Project(cellX + 0.4f - (placement.HotspotX - placement.ImageWidth / 2) / 16f, cellY + 0.4f - (placement.HotspotY - placement.ImageHeight / 2) / 11f);
                (mouseX, mouseY) = (aim.X, aim.Y);
            }
            if (mouseX < 0 || mouseY < 0 || mouseX >= width || mouseY >= height) continue;
            CursorProbeResult? probe = session.ProbeCursorPlacement(mouseX, mouseY);
            if (probe is not { Legal: true } result || !seen.Add((result.CellX, result.CellY))) continue;
            candidates.Add(new JsonObject { ["cellX"] = result.CellX, ["cellY"] = result.CellY, ["x"] = mouseX, ["y"] = mouseY, ["distance"] = Math.Sqrt(distance) });
        }
        return new JsonObject { ["holding"] = true, ["type"] = type, ["typeName"] = typeName, ["center"] = new JsonObject { ["cellX"] = centerX, ["cellY"] = centerY }, ["radius"] = radius, ["candidates"] = candidates };
    }
}
