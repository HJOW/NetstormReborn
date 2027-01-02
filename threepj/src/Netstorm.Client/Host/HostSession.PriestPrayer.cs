// 고정 0x6d 사제 기도 수신을 같은 실제 풀/TYPE/권한에 연결한다.
using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Net;
// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 0x6d 장치 수명이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>같은 현재 풀/TYPE로 만든 실제 기도 본체다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private RawPriestPrayer? _worldPriestPrayer;

    /// <summary>실제 전송/이동/공유예약/의식/내용물이 준비된 뒤 수신용 장치를 한 번 연결한다.</summary>
    public void BuildPriestPrayerWorldDevices(IReadOnlyList<PriestPrayerType> types, PriestPrayerHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(hooks);
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "기도 장치 설치의 Player 뷰가 반납됨");
        if (_worldPriestPrayer is not null) throw new InvalidOperationException("기도 수신 장치 중복 연결");
        _worldPriestPrayer = new RawPriestPrayer(Pool, types, () => Gameplay.Authority.Boss, hooks);
    }

    /// <summary>같은 실제 본체로 고정 0x6d 수신을 실행한다.</summary>
    public void ReceiveWorldPriestPrayer(ReadOnlyMemory<byte> packet)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "기도 수신의 Player 뷰가 반납됨");
        RawPriestPrayer body = _worldPriestPrayer ?? throw new InvalidOperationException("기도 수신 장치 미연결");
        body.Receive(packet.ToArray());
    }

    /// <summary>같은 실제 본체로 기도 명령을 실행한다.</summary>
    public uint CommandWorldPriestPrayer(int parent, uint code, uint parameter)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "기도 명령의 Player 뷰가 반납됨");
        RawPriestPrayer body = _worldPriestPrayer ?? throw new InvalidOperationException("기도 수신 장치 미연결");
        return body.Command(parent, code, parameter);
    }

    /// <summary>메뉴가 선택한 현재 사제의 기도 명령을 실제 6d 본체로 전달한다.</summary>
    /// <remarks>사용법은 게임 메뉴의 사제 명령 경로에서 호출한다. 원문 CommandPriest와 같은 현재 사제/설치 계약(158·가상표)을 먼저 확인하고 미설치·타입·가상표 불일치는 일반 경로로 대신하지 않고 명시 거부한다. 2026-12-02 H-1f1b21e에서 추가됐다.</remarks>
    public uint CommandWorldPriest(int parent, uint code, uint parameter)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "기도 메뉴 명령의 Player 뷰가 반납됨");
        RawPriestPrayer body = _worldPriestPrayer ?? throw new InvalidOperationException("기도 수신 장치 미연결");
        ReadOnlySpan<byte> raw = Pool.Slot(parent);
        if (raw[10] != 158 || BinaryPrimitives.ReadUInt32LittleEndian(raw) != (Pool.Edition == OriginalEdition.Patch1078 ? 0x0050F210u : 0x005003e0u))
            throw new InvalidOperationException("기도 메뉴 명령의 현재 사제/설치 계약 오류");
        return body.Command(parent, code, parameter);
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 기도 연결을 반납한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void ReleasePriestPrayerWorld() => _worldPriestPrayer = null;

    /// <summary>원문 ConnectPriestPrayer와 같은 실제 기도/이동/내용물/Kernel을 같은 Session에 연결한다.</summary>
    /// <param name="definitions">같은 실제 자산 정의 목록이다. 저장소 Source와 같은 참조여야 한다.</param>
    /// <param name="owner">너겟 보충을 빌릴 같은 장기 건설 owner다.</param>
    /// <remarks>사용법은 Game 준비 단계에서 CarrierDrop 뒤 한 번 호출한다. 188 TYPE 중 70번대 블록에 원문 기도 속성을 보충하며, panic 이동 7종은 실제 경로/난수 장치가 없어 R6 명시 실패로 남긴다. 2026-12-02 H-1f1b21e에서 추가됐다. 2026-12-13 2.031에서 예약·부착을 세션 공용 의식 슬롯 본체에 이었다. 근거: cpppj src/client/RawCampaignPrayer.inc의 reserveShared·addShared 조립이다.</remarks>
    public void InstallNativePriestPrayerDevices(IReadOnlyList<RiftTypeDefinition> definitions, ClientConstructionGlobals owner)
    {
        ArgumentNullException.ThrowIfNull(definitions); ArgumentNullException.ThrowIfNull(owner);
        RequireWorldEffectLifetime(); if (_worldPriestPrayer is not null) throw new InvalidOperationException("기도 수신 장치 중복 연결");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("기도 설치의 실제 Native 저장소 미연결");
        if (!storage.UsesNativeTransmissionDevices() || storage.Source() is not IRawSurfaceSpellAssetSource source || !ReferenceEquals(definitions, source.Definitions)) throw new ArgumentException("기도 설치의 같은 Native TYPE/AST 필요", nameof(definitions));
        if (storage.Types.Count != OriginalConstructors.TypeCount || definitions.Count + 70 > storage.Types.Count) throw new ArgumentException("기도 설치의 실제 188TYPE/정의 범위 오류", nameof(definitions));
        if (!owner.MatchesRandom(Game)) throw new ArgumentException("기도 설치의 같은 실제 Client/건설 owner 필요", nameof(owner));
        var types = new List<PriestPrayerType>(OriginalConstructors.TypeCount);
        // 전체 TYPE 수만큼 빈 기도 속성을 만든다.
        for (int index = 0; index < OriginalConstructors.TypeCount; index++) types.Add(new());
        // 정의 블록마다 기도 시간과 기본 프레임 등 속성을 70번대 TYPE에 채운다.
        for (int block = 0; block < definitions.Count; block++)
        {
            RiftTypeDefinition definition = definitions[block];
            types[70 + block].PrayTime = unchecked((int)(definition.Number("praytime") ?? 0));
            types[70 + block].DefaultFrame = definition.SpecialFrames.DefaultFrame;
        }
        var ritual = new RawPriestRitualActions(Pool, WorldFrames, new()
        {
            SetFrame = (sid, frame, flags) => { RequirePriestPrayerWorld(); FixedPacketNeed(_liveFrame).Set(sid, frame, flags); },
            ReserveShared = () => ReserveRitualRegularBody(),
            AddShared = (sid, ev, payload) => { RequirePriestPrayerWorld(); AddSharedRitualBody(sid, ev, payload); },
        });
        RawContainedCreate content = WorldContentCreate;
        BuildPriestPrayerWorldDevices(types, new()
        {
            HasEvent = (sid, ev) => { RequirePriestPrayerWorld(); return PlayerProcesses.FindEvent(sid, ev) is not null; },
            Direction = sid => { RequirePriestPrayerWorld(); ReadOnlySpan<byte> raw = Pool.Slot(sid); return RawPathAnimation.Direction(WorldFrames[raw[10]], BinaryPrimitives.ReadInt32LittleEndian(raw[36..])); },
            MovementType = type => { RequirePriestPrayerWorld(); return PriestWorld.MovementProcessType(type); },
            Movement = (sid, type, ordinal, remove) => { RequirePriestPrayerWorld(); var lookup = new RawContainedLookup(Pool, (form, flags) => { _ = storage.DestroyAsset(form, flags); }); return lookup.Find(sid, type, ordinal, remove); },
            Request = (target, packet) => { RequirePriestPrayerWorld(); SendWorldPriestPrayerRequest(target, packet); },
            Broadcast = packet => { RequirePriestPrayerWorld(); storage.BroadcastAssetPacket(packet); },
            ReserveShared = () => ReserveRitualRegularBody(),
            AddShared = (sid, ev, payload) => { RequirePriestPrayerWorld(); AddSharedRitualBody(sid, ev, payload); },
            Ritual = (sid, stage) => { RequirePriestPrayerWorld(); ritual.Continue(unchecked((uint)sid), stage); },
            Immobile = sid => { RequirePriestPrayerWorld(); return PriestWorld.PriestState.Immobile(sid); },
            ContainedType = (sid, mask, kind, ordinal) => { RequirePriestPrayerWorld(); int form = PriestWorld.Carrier.FindContained(sid, mask, kind, ordinal); return form == 0 ? 0u : BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(form)[18..]); },
            Discard = sid => { RequirePriestPrayerWorld(); int form = PriestWorld.Carrier.FindContained(sid, 1, 0, 0); if (form == 0) return; uint kind = BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(form)[18..]); DestroyWorldObject(form, 0); if (kind != 168) owner.ReplenishNuggets(); },
            Create = (sid, kind, argument, flags, attachFlags, quality) => { RequirePriestPrayerWorld(); _ = content.Create(sid, kind, argument, flags, attachFlags, quality); },
            SetFrame = (sid, frame, flags) => { RequirePriestPrayerWorld(); FixedPacketNeed(_liveFrame).Set(sid, frame, flags); },
            Panic = sid => RunWorldPriestPanic(sid),
            Parent = (sid, code, parameter) => { RequirePriestPrayerWorld(); return CommandWorldCarrierDrop(sid, code, unchecked((int)parameter)); },
        });
        // 605기도 진행은 같은 실제 본체의 Tick으로 잇고 반납 뒤에는 명시 실패로 돌아간다.
        PriestWorld.PrayerTick = (sid, count, payload) => { RequirePriestPrayerWorld(); return _worldPriestPrayer!.Tick(sid, count, payload); };
    }

    /// <summary>현재 9번 연결의 실제 Source 수명을 보유하고 6d 기도 요청을 송신한다.</summary>
    private void SendWorldPriestPrayerRequest(int target, byte[] packet)
    {
        RequirePriestPrayerWorld(); var registry = Connections.Registry; var slots = registry.Cleanup().Transceivers;
        uint token = target >= 0 && target < slots.Length ? slots[target] : 0;
        using NativeBattleSource? source = token == 0 ? null : Connections.PacketSources.Resolve(registry.Node(token))
            ?? throw new InvalidOperationException("기도 실제 요청 Source 수명 미공개");
        _ = SendMissionRequest(target, packet.ToArray());
    }

    /// <summary>준비 전과 세션 반납 뒤 기도 본체를 거부한다.</summary>
    private void RequirePriestPrayerWorld() { RequireWorldEffectLifetime(); if (_worldPriestPrayer is null) throw new InvalidOperationException("기도 수신 장치 미연결"); }
}
