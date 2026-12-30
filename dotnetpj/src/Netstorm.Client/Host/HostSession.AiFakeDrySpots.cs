using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// AI 가짜 부족 좌표 탐색·갱신을 같은 실제 본체·지도·부족 좌표에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 실제 풀·경계·지도에 가짜 좌표 양방향 탐색을 빌리는 본체다.</summary>
    private RawAiDryGeometry? _aiDryGeometry;

    /// <summary>조립한 가짜 좌표 탐색 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiDryGeometry AiDryGeometry => _aiDryGeometry ?? throw new InvalidOperationException("AI 가짜 좌표 탐색 미연결");

    /// <summary>같은 실제 본체·공급 시설·부족 좌표에 가짜 부족 갱신을 빌리는 본체다.</summary>
    private RawAiFakeDrySpots? _aiFakeDrySpots;

    /// <summary>조립한 가짜 부족 갱신 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiFakeDrySpots AiFakeDrySpots => _aiFakeDrySpots ?? throw new InvalidOperationException("AI 가짜 부족 미연결");

    /// <summary>같은 실제 지도·부족 좌표·평가 거리에 가짜 탐색·갱신 본체를 연결한다.</summary>
    /// <remarks>2026-12-10 1.969에서 R6-live4c3 가짜 부족 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2992~2994행의 탐색·가짜 조립이다.
    /// 표식 생성·WORD·Pop·삭제의 실제 월드 수명은 2026-12-13 2.042에서 같은 세션 공장·소유자·공간·삭제에 이었다. 근거: 같은 위치 2992~2993행의 geometry create·word·pop·destroy 조립이다.
    /// 가짜 갱신의 점수· QED 중심·후보·추가·제거·seed·표식·로그는 실제 장치에 잇는다.</remarks>
    private void BuildAiFakeDrySpotsDevice()
    {
        if (_aiDryGeometry is not null || _aiFakeDrySpots is not null)
        {
            throw new InvalidOperationException("AI 가짜 부족 장치 중복 연결");
        }

        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("AI 가짜 좌표 지형 해시 미연결");
        var geometry = new RawAiDryGeometry(Pool,
            new AiDryGeometryGlobals
            {
                Bounds = () => new AiBuildSearchBounds(10, 10, 246, 246),
                Debug = () => Gameplay.AiDebug.Word(0x52f3dc),
                MarkerType = () => 104u,
            },
            new AiDryGeometryHooks
            {
                Surface = (x, y) => hash.Cell(0, x, y),
                Create = (type, flags) => new Sid(unchecked((ushort)((_fortFactory ?? throw new InvalidOperationException("AI 가짜 표식 실제 공장 미연결")).Create(type, (SidAllocation)flags)))),
                Word = (sid, word) =>
                {
                    Span<byte> raw = Pool.AllocatedBytes(sid.Value);
                    BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], word);
                    if (raw[RawSidPool.TypeOffset] == BridgeState.BridgeType) (_fortBuilding ?? throw new InvalidOperationException("AI 가짜 표식 실제 표면 통지 미연결")).NotifySurface(sid.Value);
                },
                Pop = (sid, point, flags) => PopWorldObject(sid.Value, point.X, point.Y, flags),
                Destroy = (sid, flags) => DestroyWorldObject(sid.Value, flags),
            });
        var fake = new RawAiFakeDrySpots(AiBrainMemory, Pool,
            new AiFakeDryGlobals
            {
                ManaRadius = () => Gameplay.ManaRadius,
                MapLimit = () => Gameplay.WorldCells.Value,
                Debug = () => Gameplay.AiDebug.Word(0x52f3dc),
            },
            new AiFakeDryHooks
            {
                Score = (token, point, ref dryIndex) => AiDropEvaluation.DryDistance(token, point, ref dryIndex),
                Center = sid =>
                {
                    float[] point = AiFootCenter(unchecked((int)sid.Value));
                    return new RawPathPoint(point[0], point[1]);
                },
                Candidate = (source, target) => geometry.Candidate(source, target),
                Add = (token, point, type) => AiDrySpots.Add(token, point.X, point.Y, type),
                Remove = (token, index) => AiDrySpots.Remove(token, index),
                Seed = token => AiDrySpots.Seed(token, Game),
                Mark = point => geometry.Mark(point),
                Log = (token, action, x, y) => _aiRuntimeLogs.Add(token + ":fakedry:" + action + ":" + x + "," + y),
            });
        _aiDryGeometry = geometry;
        _aiFakeDrySpots = fake;
    }
}
