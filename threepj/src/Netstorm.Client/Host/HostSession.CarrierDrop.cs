using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// Cast/Drop 요청과 메뉴를 같은 현재 내용물·시계·전송에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>원문 요청이 선택한 실제 UI 효과다.</summary>
public sealed record CarrierDropPresentation
{
    /// <summary>실제 비용·화면 위치의 안내 창이다.</summary>
    public Action<int, int, int, uint>? Popup { get; init; }
    /// <summary>현재 실제 선택·강제·활성화다.</summary>
    public Action<uint, uint, uint>? Select { get; init; }
    /// <summary>서버 수신이 현재 실제 입력 큐에 넣는 명령이다.</summary>
    public Action<uint, uint, uint>? Queue { get; init; }
    /// <summary>일반 내용물 배치 뒤 현재 운반체의 실제 회피다.</summary>
    public Action<int, float, int>? Escape { get; init; }
}

/// <summary>현재 Session의 Native 운반물 요청·메뉴 조립이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 실제 풀과 finder의 운반물 요청 본체다.</summary>
    private RawCarrierDrop? _worldCarrierDrop;
    /// <summary>각 진입 접두가 현재 전역을 쓸 상태다.</summary>
    private CarrierDropState? _worldCarrierDropState;
    /// <summary>현재 세션이 준비한 요청 본체를 빌린다.</summary>
    public RawCarrierDrop WorldCarrierDrop { get { RequireCarrierDropWorld(); return _worldCarrierDrop!; } }
    /// <summary>최근 진입 접두의 현재 상태를 빌린다.</summary>
    public CarrierDropState WorldCarrierDropState { get { RequireCarrierDropWorld(); return _worldCarrierDropState!; } }
    /// <summary>기존 Native 집기·공통 명령 및 현재 실제 장치를 조립하며 게임 효과를 실행하지 않는다.</summary>
    public void BuildCarrierDropWorldDevices(CarrierDropPresentation presentation)
    {
        ArgumentNullException.ThrowIfNull(presentation); RequireWorldEffectLifetime(); if (_worldCarrierDrop is not null) throw new InvalidOperationException("실제 Cast/Drop 중복 설치");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("Cast/Drop 실제 Native Surface 미연결");
        if (!storage.UsesNativeTransmissionDevices()) throw new ArgumentException("Cast/Drop Native 전송 장치 필요"); _ = WorldCarrierPickup; _ = WorldObjectCommand;
        var state = new CarrierDropState(); state.Checking.Bind(() => AiChecking.Read());
        var body = new RawCarrierDrop(Pool, storage.Types, PriestWorld.Carrier.FinderState, state, new()
        {
            Immobile = sid => { RequireCarrierDropWorld(); return PriestWorld.PriestState.GroundImmobile(sid); },
            Cost = type => { RequireCarrierDropWorld(); return Reward.TypeCostUnits(type); },
            Afford = cost => { RequireCarrierDropWorld(); return WorldGlobals.Editor != 0 || cost <= BitConverter.UInt32BitsToSingle(Sp.Get(MissionPlayer.BattleOwner)); },
            Subtract = (owner, amount) => { RequireCarrierDropWorld(); Reward.AddSp(owner, amount); },
            Project = point => { RequireCarrierDropWorld(); ScreenPoint result = RawCameraView.Project(Gameplay.Camera.Snapshot, point.X, point.Y); return (result.X, result.Y); },
            Popup = (cost, point, reference) => { RequireCarrierDropWorld(); (presentation.Popup ?? throw new InvalidOperationException("Cast/Drop 실제 비용 창 미연결"))(cost, point.X, point.Y, reference); },
            Regular = (sid, delay) => { RequireCarrierDropWorld(); _ = PlayerProcesses.AddSharedRegular(sid, 0x493, delay); },
            Attached = VisitWorldCarrierProcesses,
            Notify = (form, ev, info, value) => { RequireCarrierDropWorld(); (PlayerProcesses.FromForm(form) ?? throw new InvalidOperationException("Cast/Drop 현재 프로세스 누락")).Notify(ev, info, value); },
            Select = (sid, force, activate) => { RequireCarrierDropWorld(); (presentation.Select ?? throw new InvalidOperationException("Cast/Drop 실제 선택 미연결"))(sid, force, activate); },
            Send = SendWorldCarrierPickupRequest,
            Pickup = RequestWorldCarrierPickup,
            BaseMenu = (parent, code, _) => { RequireCarrierDropWorld(); return WorldObjectCommand.Command(parent, code); },
            Assertion = line => { RequireCarrierDropWorld(); storage.AssertDisplay(line == 0x4cf ? "server" : "type", @".\Carrier.cpp", line); },
            DropPoint = FindWorldCarrierDropPoint,
            Queue = (command, type, flags) => { RequireCarrierDropWorld(); (presentation.Queue ?? throw new InvalidOperationException("Cast/Drop 실제 입력 큐 미연결"))(command, type, flags); },
            BadOwner = (type, owner) => { RequireCarrierDropWorld(); WorldConstructionPlace.Refund(type, owner); },
            Money = owner => { RequireCarrierDropWorld(); return BitConverter.UInt32BitsToSingle(Sp.Get(owner)); },
            Refund = (type, owner, point, argument, direction) => { RequireCarrierDropWorld(); WorldConstructionPlace.ChargeShortfall(type, owner, point.X, point.Y, argument, direction); },
            Movement = type => { RequireCarrierDropWorld(); return PriestWorld.MovementProcessType(type); },
            RemoveMovement = (parent, type, ordinal, remove) => { RequireCarrierDropWorld(); var lookup = new RawContainedLookup(Pool, (sid, flags) => { _ = storage.DestroyAsset(sid, flags); }); _ = lookup.Find(parent, type, ordinal, remove != 0); },
            Detach = (sid, flags) => { RequireCarrierDropWorld(); UnpopWorldObject(sid, flags); },
            Unpop = (sid, flags) => { RequireCarrierDropWorld(); RepopWorldObject(sid, flags); },
            Destroy = (sid, flags) => { RequireCarrierDropWorld(); _ = storage.DestroyAsset(sid, flags); },
            Create = (type, flags) => { RequireCarrierDropWorld(); return storage.CreateAsset(type, flags); },
            Owner = (sid, owner) => { RequireCarrierDropWorld(); SetWorldObjectOwner(sid, owner); },
            Argument = (sid, value) => { RequireCarrierDropWorld(); BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes(sid)[12..], unchecked((ushort)value)); },
            Pop = (sid, point, flags) => { RequireCarrierDropWorld(); PopWorldObject(sid, point.X, point.Y, flags); },
            Activate = (_, _, packet) => { RequireCarrierDropWorld(); ReceiveWorldBombActivation(packet.Span); },
            Broadcast = packet => { RequireCarrierDropWorld(); storage.BroadcastAssetPacket(packet.ToArray()); },
            Place = (type, point, owner, argument, direction, flags, time, quality) =>
            {
                RequireCarrierDropWorld(); ulong bits = BitConverter.DoubleToUInt64Bits(time);
                return RequestWorldConstruction(new(type, point.X, point.Y, owner, argument, direction, flags, unchecked((uint)bits), unchecked((uint)(bits >> 32)), quality));
            },
            Standing = sid => { RequireCarrierDropWorld(); uint owner = Pool.Slot(sid)[34]; if (owner >= 9) throw new ArgumentOutOfRangeException(nameof(sid), "Cast/Drop 현재 Player 범위"); return owner != 0 && BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan((int)owner * 180 + 0xb0)) != 0; },
            Escape = (sid, delay, ev) => { RequireCarrierDropWorld(); (presentation.Escape ?? throw new InvalidOperationException("Cast/Drop 실제 회피 미연결"))(sid, delay, ev); },
        });
        _worldCarrierDropState = state; _worldCarrierDrop = body;
    }
    /// <summary>현재 Form 체인의 다음 SID를 통지 전에 보존하고 손상된 순환을 거부한다.</summary>
    private void VisitWorldCarrierProcesses(int parent, Action<int> visit)
    {
        RequireCarrierDropWorld(); ArgumentNullException.ThrowIfNull(visit); int current = BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(parent)[6..]); var seen = new bool[Pool.Capacity];
        // 실제 다음 연결을 효과 전에 보존하고 프로세스 TYPE만 방문한다.
        while (current != 0)
        {
            if ((uint)current >= (uint)seen.Length || seen[current]) throw new InvalidOperationException("Cast/Drop 부착 체인 손상"); seen[current] = true; ReadOnlySpan<byte> raw = Pool.Slot(current); int next = BinaryPrimitives.ReadUInt16LittleEndian(raw[4..]); if (raw[10] < 70) visit(current); current = next;
        }
    }
    /// <summary>각 진입 직전에 같은 Player·권한·지도와 타입 개수를 현재 값으로 갱신한다.</summary>
    private void PrepareCarrierDropWorld()
    {
        RequireCarrierDropWorld(); CarrierDropState state = _worldCarrierDropState!; state.LocalOwner = MissionPlayer.BattleOwner; state.Server = Gameplay.Authority.Server ? 1u : 0u; state.NumTypes = (uint)_surfaceStorage!.Types.Count; state.MapLimit = Gameplay.WorldCells.Value;
    }
    /// <summary>같은 현재 내용물의 실제 9바이트 요청을 서버 Source에 보낸다.</summary>
    public void RequestWorldCarrierDrop(int parent, int content = 0) { PrepareCarrierDropWorld(); _worldCarrierDrop!.Request(parent, content); }
    /// <summary>현재 소유자에 맞는 메뉴와 공통 부모 명령을 실행한다.</summary>
    public uint CommandWorldCarrierDrop(int parent, uint code, int listParent) { PrepareCarrierDropWorld(); return _worldCarrierDrop!.Command(parent, code, listParent); }
    /// <summary>현재 권한·지도 접두 뒤 실제 서버 수신을 실행한다.</summary>
    public void ReceiveWorldCarrierDrop(uint sender, ReadOnlySpan<byte> packet) { PrepareCarrierDropWorld(); _worldCarrierDrop!.Receive(sender, packet); }
    /// <summary>준비 전이나 반납 뒤 현재 세션을 빌리지 못하게 한다.</summary>
    private void RequireCarrierDropWorld() { RequireWorldEffectLifetime(); if (_worldCarrierDrop is null) throw new InvalidOperationException("실제 Cast/Drop 미설치"); }
    /// <summary>Host 자식 반납 뒤 현재 요청 본체와 상태를 지운다.</summary>
    private void ReleaseCarrierDropWorld() { _worldCarrierDrop = null; _worldCarrierDropState = null; }
}
