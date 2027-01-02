using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Netstorm.Core.Original;

// 현재 Core/기술/다이스와 같은 난수·seed를 원문 CoreData/Money 저장에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 Player/Pool/장기 난수를 사용하는 경제 저장 장치다.</summary>
public sealed partial class NativeFortSnapshot
{
    /// <summary>CPP와 같은50바이트 상대 주소 식별값이다. 별도 할당이나 객체를 만들지 않는다.</summary>
    private const uint CorePoolAddress = 0x12000000u;

    /// <summary>현재 known0이면0, 그 밖에는 현재 battle owner의 Player+9c를 원래 위치에서 읽는다.</summary>
    private uint CurrentTechnology()
    {
        if (Surface.Gameplay.Player.PlayerKnown == 0) return 0;
        uint owner = Surface.Gameplay.Player.BattleOwner;
        return BinaryPrimitives.ReadUInt32LittleEndian(Surface.Gameplay.PlayerRecords.Records.Span.Slice(checked((int)owner * 180 + 0x9c), 4));
    }
    /// <summary>현재 Pool의 같은 전체 배열을 빌리며 복사/새 슬롯을 공급하지 않는다.</summary>
    private PlayerCoreRefreshPool CorePool()
    {
        RawSidPool pool = Surface.Storage.Pool;
        if (!MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)pool.PhysicalMemory, out ArraySegment<byte> bytes)
            || bytes.Offset != 0 || bytes.Array is null || bytes.Count != bytes.Array.Length)
            throw new InvalidOperationException("Native Core 갱신의 실제 Pool 배열 정체성 부족");
        return new() { Bytes = bytes.Array, Address = CorePoolAddress, Capacity = checked((uint)pool.Capacity) };
    }
    /// <summary>전달된 실제 객체 주소/같은50바이트 수명을 검증한 뒤 현재 가상80을 조회한다.</summary>
    private int CoreLevel(PlayerCoreRefreshForm form)
    {
        if (form.Address < CorePoolAddress || (form.Address - CorePoolAddress) % 50 != 0)
            throw new ArgumentOutOfRangeException(nameof(form), "Native Core 가상 조회의 실제 주소 범위 부족");
        uint number = (form.Address - CorePoolAddress) / 50;
        int sid = Sid(number);
        if (form.Bytes.Length != 50 || !form.Bytes.Equals(Surface.Storage.Pool.PhysicalMemory.Slice(checked(sid * 50), 50)))
            throw new InvalidOperationException("Native Core 가상 조회의 같은 객체 정체성 부족");
        return unchecked((int)new NativeFortSaveVirtual(Surface).Level(number));
    }
    /// <summary>0044fc00의 기술 bit 재계산과 현재 자기 다이스 count 하한을 같은 Core 뷰에 갱신한다.</summary>
    private void RefreshCore()
    {
        RawPlayerCoreRefresh.RefreshPlayerCore(new()
        {
            Core = () => Surface.Gameplay.CoreData.Read(Surface.Gameplay.Player, Surface.Storage.OwnerMode.Challenge ? 1u : 0u,
                new() { Assertion = line => Surface.Storage.AssertDisplay("_myCoreData == &lastKnownCoreData", @"\Ns\O\Player.cpp", line) }),
            TechnologyParent = CurrentTechnology,
            Begin = parent =>
            {
                FortContentSaveCursor cursor = NativeFortContentSave.Begin(Surface, parent);
                return new() { Current = cursor.Current, Next = cursor.Next };
            },
            Pool = CorePool, TechnologyBit = type => Surface.Storage.Types[checked((int)type)].TechBitIndex,
            PlayerType = () => Surface.Gameplay.GameAux.DaisTypeBox.Value, Owner = () => Surface.Gameplay.Player.BattleOwner,
            Level = CoreLevel,
            Assertion = line => Surface.Storage.AssertDisplay("techBitIndex >= 0 && techBitIndex < 32", @"\Ns\O\Ch.cpp", line),
        });
    }

    /// <summary>의식 뒤 현재 로컬 Player Core의 기술 bit와 다이스 count를 실제 Core 뷰에 갱신한다.</summary>
    /// <remarks>2026-12-17 2.220에서 Dais 의식 뒤 로컬 갱신(RawRitualRefresh) 종단용으로 공개했다. 별도 사본이나 새 Pool을 만들지 않는다.</remarks>
    public void RefreshCurrentPlayerCore() => RefreshCore();
    /// <summary>같은 stream의 인라인 SP writer에 같은 게임 난수와 선택된 현재 버퍼만 전달한다.</summary>
    private void Sp(uint token, float value, ClientSpGlobals sp)
    {
        Access(token, (fields, memory) =>
        {
            FortSpWriteHooks hooks = new() { NextRandom = limit => sp.Random.Next(limit) };
            hooks.Stream.Buffer = memory.Buffer; hooks.Stream.Assertion = memory.Assertion;
            RawFortSpWrite.Write(fields, value, hooks);
        });
    }
    /// <summary>현재 post/editor 자연 반환 뒤에만 같은 Player Core·seed·재시드·세 SP 쓰기를 선택한다.</summary>
    public void CoreData(uint slot, ClientSpGlobals sp, UIntBox seed)
    {
        RawFortCoreWrite.WriteFortCoreData(unchecked((int)slot), new()
        {
            Metamap = () => Surface.Storage.OwnerMode.Challenge ? 1u : 0u,
            MissionPost = () => Surface.Gameplay.World.MissionPost ? 1u : 0u, Editor = () => Surface.Gameplay.World.Editor,
            Players = () => Surface.Gameplay.CoreData.Players.Span, PlayerOwner = () => Surface.Gameplay.Player.BattleOwner,
            Seed = () => seed.Value, SetSeed = value => seed.Value = value,
        }, new()
        {
            Manager = Manager, Create = (manager, name) => Create(slot, manager, name), Refresh = RefreshCore, Write = Write,
            PrepareRandom = () => sp.Reseed(), NextRandom = limit => sp.Random.Next(limit), Sp = (token, value) => Sp(token, value, sp),
            Assertion = reason => Surface.Storage.AssertDisplay(reason == FortCoreWriteAssertion.MissingTemplate ? "tm"
                : reason == FortCoreWriteAssertion.InMetamap ? "!inMetamapMode" : "getPlayerId() == myPlayerId()",
                @"\Ns\O\Template.cpp", (uint)reason),
        });
    }
    /// <summary>같은 실제 manager에 Money를 만들고 공유 게임 난수 한 번으로 원문4바이트를 쓴다.</summary>
    public void Money(uint slot, GameRandom random) => RawFortMoneySave.SnapshotFortMoney(unchecked((int)slot), random,
        new() { Manager = Manager, Create = (manager, name) => Create(slot, manager, name), Write = Write });
}
