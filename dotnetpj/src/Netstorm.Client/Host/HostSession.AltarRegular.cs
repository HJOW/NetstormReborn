using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 제단 정기 사건을 같은 월드의 조회·프레임·난수·Host에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>제단 20~24와 Damageable 정기를 현재 세션 사슬에서 분배한다.</summary>
public sealed partial class HostSession
{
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
            Release = _ => throw new InvalidOperationException("제단 실제 사제 해방 본체 미연결(R6)"),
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
