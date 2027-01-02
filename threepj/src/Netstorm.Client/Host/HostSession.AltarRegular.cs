using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 제단 정기 사건을 같은 월드의 조회·프레임·난수·Host에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>제단 20~24와 Damageable 정기를 현재 세션 사슬에서 분배한다.</summary>
public sealed partial class HostSession
{
    /// <summary>제단 해방이 같은 미션 음향 재생기에 보내는 전역 재생 장치다.</summary>
    private Action<string, uint, uint, uint, uint, uint>? _altarGlobalSound;

    /// <summary>실제 미션의 제단 전역 음향 장치를 한 번 연결한다.</summary>
    public void BindAltarGlobalSound(Action<string, uint, uint, uint, uint, uint> sound)
    {
        ArgumentNullException.ThrowIfNull(sound);
        if (_altarGlobalSound is not null) throw new InvalidOperationException("제단 전역 음향 중복 연결");
        _altarGlobalSound = sound;
    }

    /// <summary>현재 타입과 원본 프레임 필드에서 제단 또는 다이스의 방향을 읽는다.</summary>
    private int AltarCurrentDirection(int sid)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid);
        int type = raw[10];
        if (type >= WorldFrames.Length) throw new ArgumentOutOfRangeException(nameof(sid), "제단 해방 현재 TYPE 범위");
        int frame = Pool.Edition == OriginalEdition.Patch1078 ? BinaryPrimitives.ReadInt32LittleEndian(raw[36..]) : raw[34];
        return RawPathAnimation.Direction(WorldFrames[type], frame);
    }

    /// <summary>현재 제단의 P 프레임을 표시 통지 없이 판본별 원시 필드에 쓴다.</summary>
    private void WriteAltarPlainP(int sid)
    {
        Span<byte> raw = Pool.Edition == OriginalEdition.Patch1078 ? Pool.RawSlot(sid) : Pool.AllocatedBytes(sid);
        int type = raw[10];
        if (type >= WorldFrames.Length) throw new ArgumentOutOfRangeException(nameof(sid), "제단 해방 현재 프레임 TYPE 범위");
        int first = WorldFrames[type].Run((byte)'P').First;
        if (Pool.Edition == OriginalEdition.Patch1078) BinaryPrimitives.WriteInt32LittleEndian(raw[36..], first);
        else raw[34] = unchecked((byte)first);
    }

    /// <summary>실제 제단 해방 부모와 사제 생성·공간·회피·음향을 같은 현재 월드에 연결한다.</summary>
    private void ReleaseAltarPriest(int altar)
    {
        RequireWorldEffectLifetime();
        RawDaisRegular dais = _daisRegular ?? throw new InvalidOperationException("제단 해방 다이스 미연결");
        var parent = new AltarReleaseParentHooks
        {
            FindDais = dais.FindDaisAt, Direction = AltarCurrentDirection,
            Assertion = (expression, _, line) => _aiRuntimeDiagnostics.Add("altar:" + line + ":" + expression),
            Valid = sid => sid > 0 && sid < Pool.Capacity,
            Release = sid => RawAltarPriestRelease.Run(Pool, sid, AiChecking, new()
            {
                FindAltar = dais.FindAltarAt, Direction = AltarCurrentDirection,
                Assertion = (expression, _, line) => _aiRuntimeDiagnostics.Add("altar:" + line + ":" + expression),
                Boss = () => Gameplay.Authority.Boss,
                CapturedPriest = current =>
                {
                    uint type = GameAux.PriestTypeBox.Value;
                    if (type == 0) throw new InvalidOperationException("제단 사제 종류 0은 일반 wildcard가 아니다");
                    return PriestWorld.Carrier.FindContained(current, 0, GameAux.PriestTypeBox.Value, 0, false);
                },
                PriestType = () => GameAux.PriestTypeBox.Value, BridgeType = () => BridgeState.BridgeType,
                NotifySurface = current => (_fortBuilding ?? throw new InvalidOperationException("제단 해방 표면 통지 미연결")).NotifySurface(current),
                Create = (type, flags) => (_terrainFactory ?? throw new InvalidOperationException("제단 해방 공장 미연결")).Create(type, (SidAllocation)flags),
                SetOwner = SetWorldObjectOwner,
                Center = current => (_islandNeighbors ?? throw new InvalidOperationException("제단 해방 발자국 미연결")).Center(current),
                Pop = PopWorldObject, EscapeEffect = (current, distance, ev) => { _ = EscapeWorldCarrier(current, distance, ev); },
                Destroy = DestroyWorldObject,
                PlayGlobal = (name, loop, volume, pan, priority, limit) =>
                    (_altarGlobalSound ?? throw new InvalidOperationException("제단 실제 전역 음향 미연결"))(name, loop, volume, pan, priority, limit),
                LocalOwner = () => MissionPlayer.BattleOwner,
                FindStrongOwnedPriest = TempleRitual.FindStrongOwnedPriest,
                StopPriestRitual = dais.StopPriestRitual,
            }),
            Unpop = UnpopWorldObject, PlainP = WriteAltarPlainP, Repop = RepopWorldObject,
        };
        if (Pool.Edition != OriginalEdition.Patch1078) throw new InvalidOperationException("제단 해방 부모 제품 연결은 패치판 전용");
        RawAltarReleaseParent.Run(altar, AiChecking, parent);
    }

    /// <summary>원본 정수 난수 범위에서 한 번 소비하며 DWORD 감김을 보존한다.</summary>
    private int AltarRandomInt(int low, int high)
        => unchecked((int)(unchecked((uint)low) + Game.Next(unchecked((uint)high - (uint)low))));

    /// <summary>원본 단정도 범위 난수를 같은 게임 난수에서 한 번 소비한다.</summary>
    private float AltarRandomFloat(float low, float high)
        => (float)(Game.Next(65536) * (1.0 / 65536.0) * Math.Abs((double)high - low) + low);

    /// <summary>제단 이탈의 처음 세 프레임과 이후 버리는 난수 소비를 원본 순서로 실행한다.</summary>
    private void AltarEscapeFrame(int dais, uint count, Func<int, uint> virtualCount, SquidFrame frames)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(dais);
        int type = raw[10];
        if (type >= WorldFrames.Length) throw new ArgumentOutOfRangeException(nameof(dais), "다이스 이탈 현재 TYPE 범위");
        int frame = Pool.Edition == OriginalEdition.Patch1078 ? BinaryPrimitives.ReadInt32LittleEndian(raw[36..]) : raw[34];
        int direction = RawPathAnimation.Direction(WorldFrames[type], frame);
        if (count < 3)
        {
            if (count == 0)
            {
                direction = unchecked((int)(14u - virtualCount(dais)));
                if (direction < 0 || direction > 15) throw new ArgumentOutOfRangeException(nameof(dais), "다이스 이탈 현재 Count 범위");
            }
            frames.Set(dais, unchecked(WorldFrames[type].Run((byte)('A' + direction)).First + (int)count), 0);
            return;
        }
        int length = WorldFrames[type].Run(unchecked((byte)('A' + direction))).Count;
        _ = AltarRandomInt(3000, unchecked(length * 1000));
    }

    /// <summary>제단 가상표만 같은 현재 정기 본체로 보내고 나머지 기존 사슬은 보존한다.</summary>
    private void ConnectAltarRegularWorld(AltarSacrificeState state, Func<int, uint> virtualCount)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(virtualCount);
        RawDaisRegular dais = _daisRegular ?? throw new InvalidOperationException("제단 정기의 다이스 조회 미연결");
        SquidFrame frames = _terrainFrames ?? throw new InvalidOperationException("제단 정기의 프레임 미연결");
        var advance = new RawFrameAdvance(Pool, WorldFrames, frames);
        RegularHandler previous = WorldRegularForComposition() ?? throw new InvalidOperationException("제단 외 기존 정기 사슬 미연결");
        var hooks = new AltarRegularHooks
        {
            Dais = dais.FindDaisAt,
            Priest = parent =>
            {
                uint type = GameAux.PriestTypeBox.Value;
                if (type == 0) throw new InvalidOperationException("제단 사제 종류 0은 일반 wildcard가 아니다");
                return PriestWorld.Carrier.FindContained(parent, 0, type, 0, false);
            },
            Boss = () => Gameplay.Authority.Boss,
            Alliance = (original, owner) => original <= 8 && owner <= 8
                ? unchecked((int)Alliances[owner * 9 + original]) : throw new ArgumentOutOfRangeException(nameof(original), "제단 현재 동맹 범위"),
            Release = ReleaseAltarPriest,
            RemoveAnimation = EmitDamageableExplosion,
            EscapeFrame = (sid, count) => AltarEscapeFrame(sid, count, virtualCount, frames),
            Destroy = DestroyWorldObject,
            Advance = (sid, delta, flags) => advance.Advance(sid, delta, flags),
            Frame = (sid, frame, flags) => frames.Set(sid, frame, flags),
            ReserveShared = ReserveDaisRitual,
            AddShared = AddDaisRitual,
            RandomInt = AltarRandomInt,
            RandomFloat = AltarRandomFloat,
            Sound = PlayDaisSoundAt,
            Damageable = (sid, ev, count, payload) => (_daisAssetRegular ?? throw new InvalidOperationException("제단 Damageable 본체 미연결")).DamageableHandle(sid, ev, count, payload),
        };
        SetWorldRegularForComposition((sid, ev, count, payload) =>
        {
            RequireWorldEffectLifetime();
            if (BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)) == 0x005076b8u)
                return RawRitualRegular.RunAltarRegular(Pool, WorldFrames, sid, ev, count, payload, state, hooks);
            return previous(sid, ev, count, payload);
        });
    }
}
