// 고정 0x54 회수 수신을 같은 실제 풀/TYPE/전역에 연결한다.
using System.Buffers.Binary;
using Netstorm.Core.Original;
namespace Netstorm.Client.Host;

// 0x54 장치 수명이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>같은 현재 풀/TYPE/전역으로 만든 실제 회수 본체다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private RawSalvageCommand? _worldSalvageCommand;

    /// <summary>실제 다이스/안내/송신/환불/삭제가 준비된 뒤 수신용 장치를 한 번 연결한다.</summary>
    public void BuildSalvageCommandWorldDevices(IReadOnlyList<OriginalTypeRecord> types, SalvageCommandState state, SalvageCommandHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "회수 장치 설치의 Player 뷰가 반납됨");
        if (_worldSalvageCommand is not null) throw new InvalidOperationException("회수 수신 장치 중복 연결");
        _worldSalvageCommand = new RawSalvageCommand(Pool, types, state, hooks);
    }

    /// <summary>같은 실제 본체로 고정 0x54 수신을 실행한다.</summary>
    public void ReceiveWorldSalvage(uint sender, ReadOnlyMemory<byte> packet)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "회수 수신의 Player 뷰가 반납됨");
        RawSalvageCommand body = _worldSalvageCommand ?? throw new InvalidOperationException("회수 수신 장치 미연결");
        body.Receive(sender, packet.Span);
    }

    /// <summary>같은 실제 본체로 회수를 요청한다.</summary>
    public void RequestWorldSalvage(uint sid)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "회수 요청의 Player 뷰가 반납됨");
        RawSalvageCommand body = _worldSalvageCommand ?? throw new InvalidOperationException("회수 수신 장치 미연결");
        body.Request(sid);
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 회수 연결을 반납한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void ReleaseSalvageCommandWorld() => _worldSalvageCommand = null;

    /// <summary>같은 실제 장기 전역·보상·수송으로 회수 수신 장치를 제품 미션에 한 번 연결한다. 송신은 호출 시점에 조회한다.</summary>
    /// <param name="types">같은 실제 10.78 TYPE 표다.</param>
    /// <param name="tell">실제 거절 안내다. 게임의 건설 안내를 빌린다.</param>
    /// <remarks>2026-12-16 R6 나머지 조각의 회수 제품 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp ConnectMotion의 salvage.send 호출 시점 조회(CP1467)와 원문 44c2f0 환불·4436f0 수신 순서다. 수신 0x54는 고정 패킷에서, 요청은 AI·사용자 회수에서 같은 본체로 실행한다.</remarks>
    public void BuildProductSalvageCommandWorldDevices(IReadOnlyList<OriginalTypeRecord> types, Action<string> tell)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(tell);
        RequireWorldEffectLifetime();
        if (_worldSalvageCommand is not null) throw new InvalidOperationException("회수 수신 장치 중복 연결");
        var state = new SalvageCommandState
        {
            LocalOwner = () => MissionPlayer.BattleOwner,
            DenySalvage = () => Gameplay.DenySalvageBox.Value,
            Checking = AiChecking,
            Mission = () => WorldGlobals.MissionPost,
            Boss = () => Gameplay.Authority.Boss,
            AltarType = () => GameAux.AltarTypeBox.Value,
            DaisType = () => GameAux.DaisTypeBox.Value,
            NuggetType = () => GameAux.NuggetTypeBox.Value,
        };
        BuildSalvageCommandWorldDevices(types, state, new SalvageCommandHooks
        {
            DaisAt = sid => { RequireSalvageCommandWorld(); ReadOnlySpan<byte> raw = Pool.Slot(sid.Value); float x = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[14..])); float y = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[18..])); return new Sid(unchecked((ushort)FindWorldTypeAt(x, y, GameAux.DaisTypeBox.Value))); },
            Tell = tell,
            Assertion = code => throw new InvalidOperationException($"원본 회수 명령 진단 {code}"),
            Send = (target, packet) => { RequireSalvageCommandWorld(); _ = Connections.Registry.SendMutableNative(target, packet, Gameplay.PlayerRecords.Records, _surfaceStorage!.AssertDisplay); },
            Refund = (sid, owner, full) => { RequireSalvageCommandWorld(); _ = Reward.Refund(unchecked((int)sid.Value), owner, full); },
            Destroy = (sid, flags) => { RequireSalvageCommandWorld(); DestroyWorldObject(unchecked((int)sid.Value), flags); },
        });
    }

    /// <summary>준비 전이나 반납 뒤 보관된 본체가 실제 회수에 다시 진입하지 못하게 한다.</summary>
    private void RequireSalvageCommandWorld()
    {
        RequireWorldEffectLifetime(); if (_worldSalvageCommand is null) throw new InvalidOperationException("회수 수신 장치 미설치");
    }
}
