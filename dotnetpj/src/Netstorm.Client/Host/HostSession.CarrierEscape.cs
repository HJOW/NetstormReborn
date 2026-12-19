using Netstorm.Core.Original;

// 회피가 현재 Host의 이동·공간·시간과 같은 수명을 사용하도록 조립한다.
namespace Netstorm.Client.Host;

/// <summary>현재 이동 장치와 원문 운반체 회피를 결합한다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 세션의 공간과 이동을 빌리는 회피 본체다.</summary>
    private RawCarrierEscape? _worldCarrierEscape;
    /// <summary>원문 선택기와 회피가 공유할 현재 네 방향 이동 종류다.</summary>
    private readonly uint[] _carrierChoiceCardinalTypes = [137, 156, 135, 187];
    /// <summary>같은 세션의 원문 겹친 방향 물리다.</summary>
    private readonly CarrierEscapeState _carrierEscapeState = new();

    /// <summary>현재 이동과 동일한 풀·해시·spot·시계·난수에 회피 본체를 설치한다.</summary>
    public void BuildCarrierEscapeWorldDevices()
    {
        RequireWorldEffectLifetime();
        if (_worldCarrierEscape is not null) throw new InvalidOperationException("실제 운반체 회피 중복 설치");
        _ = PathStarter; _ = PathSearch;
        RawSurfaceStorage storage = PathStorage();
        if (!ReferenceEquals(storage.Hash, _terrainHash) || !ReferenceEquals(storage.Spots, _terrainSpots) || (storage.UsesNativeTransmissionDevices() && !ReferenceEquals(storage.Types, _terrainPopTypes)))
            throw new InvalidOperationException("운반체 회피의 같은 실제 공간 필요");
        _worldCarrierEscape = new RawCarrierEscape(Pool, storage.Hash, FixedPacketNeed(_terrainPopTypes), storage.Spots,
            () => PlayerProcessClock.Now, new(() => AiChecking.Read()), _carrierChoiceCardinalTypes, _carrierEscapeState, new()
            {
                Path = CurrentPathRuntime,
                Random = (low, high) => high > low ? checked(low + (int)Game.Next((uint)(high - low))) : throw new ArgumentOutOfRangeException(nameof(high)),
                Start = (parent, point) => StartCarrierEscapePath(parent, point)?.Runtime,
                Blocker = point => PathGenusAt(point.X, point.Y, 0x10000),
                Search = (temporary, parent, source, destination, flags) => { _ = SearchPathCandidate(temporary, parent, source, destination, flags); },
                Movement = parent => { RawPathStartType type = FixedPacketNeed(_pathEffects?.Metadata)(parent); return (type.Speed, type.TurningSpeed); },
                Valid = point => { float limit = Gameplay.WorldCells.Value; return 0f < point.X && point.X < limit && 0f < point.Y && point.Y < limit; },
                Assertion = line => storage.AssertDisplay("carrier escape depth", @".\Carrier.cpp", line),
            });
    }

    /// <summary>원문 StartMotion처럼 현재 부모 종류에 맞는 실제 경로만 시작한다.</summary>
    private RawPathProcess? StartCarrierEscapePath(int parent, RawPathPoint point) =>
        StartMotionPath(new RawPathStartRequest(parent, point, 0, 0, 0, 0, 0));

    /// <summary>요청 부모의 종류(사제·운반체·건설 운반)에 맞는 실제 경로를 시작한다.</summary>
    /// <remarks>2026-12-19 2.305에서 사용자 이동 요청과 함께 쓰도록 나눴다. 이동 수신이 운반체 경로만 시작해 사제를 걷게 하면 종료됐다.
    /// 근거: cpppj RawCampaignSession.cpp의 StartMotion이며 move.start도 같은 분배를 쓴다.</remarks>
    private RawPathProcess? StartMotionPath(RawPathStartRequest request)
    {
        int parent = request.Parent;
        uint kind = Pool.Slot(parent)[10];
        if (kind == PathStartState.PriestType) return StartPriestPath(request);
        if (kind is 133 or 111 or 141 or 146 or 135 or 137 or 156) return StartCarrierPath(request);
        if (kind == PathStartState.TeleportType || kind == PathStartState.ManaBoltType) return StartConstructionPath(request);
        throw new InvalidOperationException("다른 실제 운반 경로 미복원 경계");
    }

    /// <summary>현재 Runtime을 고정한 동안 원문 거리와 사건으로 회피를 실행한다.</summary>
    public uint EscapeWorldCarrier(int parent, float distance, uint ev)
    {
        RequireWorldEffectLifetime();
        RawCarrierEscape body = _worldCarrierEscape ?? throw new InvalidOperationException("실제 운반체 회피 미설치");
        using var pin = Gameplay.Borrowed() ? Gameplay.PinCurrentRuntime(this) : null;
        return body.Run(parent, distance, ev);
    }

    /// <summary>경로 장치를 반납할 때 같은 수명의 회피 참조를 지운다.</summary>
    private void ReleaseCarrierEscapeWorld() => _worldCarrierEscape = null;
}
