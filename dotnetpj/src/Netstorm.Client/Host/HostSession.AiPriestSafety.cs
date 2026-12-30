// 20차 개선 AI의 사제 안전 판단(AiPriestGuard)을 실제 세션의 사제·이동·경로에 연결한다.
// 근거: cpppj src/client/RawCampaignSession.cpp의 AiPriestGuardHooks 조립과 AiPriestRoute(CP1592)다. 기존 전략 AI와 사제가 아닌 운반체에는 관여하지 않는다.
// (2026-12-29 신규: DN 2.503 DN-AISAFE-1)
using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 사제 이동 요청 앞뒤의 안전 확인이다.
public sealed partial class HostSession
{
    /// <summary>공중만 공격하는 밴더 타워(thunderArcher)의 TYPE 번호다.</summary>
    private const byte AiAirOnlyArcherType = 148;
    /// <summary>사제 이동을 감싸는 판단기다. 처음 읽을 때 한 번 만든다.</summary>
    private AiPriestGuard? _priestGuard;
    /// <summary>시설이 보는 방향을 읽는 장치다. 스냅샷이 처음 필요로 할 때 만든다.</summary>
    private RawGunMode? _aiGunMode;
    /// <summary>지금 건설 탐색을 하는 개선 AI 본체다. 탐색이 끝나면 0이다.</summary>
    private uint _aiSafetySearch;

    /// <summary>같은 세션의 사제 안전 판단기다.</summary>
    /// <remarks>2026-12-29 DN 2.503에서 추가했다. 사용법은 사제 행동의 이동 갈고리와 프레임 순서에서 부른다.</remarks>
    private AiPriestGuard PriestGuard => _priestGuard ??= new AiPriestGuard(() => ProcessTime.Value, new AiPriestGuardHooks
    {
        Plan = token => AiImproved.Priest(token),
        Priest = number => { if (number > 65535 || number >= (uint)Pool.Capacity) return false; ReadOnlySpan<byte> raw = Pool.Slot((int)number); return raw[RawSidPool.TypeOffset] == PriestTypeNumber && (raw[11] & 0x0f) == 0; }, // 지도 위에 살아 있는 사제만 살핀다.
        Position = number => { ReadOnlySpan<byte> raw = Pool.Slot((int)number); return new(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..])); },
        HitPoints = number => BinaryPrimitives.ReadInt32LittleEndian(Pool.Slot((int)number)[26..]),
        Occupied = number => AiPriestPoints.InRitual(Pool, WorldFrames, new Sid((ushort)number)) || PlayerProcesses.FindEvent((int)number, 0x493) is not null,
        Route = number => AiPriestRoute(new Sid((ushort)number)),
        Stop = number => AiMovement.Stop(new Sid((ushort)number)),
        Home = (token, number) => AiMovement.Home(token, new Sid((ushort)number)),
        Log = (token, text) =>
        {
            // 원본 AI 로그와 같은 +b00 관문·종류 29 장치를 쓴다.
            ReadOnlySpan<byte> raw = AiBrainMemory.Bytes(token);
            if (AiImprovedRead(raw, 0xb00) != 0) _aiRuntimeLogs.Add("29:AI" + unchecked((int)AiImprovedRead(raw, 0x260)) + ": " + text);
        },
    });

    /// <summary>현재 사제 TYPE 번호다.</summary>
    private uint PriestTypeNumber => GameAux.PriestTypeBox.Value;

    /// <summary>사제의 남은 경로를 실제 이동 프로세스에서 읽는다. 첫 점은 지금 자리와 지금 시각이다. 멈춰 있으면 빈 목록이다.</summary>
    /// <param name="actor">사제 SID다.</param>
    private IReadOnlyList<AiPriestRoutePoint> AiPriestRoute(Sid actor)
    {
        Sid form = AiMovement.MovementForm(actor);
        if (form.Value == 0 || PlayerProcesses.FromForm(form.Value) is not RawPathProcess path || path.Runtime.Finished) return [];
        RawPathRuntime runtime = path.Runtime; ReadOnlySpan<byte> raw = Pool.Slot(actor.Value);
        var route = new List<AiPriestRoutePoint> { new(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), ProcessTime.Value) };
        // 지금 향하는 꼭짓점(Current)부터 아직 닿지 않은 것만 넣는다.
        for (int index = Math.Max(runtime.Current, 0); index < runtime.Count; index++) if (runtime.Time(index) > ProcessTime.Value) { RawPathPoint point = runtime.Point(index); route.Add(new(point.X, point.Y, runtime.Time(index))); }
        return route;
    }

    /// <summary>건설 탐색을 진행한다. 개선 AI는 후보마다 안전을 보고, 안전한 자리가 하나도 없으면 필요할 때만 가장 덜 위험한 자리를 쓴다.</summary>
    /// <param name="token">AI 본체다.</param><param name="budgeted">원본 탐색 예산 인자다.</param>
    private void ScanAiPriestSites(uint token, uint budgeted)
    {
        _aiSafetySearch = AiImproved.Priest(token) is null ? 0u : token;
        try { AiBuildSearch.Scan(token, budgeted); } finally { token = _aiSafetySearch; _aiSafetySearch = 0; }
        if (token == 0) return;
        Span<byte> raw = AiBrainMemory.Bytes(token);
        if (unchecked((int)AiImprovedRead(raw, 0x5a4)) < unchecked((int)AiImprovedRead(raw, 0x5a0))
            || AiPriestPoints.Valid(new(BitConverter.UInt32BitsToSingle(AiImprovedRead(raw, 0x57c)), BitConverter.UInt32BitsToSingle(AiImprovedRead(raw, 0x580))), 256)) return;
        if (!PriestGuard.Settle(token, AiImprovedRead(raw, 0x574) == GameAux.DaisTypeBox.Value, out RawPathPoint spot)) return;
        AiImprovedPut(raw, 0x57c, BitConverter.SingleToUInt32Bits(spot.X)); AiImprovedPut(raw, 0x580, BitConverter.SingleToUInt32Bits(spot.Y));
    }

    /// <summary>사제를 건설 자리로 보낸다. 위험해서 보내지 않으면 목표를 비워 다음 탐색이 다른 자리를 찾게 한다.</summary>
    /// <param name="token">AI 본체다.</param><param name="actor">사제다.</param><param name="point">건설 자리다.</param>
    private void SendAiPriestToSite(uint token, Sid actor, RawPathPoint point)
    {
        if (PriestGuard.Build(token, actor.Value, point.X, point.Y, () => AiMovement.ToPoint(token, actor, point, 0))) return;
        Span<byte> raw = AiBrainMemory.Bytes(token); AiImprovedPut(raw, 0xad4, 0xc61c4000u); AiImprovedPut(raw, 0xad0, 0xc61c4000u);
    }

    /// <summary>개선 AI의 사제 안전 횟수 한 줄이다. 기존 전략이거나 AI가 없으면 빈 문자열이다.</summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <remarks>2026-12-29 DN 2.503에서 cpppj AiPriestObservation을 옮겼다. 기존 덤프의 전략 관측 형식은 바꾸지 않는다.</remarks>
    public string AiPriestObservation(uint owner) => _aiImproved?.PriestOfOwner(owner) is { } plan ? AiPriestSafety.Describe(plan) : "";
}
