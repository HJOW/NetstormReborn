using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Assets;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 정적 원본83VT와 실제 일반/사제/특수 본체를 사용하는 두 피해 경로를 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 표/owner 읽기 순서와 외곽 사제/제단 관문의 캠페인 분배 계약이다.</summary>
public sealed class CampaignDamageDispatchTests
{
    /// <summary>같은 실제 물리와 기존 피격 본체를 공유하는 독립 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>일반 피해/사제/분배가 같은 슬롯을 읽고 쓴다.</summary>
        public RawSidPool Pool { get; } = new(24000, false);
        /// <summary>실제 현재188TYPE의 HP·비행 속성이다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord { Flags1 = OriginalTypeRecord.HasHitPoints }).ToArray();
        /// <summary>제단 관문은 호출마다 현재 raw 프레임과 같은 Run을 읽는다.</summary>
        public RiftTypeFrames[] Frames { get; } = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([new((byte)'A', 0, 0, 0)])).ToArray();
        /// <summary>레벨 보정을 명시 비활성화한 같은 일반 피해 상태다.</summary>
        public DamageableHitState State { get; } = new() { Server = false, LocalOwner = 0, Levels = new() { LevelCorrectionDisabled = true } };
        /// <summary>같은 실제 일반 피격 본체다.</summary>
        public RawDamageableHit General { get; }
        /// <summary>같은 실제 사제 피격 본체다.</summary>
        public RawPriestDamage Priest { get; }
        /// <summary>선택된 경계만 현재 인수/순서로 기록한다.</summary>
        public List<string> Calls { get; } = [];
        /// <summary>현재 건설 조회의 실제 역할을 바꿀 수 있는 입력이다.</summary>
        public uint ConstructionType { get; set; } = 30;
        /// <summary>현재 첫 건설 Form의 조회 반환이다.</summary>
        public int ConstructionForm { get; set; }
        /// <summary>최종 같은 본체를 사용하는 캠페인 분배다.</summary>
        public RawCampaignHitBindings Dispatch { get; }
        /// <summary>실제 client 영역을 확보하고 같은 기본/방향 방어·일반/사제 몸체를 조립한다.</summary>
        public Scene()
        {
            // 관측 대상/공격자/건설 Form까지 같은 실제 영역에서 확보한다.
            for (int sid = 5; sid <= 70; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
            var hooks = RawSquidDefense.MakeHooks(Pool, CampaignDamageVtables.Defenses, new()
            {
                RejectDamage = (victim, attacker) => RawSpecialDamage.WindTowerDefense(Pool, Types, Frames, victim, attacker),
                OwnerDamageNotice = (owner, victim, attacker) => Calls.Add($"N:{owner}:{victim}:{attacker}"),
                Refresh = sid => Calls.Add($"R:{sid}"), Destroy = (sid, flags) => Calls.Add($"D:{sid}:{flags}"),
            });
            General = new(Pool, Types, State, hooks);
            var priestFrames = Enumerable.Range(0, 188).Select(_ => (IReadOnlyList<FrameCode>)new FrameCode[] { new('A', '\0', 0, 0) }).ToArray();
            Priest = new(Pool, Types, priestFrames, new() { Boss = false, LevelCorrectionDisabled = true }, new()
            {
                HasRegenEvent = _ => false,
                SetHitPoints = (sid, value) => BinaryPrimitives.WriteInt32LittleEndian(Pool.AllocatedBytes(sid)[26..], value),
                OwnerDamageNotice = (owner, sid, attacker) => Calls.Add($"P:{owner}:{sid}:{attacker}"),
                DamageableRefresh = sid => Calls.Add($"PR:{sid}"),
            });
            Dispatch = new(Pool, Types, Frames, General, Priest, new()
            {
                ConstructionType = () => ConstructionType,
                Find = (sid, type, index, remove) => { Calls.Add($"F:{sid}:{type}:{index}:{remove}"); return ConstructionForm; },
                ResetEnd = (sid, amount) => Calls.Add($"C:{sid}:{amount}"), Refresh = sid => Calls.Add($"VR:{sid}"),
                General = (_, _, _, _) => throw new IOException("일반 피해는 실제 같은 본체로 재연결해야 함"),
            });
            Target(); Span<byte> attacker = Pool.AllocatedBytes(60); attacker.Clear(); attacker[10] = 128; attacker[34] = 3;
        }
        /// <summary>선택한 현재 VT/TYPE와 살아 있는 HP100의 독립 입력으로 되돌린다.</summary>
        public void Target(uint table = 0x50bad0, byte type = 131)
        {
            Span<byte> raw = Pool.AllocatedBytes(50); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, table); raw[10] = type; raw[34] = 1; BinaryPrimitives.WriteInt32LittleEndian(raw[26..], 100); Calls.Clear();
        }
        /// <summary>같은 실제 표적의 현재 HP를 읽는다.</summary>
        public int Health => BinaryPrimitives.ReadInt32LittleEndian(Pool.Slot(50)[26..]);
    }

    /// <summary>REA 초기화 메모리와 원본 파일에서 읽은83행/166DWORD를 이식 대응표와 대조한다.</summary>
    [Fact]
    public void All83CurrentTablesMatchProtectedPeStaticBytes()
    {
        var hits = CampaignDamageVtables.Hits.ToArray().ToDictionary(row => row.Vtable, row => row.Address); var defenses = CampaignDamageVtables.Defenses.ToArray().ToDictionary(row => row.Vtable, row => row.Address); Assert.Equal(83, hits.Count); Assert.Equal(83, defenses.Count); int count = 0;
        // 값은 구현에서 계산하지 않고 보호 PE의 동결 정적 관측에서 읽는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "campaign-damage-vtables-pe.tsv")).Where(line => line.Length > 0 && line[0] != '#'))
        {
            uint[] row = line.Split('\t').Select(value => uint.Parse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray(); Assert.Equal(3, row.Length); Assert.Equal(row[1], hits[row[0]]); Assert.Equal(row[2], defenses[row[0]]); count++;
        }
        Assert.Equal(83, count); Assert.Equal(82, defenses.Values.Count(address => address == 0x43d9b0)); Assert.Equal(0x448b70u, hits[0x5076b8]); Assert.Equal(0x44c8e0u, hits[0x507950]);
    }
    /// <summary>기본/일반 몸체는 같은 실제 HP를 쓰고 일반에서만 연소를 갱신하며 서버 사망 반환을 보존한다.</summary>
    [Fact]
    public void GeneralAndBaseReturnActualHealthAndDeath()
    {
        var scene = new Scene(); scene.Target(0x501dd0, 74); Assert.Equal(1u, scene.Dispatch.DamageResult(50, 10, 60)); Assert.Equal(90, scene.Health); Assert.Equal(new[] { "N:1:50:60" }, scene.Calls);
        scene.Target(); Assert.Equal(1u, scene.Dispatch.DamageResult(50, 10, 60)); Assert.Equal(90, scene.Health); Assert.Equal(new[] { "N:1:50:60", "R:50" }, scene.Calls);
        scene.Target(); scene.State.Server = true; Assert.Equal(0u, scene.Dispatch.DamageResult(50, 1000, 60)); Assert.Equal(50, scene.State.KilledVictim); Assert.Equal(3u, scene.State.KillerOwner); Assert.Equal(new[] { "D:50:1245184" }, scene.Calls);
    }
    /// <summary>총기 외곽 TYPE158과 반환형 현재VT 선택을 통합하지 않고 원문 두 경로의 차이를 보존한다.</summary>
    [Fact]
    public void PriestTypeWrapperAndReturnVtableRemainSeparate()
    {
        var scene = new Scene(); var hooks = scene.Dispatch.DamageHooks(new()); scene.Target(0x501dd0, 158); hooks.Damage!(50, 10, 7, 60); Assert.Equal(90, scene.Health); Assert.Equal(new[] { "P:1:50:60", "PR:50" }, scene.Calls);
        scene.Target(0x501dd0, 158); Assert.Equal(1u, scene.Dispatch.DamageResult(50, 10, 60)); Assert.Equal(new[] { "N:1:50:60" }, scene.Calls);
        scene.Target(0x50f210, 131); Assert.Throws<InvalidOperationException>(() => hooks.Damage!(50, 10, 3, 60)); Assert.Equal(100, scene.Health); Assert.Equal(1u, scene.Dispatch.DamageResult(50, 10, 60)); Assert.Equal(new[] { "P:1:50:60", "PR:50" }, scene.Calls);
    }
    /// <summary>건설 중 신전은 같은 현재Form/지연을 사용하고 완공 뒤 같은 실제 일반 피격을 호출한다.</summary>
    [Theory]
    [InlineData(0x5196f0u)]
    [InlineData(0x5197a8u)]
    [InlineData(0x519860u)]
    [InlineData(0x519918u)]
    public void AllFourVortexTablesUseActualSharedBodies(uint table)
    {
        var scene = new Scene(); scene.Target(table, 124); scene.Pool.AllocatedBytes(50)[40] = 1; Assert.Equal(1u, scene.Dispatch.DamageResult(50, -3, 60)); Assert.Equal(100, scene.Health); Assert.Equal(new[] { "F:50:30:0:False" }, scene.Calls);
        scene.Calls.Clear(); scene.ConstructionType = 99; scene.ConstructionForm = 70; scene.Dispatch.DamageHooks(new()).Damage!(50, -3, 3, 60); Assert.Equal(new[] { "F:50:99:0:False", "C:70:4294967293", "VR:50" }, scene.Calls);
        scene.Target(table, 124); Assert.Equal(1u, scene.Dispatch.DamageResult(50, 10, 60)); Assert.Equal(90, scene.Health); Assert.Equal(new[] { "N:1:50:60", "R:50" }, scene.Calls);
    }
    /// <summary>불워크는 현재 공격자 비행 속성에서 두 경로 모두 거부하고 나머지는 같은 일반 HP를 갱신한다.</summary>
    [Fact]
    public void BulwarkBothPathsPreserveFlyingGate()
    {
        var scene = new Scene(); scene.Target(0x50ea08, 79); scene.Types[128].Flags2 = 0x100000; Assert.Equal(0u, scene.Dispatch.DamageResult(50, 10, 60)); scene.Dispatch.DamageHooks(new()).Damage!(50, 10, 3, 60); Assert.Equal(100, scene.Health); Assert.Empty(scene.Calls);
        scene.Types[128].Flags2 = 0x20000; Assert.Equal(1u, scene.Dispatch.DamageResult(50, 10, 60)); Assert.Equal(90, scene.Health); Assert.Equal(new[] { "N:1:50:60", "R:50" }, scene.Calls);
    }
    /// <summary>제단의L/M만 피해를 무시하고 다이스의 다른 실제 가상98은 일반 피격을 유지한다.</summary>
    [Fact]
    public void AltarInvisibleAndSacrificeFramesDoNotMaskDaisBody()
    {
        var scene = new Scene(); scene.Target(0x5076b8, 164); scene.Frames[164] = new([new((byte)'L', 0, 0, 0)]); Assert.Equal(1u, scene.Dispatch.DamageResult(50, 10, 60)); Assert.Equal(100, scene.Health); Assert.Empty(scene.Calls);
        scene.Frames[164] = new([new((byte)'M', 0, 0, 0)]); scene.Dispatch.DamageHooks(new()).Damage!(50, 10, 3, 65535); Assert.Equal(100, scene.Health); Assert.Throws<ArgumentOutOfRangeException>(() => scene.Dispatch.DamageResult(50, 10, 65535));
        scene.Target(0x507950, 164); Assert.Equal(1u, scene.Dispatch.DamageResult(50, 10, 60)); Assert.Equal(90, scene.Health);
        scene.Target(0x5076b8, 164); scene.Frames[164] = new([new((byte)'A', 0, 0, 0)]); Assert.Equal(1u, scene.Dispatch.DamageResult(50, 10, 60)); Assert.Equal(90, scene.Health);
    }
    /// <summary>현재 source owner 읽기는 미지원VT 거부보다 앞서며0공격자도 현재 물리 슬롯을 읽는다.</summary>
    [Fact]
    public void ReturnReadsSourceOwnerBeforeUnsupportedVtable()
    {
        var scene = new Scene(); scene.Target(0xdead1234); Assert.Throws<ArgumentOutOfRangeException>(() => scene.Dispatch.DamageResult(50, 10, 65535)); Assert.Throws<InvalidOperationException>(() => scene.Dispatch.DamageResult(50, 10, 60));
        scene.Target(); scene.State.Server = true; Assert.Equal(0u, scene.Dispatch.DamageResult(50, 1000, 0)); Assert.Equal(0u, scene.State.KillerOwner); Assert.Equal(new[] { "D:50:1048576" }, scene.Calls);
    }
    /// <summary>총기 함수 값/다른 효과는 복사하고 미지원 실제 VT만 원래 피해 callback으로 넘긴다.</summary>
    [Fact]
    public void GunHookCopiesCurrentCallbacksAndKeepsExplicitFallback()
    {
        var scene = new Scene(); scene.Target(0xdead1234); int called = 0; var original = new GunHitHooks { Damage = (sid, amount, owner, attacker) => { Assert.Equal(50, sid); Assert.Equal(int.MinValue, amount); Assert.Equal(200, owner); Assert.Equal(65535, attacker); called++; }, NotifySurface = _ => { }, ApplyOverride = (_, _, _) => true };
        var result = scene.Dispatch.DamageHooks(original); Assert.Same(original.NotifySurface, result.NotifySurface); Assert.Same(original.ApplyOverride, result.ApplyOverride); original.Damage = (_, _, _, _) => throw new IOException("교체한 원래 함수"); result.Damage!(50, int.MinValue, 200, 65535); Assert.Equal(1, called); Assert.Equal(100, scene.Health);
        Assert.Throws<InvalidOperationException>(() => scene.Dispatch.DamageHooks(new()).Damage!(50, 1, 1, 60));
    }
    /// <summary>다른 풀/물리표를 거부하고 같은 모듈 조립 자체는 HP/현재 게임 상태를 초기화하지 않는다.</summary>
    [Fact]
    public void ConstructorRequiresActualSamePoolWithoutResettingState()
    {
        var first = new Scene(); var second = new Scene(); byte[] before = first.Pool.Bytes.ToArray(); Assert.Throws<ArgumentException>(() => new RawCampaignHitBindings(first.Pool, first.Types, first.Frames, second.General, first.Priest, new())); Assert.Throws<ArgumentException>(() => new RawCampaignHitBindings(first.Pool, first.Types, first.Frames, first.General, second.Priest, new())); Assert.Throws<ArgumentException>(() => new RawCampaignHitBindings(first.Pool, first.Types[..187], first.Frames, first.General, first.Priest, new()));
        _ = new RawCampaignHitBindings(first.Pool, first.Types, first.Frames, first.General, first.Priest, new()); Assert.Equal(before, first.Pool.Bytes.ToArray()); Assert.Equal(100, first.Health);
    }
}
