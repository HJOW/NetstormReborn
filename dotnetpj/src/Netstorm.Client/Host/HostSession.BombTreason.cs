using Netstorm.Core.Original;

// RawCampaignDevastation.inc의 트리즌을 현재 소유권/펜스·받침/이웃과 같은 실제 플레어에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 현재 Pool/해시/TYPE·프레임과 실제 owner 전파를 빌리는 트리즌 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 원문 자격·소유권/받침·이웃 전파 본체다.</summary>
    private RawBombTreason? _worldBombTreason;
    /// <summary>조회로 새 모듈을 만들지 않고 설치된 같은 본체만 빌린다.</summary>
    public RawBombTreason WorldBombTreason
    {
        get { RequireWorldEffectLifetime(); return _worldBombTreason ?? throw new InvalidOperationException("실제 트리즌 미설치"); }
    }
    /// <summary>매 비교/생성 위치에서 원문의 현재 여섯 전체 DWORD 역할을 읽는다.</summary>
    private uint ReadWorldBombTreasonRole(BombTreasonRole role)
    {
        RequireBombTreasonWorld();
        return role switch
        {
            BombTreasonRole.NoIsland => BridgeState.NoIslandType,
            BombTreasonRole.EmptyGeyser => GameAux.EmptyGeyserTypeBox.Value,
            BombTreasonRole.Fence => GameAux.SunFenceTypeBox.Value,
            BombTreasonRole.Bridge => BridgeState.BridgeType,
            BombTreasonRole.Connector => BridgeState.ConnectorType,
            BombTreasonRole.Flare => GameAux.BombFlareTypeBox.Value,
            _ => throw new ArgumentOutOfRangeException(nameof(role), "트리즌 실제 역할 선택 오류"),
        };
    }
    /// <summary>시전/Player/풀/난수 초기화 없이 기존 실제 장치를 한 번 결합한다.</summary>
    public void BuildBombTreasonWorldDevices()
    {
        RequireBombStatusWorld(); if (_worldBombTreason is not null) throw new InvalidOperationException("실제 트리즌 중복 설치");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("트리즌 현재 TYPE 미연결");
        var hash = _terrainHash ?? throw new InvalidOperationException("트리즌 현재 해시 미연결");
        var display = _terrainDisplay ?? throw new InvalidOperationException("트리즌 실제 표시 미연결");
        var connections = _islandConnections ?? throw new InvalidOperationException("트리즌 실제 지점 조회 미연결");
        var islands = _islandPostPop ?? throw new InvalidOperationException("트리즌 실제 받침 소유권 미연결");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("트리즌 실제 Native Surface 미연결"); _ = WorldFlare;
        var body = new RawBombTreason(Pool, hash, types, WorldFrames, new()
        {
            Role = ReadWorldBombTreasonRole,
            Owner = (sid, table, owner) => { RequireBombTreasonWorld(); SetFortObjectOwner(sid, owner); },
            Refresh = (sid, table) => { RequireBombTreasonWorld(); display.Update(Pool.Slot(sid), 0); },
            Fence = (sid, rebuild) => { RequireBombTreasonWorld(); DispatchBombFence(sid, rebuild ? FenceTypeOperation.Rebuild : FenceTypeOperation.Refresh); },
            Find = (x, y, type) => { RequireBombTreasonWorld(); return connections.FindTypeAt(x, y, type); },
            Support = (x, y, owner) => { RequireBombTreasonWorld(); islands.SetSupportOwner(x, y, owner); storage.NoteChanged(); },
            Assertion = (expression, file, line) => { RequireBombTreasonWorld(); storage.AssertDisplay(expression, file, line); },
            Trace = (level, text) => { RequireBombTreasonWorld(); storage.TraceGraph(level, text); },
            Flare = (sid, count, ev, type, direction) => { RequireBombTreasonWorld(); WorldFlare.SpawnDirection(sid, count, ev, type, direction); },
        });
        _worldBombTreason = body;
    }
    /// <summary>준비 전/Host·Player 반납 뒤 첫 효과나 난수 소비를 거부한다.</summary>
    private void RequireBombTreasonWorld()
    {
        RequireWorldEffectLifetime(); if (_worldBombTreason is null) throw new InvalidOperationException("실제 트리즌 미설치");
    }
    /// <summary>현재 소유자/역할/방향과 실제 TYPE의 원문 자격만 반환한다.</summary>
    public bool MayTargetWorldBombTreason(int parent, int target) { RequireBombTreasonWorld(); return _worldBombTreason!.MayTarget(parent, target); }
    /// <summary>현재 가상 소유자·펜스·받침/이웃과 실제 플레어를 원문 순서로 실행한다.</summary>
    public void ApplyWorldBombTreason(int parent, int target) { RequireBombTreasonWorld(); _worldBombTreason!.Apply(parent, target); }
    /// <summary>같은 실제 Host 자식 정리 뒤 이 Session의 본체 참조만 지운다.</summary>
    private void ReleaseBombTreasonWorld() => _worldBombTreason = null;
}
