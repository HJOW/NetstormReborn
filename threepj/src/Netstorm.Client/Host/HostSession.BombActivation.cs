using System.Buffers.Binary;
using Netstorm.Core.Original;

// RawCampaignDevastation.inc의 현재 원격 비용과 실제40BYTE 정기 예약을 같은 Session에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>공통 열여섯 주문의 실제 활성화 수신·예약 수명이다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 실제 부모/TYPE·경제와 같은 예약 본체다.</summary>
    private RawBombActivation? _worldBombActivation;
    /// <summary>원문 new40 성공 뒤 같은 실제 생성/부착까지 보유하는 예약 객체다.</summary>
    private RegularProcess? _reservedWorldBombActivation;
    /// <summary>현재 설치된 본체만 반환하며 조회로 준비하거나 시전하지 않는다.</summary>
    public RawBombActivation WorldBombActivation { get { RequireBombActivationWorld(); return _worldBombActivation!; } }
    /// <summary>현재 비용/SP·공유 정기 부착을 빌리며 게임값/풀을 초기화하지 않는다.</summary>
    public void BuildBombActivationWorldDevices()
    {
        RequireBombTargetsWorld(); if (_worldBombActivation is not null) throw new InvalidOperationException("실제 주문 활성화 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("주문 활성화 실제 Surface 미연결");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("주문 활성화 실제 TYPE 미연결"); RawSquidReward hp = Reward;
        _worldBombActivation = new(Pool, types, () => { RequireBombActivationWorld(); return MissionPlayer.BattleOwner; }, new()
        {
            Cost = kind => { RequireBombActivationWorld(); return hp.TypeCostUnits(kind); },
            Subtract = (owner, amount) => { RequireBombActivationWorld(); hp.AddSp(owner, amount); },
            Assertion = line => { RequireBombActivationWorld(); storage.AssertDisplay("genus & BOMB", @".\Bomb.cpp", line); },
            Allocate = bytes =>
            {
                RequireBombActivationWorld(); if (bytes != 40 || _reservedWorldBombActivation is not null) throw new InvalidOperationException("주문 활성화 실제 Regular 예약 순서 오류");
                try { _reservedWorldBombActivation = new(0, .1f); return true; } catch (OutOfMemoryException) { return false; }
            },
            Construct = (ev, parent, payload) =>
            {
                RequireBombActivationWorld(); RegularProcess process = _reservedWorldBombActivation ?? throw new InvalidOperationException("주문 활성화 실제 Regular 예약 누락");
                if (ev != 0 || payload != .1f) throw new InvalidOperationException("주문 활성화 실제 Regular 인자 불일치");
                _reservedWorldBombActivation = null;
                // 원문은 AddSharedRegular의 별도 깊이 검사 대신61번 일반 Attach 뒤 현재 시각으로 ResetTask한다.
                var attached = (RegularProcess?)PlayerProcesses.Attach(process, 61, parent, 0x50); if (attached is not null) attached.ResetTask(ev, ProcessTime.Value);
            },
        });
    }
    /// <summary>현재 준비와 실제 World 반납 경계를 확인한다.</summary>
    private void RequireBombActivationWorld() { RequireWorldEffectLifetime(); if (_worldBombActivation is null) throw new InvalidOperationException("실제 주문 활성화 미설치"); }
    /// <summary>원문 자연 free/dead 반환은 보존하고 살아 있는 미연결 가상 표를 거부한다.</summary>
    private void CheckWorldBombPacket(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 6) throw new ArgumentException("주문 패킷 부모WORD 부족", nameof(packet)); int parent = BinaryPrimitives.ReadUInt16LittleEndian(packet[4..]); ReadOnlySpan<byte> raw = Pool.Slot(parent);
        if ((raw[11] & 3) == 0 && !IsWorldBombTable(BinaryPrimitives.ReadUInt32LittleEndian(raw))) throw new InvalidOperationException("주문 수신 실제 부모 가상 표 미연결");
    }
    /// <summary>같은 현재 부모를 검사한 뒤 실제 원격 비용/61번 정기 예약을 실행한다.</summary>
    public void ReceiveWorldBombActivation(ReadOnlySpan<byte> packet) { RequireBombActivationWorld(); CheckWorldBombPacket(packet); _worldBombActivation!.Receive(packet); }
    /// <summary>같은 실제 Host 자식 정리 뒤 미소비 예약과 본체 참조만 반납한다.</summary>
    private void ReleaseBombActivationWorld() { _reservedWorldBombActivation?.Dispose(); _reservedWorldBombActivation = null; _worldBombActivation = null; }
}
