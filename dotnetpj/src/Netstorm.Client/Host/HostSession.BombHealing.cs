using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 같은 Devastation owner의 힐/하드너와 세 버스트 정기를 실제 현재 월드에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 HP/프레임·게임 난수·공장/공간과 실제 Host를 빌리는 주문 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>총 표적과 힐이 설치 순서와 관계없이 공유하는 같은 Session 상태다.</summary>
    private GunTargetState? _worldGunTargetState;
    /// <summary>00541318의 Session 소유 현재 힐 버스트 TYPE이며 장기 효과 역할과 구별한다.</summary>
    private readonly UIntBox _worldHealBurstType = new() { Value = 176 };
    /// <summary>같은 현재 HP·상태와 실제 배치/생성을 실행하는 힐 본체다.</summary>
    private RawBombHeal? _worldBombHeal;
    /// <summary>같은 현재 프레임/난수·플레어를 실행하는 하드너 본체다.</summary>
    private RawBombHardener? _worldBombHardener;
    /// <summary>총 표적과 힐이 공유하는 현재 Session 상태이며 조회로 생성하지 않는다.</summary>
    public GunTargetState WorldGunTargetState { get { RequireWorldEffectLifetime(); return _worldGunTargetState ?? throw new InvalidOperationException("실제 총 표적 전역 미설치"); } }
    /// <summary>실제 힐 생성 직전에 읽는 전체 현재 TYPE DWORD다.</summary>
    public UIntBox WorldHealBurstType { get { RequireBombHealingWorld(); return _worldHealBurstType; } }
    /// <summary>실제 현재 장치를 한 번 설치하며 Player/풀/난수/시각을 초기화하지 않는다.</summary>
    public void BuildBombHealingWorldDevices()
    {
        RequireBombStatusWorld();
        if (_worldBombHeal is not null) throw new InvalidOperationException("실제 힐/하드너 중복 설치");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("힐 실제 TYPE 미연결");
        var frame = _terrainFrames ?? throw new InvalidOperationException("힐 실제 Frame 미연결");
        var factory = _fortFactory ?? throw new InvalidOperationException("힐 실제 공장 미연결");
        var postPop = _terrainPostPop ?? throw new InvalidOperationException("힐 실제 후처리 미연결");
        var livePostPop = _livePostPop ?? throw new InvalidOperationException("힐 실제 World 후처리 미연결");
        RawBombPostPop burstPostPop = _surfaceStorage!.BombPostPop();
        RawSquidReward hp = Reward; _ = WorldFlare;
        var gun = _worldGunTargetState ?? new GunTargetState();
        var heal = new RawBombHeal(Pool, types, new()
        {
            HasHitPoints = sid => { RequireBombHealingWorld(); return hp.HasHitPoints(sid); },
            MaximumHitPoints = sid => { RequireBombHealingWorld(); return hp.MaxHitPoints(sid); },
            FenceType = () => { RequireBombHealingWorld(); return gun.SunFenceType; },
            BurstType = () => { RequireBombHealingWorld(); return _worldHealBurstType.Value; },
            Fence = sid => DispatchBombFence(sid, FenceTypeOperation.Rebuild),
            Unpop = (sid, table, flags) => UnpopBombTarget(sid, flags),
            Repop = (sid, table, flags) => RepopBombTarget(sid, flags), Refresh = (sid, table) => RefreshBombTarget(sid),
            // 원문4af530만 호출한다. World.Create의 changed 접두를 추가하지 않는다.
            Create = (type, flags) => { RequireBombHealingWorld(); return factory.Create(type, (SidAllocation)flags); },
            Pop = (sid, table, x, y, flags) => { RequireBombHealingWorld(); PopWorldObject(sid, x, y, flags); },
        });
        var hardener = new RawBombHardener(Pool, types, WorldFrames, Game, frame,
            (sid, count, ev) => { RequireBombHealingWorld(); WorldFlare.Spawn(sid, count, ev); });
        RegularHandler? previous = PlayerProcesses.Regular();
        // 같은 장기 원문 예약 접두를 현재 Session의 공통 PostPop 앞에 등록한다.
        postPop.SetBombPostPop(burstPostPop);
        livePostPop.SetBombPostPop(burstPostPop);
        // 원문 World regular의 현재 VT 분기와 같이 사건 번호를 추가 제한하지 않는다.
        PlayerProcesses.SetRegularHandler((sid, ev, count, payload) =>
        {
            RequireBombHealingWorld(); uint table = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid));
            if (table is 0x502cf0 or 0x502db0)
                return BombBurstRegular.Heal(Pool, WorldFrames, frame, PlayerProcesses, RefreshBombTarget, DestroyWorldObject, sid, count, payload);
            if (table == 0x502c38)
                return BombBurstRegular.Gravity(Pool, WorldFrames, frame, PlayerProcesses, RefreshBombTarget, DestroyWorldObject, sid, count, payload);
            return (previous ?? throw new InvalidOperationException("버스트 외 실제 World Regular 미연결"))(sid, ev, count, payload);
        });
        _worldGunTargetState = gun; _worldBombHeal = heal; _worldBombHardener = hardener;
    }
    /// <summary>준비 전/Host 또는 Player 반납 뒤 첫 raw 쓰기와 난수 소비를 거부한다.</summary>
    private void RequireBombHealingWorld()
    {
        RequireBombStatusWorld(); if (_worldBombHeal is null || _worldBombHardener is null) throw new InvalidOperationException("실제 힐/하드너 미설치");
    }
    /// <summary>같은 현재 TYPE의 힐 genus 마스크를 그대로 반환한다.</summary>
    public uint MayTargetWorldBombHeal(int target) { RequireBombHealingWorld(); return _worldBombHeal!.MayTarget(target); }
    /// <summary>현재 QA·HP/상태·펜스/공간·버스트 생성을 같은 실제 owner로 실행한다.</summary>
    public void ApplyWorldBombHeal(int parent, int target) { RequireBombHealingWorld(); _worldBombHeal!.Apply(parent, target); }
    /// <summary>같은 현재 TYPE의 하드너 다리 비트를 그대로 반환한다.</summary>
    public uint MayTargetWorldBombHardener(int target) { RequireBombHealingWorld(); return _worldBombHardener!.MayTarget(target); }
    /// <summary>현재 방향 강화 후보·같은 게임 난수/프레임과 실제 플레어를 실행한다.</summary>
    public void ApplyWorldBombHardener(int parent, int target) { RequireBombHealingWorld(); _worldBombHardener!.Apply(parent, target); }
    /// <summary>같은 Host 자식을 먼저 비운 뒤 Session 소유 주문 참조만 지운다.</summary>
    private void ReleaseBombHealingWorld() { _worldBombHeal = null; _worldBombHardener = null; _worldGunTargetState = null; }
}
