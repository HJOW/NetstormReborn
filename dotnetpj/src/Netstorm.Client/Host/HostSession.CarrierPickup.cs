using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Net;

// RawCampaignSession.cpp의 일반 Pickup을 같은 현재 Source·입력 큐/내용물과 실제 삭제/보충에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>기존 장기 부품을 빌리는 실제 Native 운반체 집기의 Session 대여다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 현재 효과만 호출하는 동일 집기 본체다.</summary>
    private RawCarrierPickup? _worldCarrierPickup;
    /// <summary>같은 현재 헤더/명령/특정 TYPE와 Native NB18 스위치다.</summary>
    private CarrierPickupState? _worldCarrierPickupState;
    /// <summary>준비 전/반납 뒤에는 새 본체를 만들지 않고 거부한다.</summary>
    public RawCarrierPickup WorldCarrierPickup { get { RequireCarrierPickupWorld(); return _worldCarrierPickup!; } }
    /// <summary>현재 헤더/명령의 같은 상태 owner를 빌린다.</summary>
    public CarrierPickupState WorldCarrierPickupState { get { RequireCarrierPickupWorld(); return _worldCarrierPickupState!; } }
    /// <summary>실제 Native 효과/owner와 큐만 결합하며 후보 조회·송신/생성·난수 변경은 실행하지 않는다.</summary>
    public void BuildCarrierPickupWorldDevices(ClientConstructionGlobals owner, InputQueue input)
    {
        ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(input); RequireWorldEffectLifetime();
        if (_worldCarrierPickup is not null) throw new InvalidOperationException("실제 운반체 집기 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("집기의 실제 Native Surface 미연결");
        if (!storage.UsesNativeTransmissionDevices() || !ReferenceEquals(owner, _worldGemOwner) || !owner.MatchesRandom(Game) || !ReferenceEquals(owner.GemReward().Pool, Pool)) throw new ArgumentException("집기의 같은 실제 건설/보상 owner 필요", nameof(owner));
        var forms = _worldContentForms ?? throw new InvalidOperationException("집기의 실제 내용물 정렬/통지 부모 미연결");
        if (!ReferenceEquals(forms, storage.ContentForms())) throw new InvalidOperationException("집기의 같은 장기 Native 내용물 부모 필요");
        RawContainedCreate create = WorldContentCreate; var state = new CarrierPickupState { RefuseHeldPriest = true };
        var body = new RawCarrierPickup(Pool, storage.Types, PriestWorld.Carrier.FinderState,
            () => { RequireCarrierPickupWorld(); return Gameplay.Authority.Boss; },
            () => { RequireCarrierPickupWorld(); return WorldGlobals.MissionPost; }, state, new()
            {
                Candidate = (sid, x, y) => { RequireCarrierPickupWorld(); var found = PathCarrierArrival.PickupCandidate(sid, x, y); return (found.Sid, found.Special); },
                Send = SendWorldCarrierPickupRequest,
                Assertion = line => { RequireCarrierPickupWorld(); throw new InvalidOperationException($"원본Carrier.cpp 포획권한진단 {line}"); },
                Reveal = sid => { RequireCarrierPickupWorld(); return WorldGemReward.Reveal(sid); },
                Queue = (code, target, parent) => { RequireCarrierPickupWorld(); input.PushCommand(code, target, parent); },
                Find = (parent, mask, type, index) => { RequireCarrierPickupWorld(); return PriestWorld.Carrier.FindContained(parent, mask, type, index); },
                AfterDiscard = () => { RequireCarrierPickupWorld(); owner.ReplenishNuggets(); },
                Create = (parent, type, argument, flags, attachFlags, quality) => { RequireCarrierPickupWorld(); return create.Create(parent, type, argument, flags, attachFlags, quality); },
                Destroy = (sid, flags) => { RequireCarrierPickupWorld(); DestroyWorldObject(sid, flags); },
                Detach = (form, flags) => { RequireCarrierPickupWorld(); if (flags != 0) throw new InvalidOperationException("집기 종속 Unpop flags 오류"); forms.Unpop(form); },
                Attach = (form, parent, flags) => { RequireCarrierPickupWorld(); forms.Attach(form, parent, flags); },
            });
        _worldCarrierPickupState = state; _worldCarrierPickup = body;
    }
    /// <summary>현재9번 연결의 실제 Source 수명을 보유하고 기존 가상 송신을 실행한다.</summary>
    private void SendWorldCarrierPickupRequest(int target, ReadOnlyMemory<byte> packet)
    {
        RequireCarrierPickupWorld(); var registry = Connections.Registry; var slots = registry.Cleanup().Transceivers;
        uint token = target >= 0 && target < slots.Length ? slots[target] : 0;
        using NativeBattleSource? source = token == 0 ? null : Connections.PacketSources.Resolve(registry.Node(token))
            ?? throw new InvalidOperationException("집기 실제 요청 Source 수명 미공개");
        _ = registry.SendMutableNative(target, packet.ToArray(), Gameplay.PlayerRecords.Records, _surfaceStorage!.AssertDisplay);
    }
    /// <summary>현재 Session 수명을 확인하고 준비/반납 경계를 지킨다.</summary>
    private void RequireCarrierPickupWorld()
    {
        RequireWorldEffectLifetime(); if (_worldCarrierPickup is null) throw new InvalidOperationException("실제 운반체 집기 미설치");
    }
    /// <summary>같은 현재 후보/권한으로 서버 요청만 보내며 직접 수신을 합성하지 않는다.</summary>
    public void RequestWorldCarrierPickup(int parent) { RequireCarrierPickupWorld(); _worldCarrierPickup!.Request(parent); }
    /// <summary>실제 고정4f 수신이 같은 현재 본체/내용물 생성/삭제에 도달한다.</summary>
    public void ReceiveWorldCarrierPickup(uint owner, uint flags, ReadOnlySpan<byte> packet) { RequireCarrierPickupWorld(); _worldCarrierPickup!.Receive(owner, flags, packet); }
    /// <summary>같은 첫mask1 삭제와 현재 전역 너겟 보충 부모를 실행한다.</summary>
    public void DiscardWorldCarrierContent(int parent) { RequireCarrierPickupWorld(); _worldCarrierPickup!.Discard(parent); }
    /// <summary>Host 자식 정리 뒤 이번 Session의 집기 참조만 반납한다.</summary>
    private void ReleaseCarrierPickupWorld() { _worldCarrierPickup = null; _worldCarrierPickupState = null; }
}
