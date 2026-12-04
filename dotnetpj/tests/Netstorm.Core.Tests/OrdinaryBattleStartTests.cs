using System.Buffers.Binary;
using Netstorm.Core.Original;

// 일반 시작의 실제 물리 변경과 효과/현재 값 재조회 순서를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>Core·미도착 Player·스펠·동맹의 원문 순서와 실패 접두를 검증한다.</summary>
public sealed class OrdinaryBattleStartTests
{
    /// <summary>제품과 같은 고정 물리/현재 참조를 제공하는 독립 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>같은9기록 표다.</summary>
        internal readonly byte[] Players = new byte[1620];
        /// <summary>같은87BYTE 옵션이다.</summary>
        internal readonly byte[] Options = new byte[87];
        /// <summary>현재 Core 포인터의 기본 물리다.</summary>
        internal readonly byte[] Core = new byte[10];
        /// <summary>저장 reader와 스펠이 공유할 실제 owner다.</summary>
        internal readonly RawGameAuxState Aux = new();
        /// <summary>효과 안에서 바뀌는 현재 서버 값이다.</summary>
        internal bool Server;
        /// <summary>현재 전투 모드다.</summary>
        internal bool Battle = true;
        /// <summary>현재 Template owner다.</summary>
        internal uint TemplateOwner = 2;
        /// <summary>현재 전투 owner다.</summary>
        internal uint BattleOwner = 2;
        /// <summary>실제 Core getter 횟수다.</summary>
        internal int Reads;
        /// <summary>원문 효과 순서다.</summary>
        internal readonly List<string> Events = [];
        /// <summary>일반 입력에 예약한 packed 쌍이다.</summary>
        internal readonly List<uint> Queued = [];
        /// <summary>생성 중 조회 없이 현재 주소를 빌린다.</summary>
        internal OrdinaryBattleStartGlobals Globals() => new()
        {
            Players = Players, Options = Options, Server = () => Server, Battle = () => Battle,
            TemplateOwner = () => TemplateOwner, BattleOwner = () => BattleOwner,
            SpellCount = Aux.SpellCountBox, SpellDeadline = Aux.SpellDeadlineBox,
        };
        /// <summary>선택된 실제 효과와 같은 현재 Core를 기록한다.</summary>
        internal OrdinaryBattleStartHooks Hooks() => new()
        {
            Core = () => { Reads++; return Core; }, WriteCore = owner => Events.Add("write" + owner), TouchFort = owner => Events.Add("touch" + owner),
            Status = (kind, owner, parameter) => Events.Add($"status{kind},{owner},{parameter}"), BroadcastPlayer = owner => Events.Add("player" + owner),
            QueueAlliance = pair => Queued.Add(pair), GameSeconds = () => 12.5, Log = (level, text) => Events.Add($"log{level}:{text}"),
        };
        /// <summary>같은 Player DWORD 하나를 입력으로 쓴다.</summary>
        internal void Put(int owner, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(Players.AsSpan(owner * 180 + offset, 4), value);
        /// <summary>실제 표에서 결과 DWORD를 읽는다.</summary>
        internal uint Read(int owner, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(Players.AsSpan(owner * 180 + offset, 4));
        /// <summary>현재 장치로 일반 초기화를 한 번 실행한다.</summary>
        internal void Run(OrdinaryBattleStartHooks? hooks = null) => new RawOrdinaryBattleStart(Globals(), hooks ?? Hooks()).Run();
    }

    /// <summary>원문 반복 getter의 마지막 포인터만 쓰고 각 효과 뒤 현재 두 owner를 다시 읽는다.</summary>
    [Fact]
    public void RepeatsGetterAndPreservesCurrentPointersAndOwners()
    {
        var s = new Scene(); byte[][] cores = Enumerable.Range(0, 5).Select(_ => new byte[10]).ToArray();
        BinaryPrimitives.WriteUInt16LittleEndian(cores[1], 999); BinaryPrimitives.WriteUInt16LittleEndian(cores[3], 9);
        s.Run(s.Hooks() with
        {
            Core = () => cores[s.Reads++], WriteCore = owner => { s.Events.Add("write" + owner); s.TemplateOwner = 3; s.BattleOwner = 4; },
            TouchFort = owner => { s.Events.Add("touch" + owner); s.BattleOwner = 5; },
        });
        Assert.Equal(5, s.Reads); Assert.Equal((ushort)10, BinaryPrimitives.ReadUInt16LittleEndian(cores[4]));
        Assert.Equal((ushort)9, BinaryPrimitives.ReadUInt16LittleEndian(cores[3])); Assert.Equal(new[] { "write2", "touch3", "status9,5,0" }, s.Events);
    }
    /// <summary>unsigned WORD의0/상한/최대값과 원문 getter 횟수를 보존한다.</summary>
    [Theory]
    [InlineData(0, 1, 5)]
    [InlineData(32699, 32700, 5)]
    [InlineData(32700, 32700, 3)]
    [InlineData(65535, 32700, 3)]
    public void CoreLimitPreservesUnsignedReads(int initial, int expected, int reads)
    {
        var s = new Scene(); BinaryPrimitives.WriteUInt16LittleEndian(s.Core, (ushort)initial); s.Run();
        Assert.Equal((ushort)expected, BinaryPrimitives.ReadUInt16LittleEndian(s.Core)); Assert.Equal(reads, s.Reads);
    }
    /// <summary>현재 subscriber/+60만 판정하고 각 방송 뒤 다음 기록을 재조회하며 인접 바이트를 보존한다.</summary>
    [Fact]
    public void MissingPlayersUseCurrentCounterAndOrderedDwordWrites()
    {
        var s = new Scene { Server = true };
        s.Put(1, 0x2c, 11); s.Put(1, 0x50, 0xaabbcc00); s.Put(2, 0x2c, 22); s.Put(2, 0x60, 3);
        s.Put(3, 0x2c, 33); s.Put(4, 0x2c, 44); s.Players[180 + 0x4f] = 0xc7; s.Players[180 + 0x54] = 0xc8;
        s.Run(s.Hooks() with { BroadcastPlayer = owner => { s.Events.Add("player" + owner); if (owner == 1) s.Put(3, 0x60, 9); } });
        Assert.Equal(new[] { "write2", "touch2", "status9,2,0", "player1", "player4" }, s.Events);
        Assert.Equal(0u, s.Read(1, 0x2c)); Assert.Equal(0u, s.Read(1, 0x50)); Assert.Equal(22u, s.Read(2, 0x2c)); Assert.Equal(33u, s.Read(3, 0x2c));
        Assert.Equal(0xc7, s.Players[180 + 0x4f]); Assert.Equal(0xc8, s.Players[180 + 0x54]);
    }
    /// <summary>현재 서버를 두 선택 위치에서 읽고 로그/시각 재진입의 스펠 수 변경도 덮지 않는다.</summary>
    [Fact]
    public void SpellOutputSharesSavedCountAndClockReentry()
    {
        var s = new Scene { Server = false, Battle = false }; s.Options[8] = 1; s.Aux.SavedGeyserCount = 17; s.Aux.SpellDeadline = -8;
        s.Put(1, 0x50, 1); s.Put(1, 0x54, 0); var hooks = s.Hooks() with
        {
            Log = (level, text) => { Assert.Equal(0x1du, level); Assert.Equal("MAKEING 3 Spells\n", text); Assert.Equal(17u, s.Aux.SpellCount); s.Server = true; },
            GameSeconds = () => { Assert.Equal(3u, s.Aux.SavedGeyserCount); s.Aux.SavedGeyserCount = 123; return 10; },
        };
        s.Run(hooks); Assert.Same(s.Aux.SavedGeyserCountBox, s.Aux.SpellCountBox); Assert.Equal(123u, s.Aux.SpellCount); Assert.Equal(190, s.Aux.SpellDeadline);
        Assert.Equal(new uint[] { 0x10001 }, s.Queued); Assert.Equal(0, s.Aux.GeyserDeadline); Assert.Equal(0, s.Aux.SecondaryGeyserDeadline);
    }
    /// <summary>스펠 로그/시각 실패의 출력 쓰기 전후 경계와 선행 Core 증가를 보존한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SpellFailuresPreserveEarlierOutput(bool failClock)
    {
        var s = new Scene(); s.Options[8] = 1; s.Put(1, 0x2c, 11); s.Put(2, 0x2c, 22); s.Options[0x40] = 1;
        s.Aux.SpellCount = 17; s.Aux.SpellDeadline = -8;
        Assert.Throws<IOException>(() => s.Run(s.Hooks() with
        {
            Log = (_, text) => { Assert.Equal("MAKEING 4 Spells\n", text); if (!failClock) throw new IOException("로그 중단"); },
            GameSeconds = () => throw new IOException("게임 시각 중단"),
        }));
        Assert.Equal(failClock ? 4u : 17u, s.Aux.SavedGeyserCount); Assert.Equal(-8, s.Aux.SpellDeadline); Assert.Equal((ushort)1, BinaryPrimitives.ReadUInt16LittleEndian(s.Core));
    }
    /// <summary>원문 단방향 동맹 비트와 대칭 예약 중복표를 구별하며 subscriber 관문을 추가하지 않는다.</summary>
    [Fact]
    public void TeamsKeepDirectedExistingBitsAndSymmetricQueuedPairs()
    {
        var s = new Scene { Server = true };
        // 같은 팀의 세 활성 입력만 두고 자기 동맹 비트를 명시한다.
        for (int owner = 1; owner <= 3; owner++) { s.Put(owner, 0x50, 1); s.Put(owner, 0x54, 1u << owner); s.Options[0x46 + owner] = 1; }
        s.Put(1, 0x54, (1u << 1) | (1u << 2)); s.Run(); Assert.Equal(new uint[] { 0x10003, 0x20001, 0x20003 }, s.Queued);
        Assert.Equal(0u, s.Read(2, 0x2c)); Assert.Equal(1u << 2, s.Read(2, 0x54));
    }
    /// <summary>예약 효과가 바꾼 현재 관전자 옵션을 다음 쌍에서 읽고 실제 동맹 비트는 직접 쓰지 않는다.</summary>
    [Fact]
    public void TeamQueueRequeriesOptionsAndFailurePreservesPrefix()
    {
        var s = new Scene { Server = true };
        // 자기 비트를 설정한 세 참가자는 최초1→2 뒤 옵션 변경으로3과의 예약을 중단한다.
        for (int owner = 1; owner <= 3; owner++) { s.Put(owner, 0x50, 1); s.Put(owner, 0x54, 1u << owner); }
        s.Run(s.Hooks() with { QueueAlliance = pair => { s.Queued.Add(pair); s.Options[0x3e + 3] = 1; } });
        Assert.Equal(new uint[] { 0x10002 }, s.Queued); Assert.Equal(1u << 1, s.Read(1, 0x54));
        Assert.Throws<IOException>(() => s.Run(s.Hooks() with { QueueAlliance = _ => throw new IOException("명령 예약 중단") }));
        Assert.Equal((ushort)2, BinaryPrimitives.ReadUInt16LittleEndian(s.Core));
    }
    /// <summary>Core 저장/Changed/안내 실패 시 앞선 WORD와 완료된 큰 효과를 되돌리지 않는다.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void CoreEffectsPreserveFailurePrefix(int selected)
    {
        var s = new Scene(); var hooks = s.Hooks();
        Assert.Throws<IOException>(() => s.Run(hooks with
        {
            WriteCore = owner => { s.Events.Add("write"); if (selected == 0) throw new IOException(); },
            TouchFort = owner => { s.Events.Add("touch"); if (selected == 1) throw new IOException(); },
            Status = (_, _, _) => { s.Events.Add("status"); throw new IOException(); },
        }));
        Assert.Equal((ushort)1, BinaryPrimitives.ReadUInt16LittleEndian(s.Core)); Assert.Equal(selected + 1, s.Events.Count);
    }
    /// <summary>표/옵션의 잘못된 물리 폭은 어떤 장치 조회나 초기화보다 먼저 거부한다.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RejectsPhysicalWidthsWithoutEffects(bool players)
    {
        var s = new Scene(); var globals = s.Globals() with { Players = new byte[players ? 1621 : 1620], Options = new byte[players ? 87 : 88] };
        Assert.Throws<ArgumentException>(() => new RawOrdinaryBattleStart(globals, s.Hooks())); Assert.Equal(0, s.Reads); Assert.Empty(s.Events);
    }
}
