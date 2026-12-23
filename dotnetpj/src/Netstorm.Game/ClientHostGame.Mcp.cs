using System.Buffers.Binary;
using System.Text.Json.Nodes;
using Netstorm.Client.Automation;
using Netstorm.Client.Display;

// 4차 로컬 MCP가 읽는 DN 게임 보기다(cpppj McpServer의 StatusJson·Report에 해당). 게임 스레드에서만 쓴다.
// (2026-12-24 DN 2.424 DN-MCP-01에서 추가)
namespace Netstorm.Client.Host;

public sealed partial class ClientHostGame
{
    /// <summary>MCP 도구의 상태·보고·배치 후보 조회를 같은 게임 장치에 연결한다.</summary>
    /// <param name="game">현재 게임이다.</param>
    /// <remarks>사용법은 초기화 때 <see cref="HostFrameDriver.BindMcpView"/>에 넘긴다. 2026-12-24 DN 2.424에서 추가했다.</remarks>
    private sealed class NativeMcpView(ClientHostGame game) : IMcpGameView
    {
        /// <summary>현재 논리 화면이다.</summary>
        public Screen Screen => game._driver.Screen;

        /// <summary>원본 Native State 다섯 블록의 첫 DWORD와 월드 상태를 요약한다.</summary>
        public JsonObject StatusExtras()
        {
            var state = game._localState.State;
            uint First(ReadOnlyMemory<byte> block) => BinaryPrimitives.ReadUInt32LittleEndian(block.Span);
            var status = new JsonObject
            {
                ["phase"] = First(state.Phase), ["old"] = First(state.Old), ["immediate"] = First(state.Immediate), ["current"] = First(state.Current), ["next"] = First(state.Next),
                ["mission"] = game._missionSession is not null, ["player_known"] = game._gameplay.Player.PlayerKnown,
            };
            return status;
        }

        /// <summary>DN은 cpppj Report 대신 같은 프레임의 session-dump 본문을 돌려준다. cameraOnly면 카메라와 상태만이다.</summary>
        public string Report(bool cameraOnly)
        {
            var camera = game._gameplay.Camera.Snapshot;
            string head = $"frame\t{game._driver.Frame}\ncamera\t{camera.Pixels[0]}\t{camera.Pixels[1]}\n";
            if (cameraOnly) return head;
            string path = Path.Combine(Path.GetTempPath(), $"netstorm-mcp-{Environment.ProcessId}.tsv");
            try { game._sessionDump!.Write(path); return head + File.ReadAllText(path); } finally { try { File.Delete(path); } catch (IOException) { } }
        }

        /// <summary>덱에서 고른 다리/유닛의 커서 주변 배치 가능 화면 좌표다(DN-MCP-04).</summary>
        public JsonObject PlacementCandidates(int radius, int limit) => game.NativeMcpPlacementCandidates(radius, limit);
    }

    /// <summary>덱에서 고른 다리/유닛의 커서 주변 배치 가능 화면 좌표를 찾는다(DN-MCP-04). 2.424에서는 아직 없어 명시 실패한다.</summary>
    /// <param name="radius">탐색 반경이다.</param>
    /// <param name="limit">최대 후보 수다.</param>
    private JsonObject NativeMcpPlacementCandidates(int radius, int limit) => throw new NotSupportedException("배치 가능 좌표 조회는 DN-MCP-04에서 잇는다");
}
