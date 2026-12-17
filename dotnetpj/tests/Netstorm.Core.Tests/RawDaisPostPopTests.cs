using System.Buffers.Binary;
using System.Text.Json;
using Netstorm.Assets;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 원본 다이스·제단 최초 배치 관측과 공통 피해 진입 전 경계를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>두 판본의 배치 효과와 독립·실제 Player 바이트를 검증한다.</summary>
public sealed class RawDaisPostPopTests
{
    /// <summary>공통 피해 몸체 진입을 원본 fixture와 같은 위치에서 중단한다.</summary>
    private sealed class BoundaryException : Exception;

    /// <summary>원본 관측의 입력 DWORD를 읽는다.</summary>
    private static uint Value(JsonElement row, string name) => row.GetProperty(name).GetUInt32();

    /// <summary>실제 Stage와 Count가 읽는 원본 관측용 프레임 코드를 만든다.</summary>
    private static RiftTypeFrames[] Frames(int count)
    {
        RiftTypeFrames[] frames = Enumerable.Range(0, count).Select(_ => new RiftTypeFrames([])).ToArray();
        string pattern = new string('K', 8) + new string('L', 8) + new string('M', 8) + new string('N', 8)
            + new string('O', 8) + new string('P', 8) + new string('A', 132);
        frames[165] = new RiftTypeFrames(pattern.Select((side, index) => new RiftFrameCode((byte)side, (byte)'P', unchecked((byte)(index + 1)), 0)).ToList());
        return frames;
    }

    /// <summary>독립 입력과 실제 Player 기록 양쪽을 동일한 원본 행에 대조한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MatchesNativeInitialPostPopRows(bool bound)
    {
        int rows = 0;
        // 후처리 이외 삭제 관측은 이 단위의 대상이 아니다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "daislifecycle-x86.tsv")).Where(line => line.Length != 0 && line[0] != '#'))
        {
            string[] cells = line.Split('\t');
            using JsonDocument json = JsonDocument.Parse(cells[1]); JsonElement input = json.RootElement;
            string mode = input.GetProperty("mode").GetString()!;
            if (mode != "dpp" && mode != "app") continue;
            bool patch = cells[0] == "originals"; var edition = patch ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072;
            uint flags = Value(input, "flags"), owner = Value(input, "owner"), profile = Value(input, "profile");
            int count = patch ? 188 : 171;
            var pool = new RawSidPool(24000, false, edition: edition); var hash = new RawSquidHash(); byte[] spots = new byte[65536];
            OriginalTypeRecord[] types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray();
            RiftTypeFrames[] frames = Frames(count);
            SquidDisplayShape[] shapes = Enumerable.Range(0, count).Select(_ => new SquidDisplayShape()).ToArray();
            var empty = Enumerable.Range(0, count).Select(_ => (IReadOnlyList<FrameCode>)new List<FrameCode>()).ToArray();
            // 입력 슬롯을 실제 할당한 뒤 fixture의 현재 원시 상태를 작성한다.
            for (int sid = 5; sid <= 11; sid++) { Assert.Equal(sid, pool.Allocate(SidAllocation.Client)); pool.RawSlot(sid).Clear(); }
            // 원본 입력과 같은 객체 타입과 좌표를 슬롯에 준비한다.
            void Place(int sid, byte type)
            {
                Span<byte> raw = pool.RawSlot(sid);
                BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = type;
                BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 40.75f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 41.25f);
            }
            Place(5, 165); Place(7, 164); Place(9, 91);
            // 원본 입력은 사제 뒤에 제단을 같은 해시에 삽입한다.
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(7)[4..], 6);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5), patch ? 0x00507950u : 0x00504090u);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(7), patch ? 0x005076b8u : 0x00504200u);
            pool.RawSlot(5)[11] = Value(input, "dead") != 0 ? (byte)2 : (byte)0;
            pool.RawSlot(5)[patch ? 33 : 31] = 1; pool.RawSlot(5)[patch ? 34 : 32] = (byte)owner;
            pool.RawSlot(7)[patch ? 33 : 31] = 1; pool.RawSlot(7)[patch ? 34 : 32] = 1;
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(7)[12..], 2);
            if (patch) { BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5)[36..], Value(input, "frame")); BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(7)[36..], 3); }
            else { pool.RawSlot(5)[34] = (byte)Value(input, "frame"); pool.RawSlot(7)[34] = 3; }

            var ritualState = new TempleRitualState { Boss = Value(input, "boss") != 0 };
            var rune = new RunePostPopState { SuppressDuration = Value(input, "suppress") != 0 };
            var loading = new CarrierPostPopState { LoadingDepth = Value(input, "loading") };
            var state = new DaisPostPopState(loading) { LoginEnd = Value(input, "initial") };
            var dais = new DaisRegularState(ritualState, rune, new SquidProcessState(), new SquidRewardState(), Value(input, "local"));
            // 원본 fixture는 독립 슬롯 각각에 같은 입력을 지정한다.
            for (int i = 0; i < 9; i++)
            {
                dais.GrantFlags[i] = (byte)Value(input, "saved");
                state.Players[i].First = Value(input, "first"); state.Players[i].FirstMirror = 123;
                state.Players[i].Second = Value(input, "second"); state.Players[i].SecondMirror = 124; state.Players[i].HomeIsland = 17;
            }
            byte[] records = Enumerable.Repeat((byte)0xa5, 9 * (patch ? 0xb4 : 0xac)).ToArray();
            if (bound)
            {
                // 실제 Player 저장소의 판본별 필드만 초기화한다.
                for (int i = 0; i < 9; i++)
                {
                    int at = i * (patch ? 0xb4 : 0xac);
                    records[at + (patch ? 0x71 : 0x69)] = dais.GrantFlags[i];
                    BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at + (patch ? 0x78 : 0x70)), 17);
                    at += patch ? 0x8c : 0x84;
                    BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at), Value(input, "first"));
                    BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at + 4), 123);
                    BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at + 8), Value(input, "second"));
                    BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at + 12), 124);
                }
                dais.BindPlayerRecords(edition, records);
            }
            byte[] before = (byte[])records.Clone(); var effects = new List<string>();
            var footprint = new RawSquidNeighbors(pool, hash, spots, types, empty);
            OriginalTypeRecord[] rewardTypes = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            var store = new RawSpStore(new GameRandom(1), () => 1); store.Initialize();
            var reward = new RawSquidReward(pool, rewardTypes, new RawPostPopState(), new SquidRewardState(), store);
            var actions = new RawPriestRitualActions(pool, frames, new() { SetFrame = (_, _, _) => throw new Exception(), ReserveShared = () => throw new Exception(), AddShared = (_, _, _) => throw new Exception() });
            var temple = new RawTempleRitual(pool, hash, types, frames, shapes, spots, footprint, reward, actions, ritualState, new()
            {
                Create = (_, _) => throw new Exception(), SetHitPoints = (_, _) => throw new Exception(), SetOwner = (_, _) => throw new Exception(),
                Pop = (_, _, _, _) => throw new Exception(), PlayAt = (_, _, _, _) => throw new Exception(),
                ReserveShared = () => throw new Exception(), AddShared = (_, _, _) => throw new Exception(),
            });
            // 피해 공통 몸체에 들어온 순간을 관측하고 원본 fixture처럼 중단한다.
            void Boundary(int sid, uint f) { effects.Add($"postpop:{sid},{f}"); throw new BoundaryException(); }
            var carrier = new RawCarrierPostPop(pool, types, loading, new()
            {
                CarrierCheck = _ => throw new Exception(), ClaimGround = (_, _, _) => throw new Exception(),
                ValidateBase = Boundary, Base = Boundary,
            });
            var hooks = new DaisPostPopHooks
            {
                SetFrame = (sid, frame, f) =>
                {
                    effects.Add($"F:{sid},{frame},{f}");
                    if (patch) BinaryPrimitives.WriteInt32LittleEndian(pool.RawSlot(sid)[36..], frame); else pool.RawSlot(sid)[34] = (byte)frame;
                },
                Unpop = (sid, f) => effects.Add($"unpop:{sid},{f}"),
                Repop = (sid, f) => effects.Add($"repop:{sid},{f}"),
                Create = (type, f) =>
                {
                    effects.Add($"C:{type},{f},8"); Span<byte> raw = pool.RawSlot(8); raw.Clear();
                    BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = 164; raw[11] = 4; return 8;
                },
                SetOwner = (sid, player) => { effects.Add($"owner:{sid},{player}"); pool.RawSlot(sid)[patch ? 34 : 32] = (byte)player; },
                Pop = (sid, x, y, f) =>
                {
                    effects.Add($"P:{sid},{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)},{f}");
                    BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(sid)[14..], x); BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(sid)[18..], y);
                },
                ReserveRegular = () => { effects.Add("N:40"); return Value(input, "reserve") != 0; },
                AddRegular = (sid, ev, payload) => effects.Add($"REG:{ev},{sid},{BitConverter.SingleToUInt32Bits(payload)}"),
                // CD 원본 fixture는 표면 후속 관측이 없으므로 빈 지면 경계만 재현한다.
                Surface = (x, y) => { if (patch) effects.Add($"SURFACE:{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)}"); return patch && profile != 0 ? 9 : 0; },
                HasIsland = sid => { effects.Add($"HAS:{sid}"); return profile != 1; },
                IslandNumber = sid => { effects.Add($"ISLAND:{sid}"); return profile == 3 ? 17u : 18u; },
                Option = key => { effects.Add($"OPTION:{key}"); return profile == 4; },
                Tell = key => effects.Add($"CHAT:{key}"),
            };
            var body = new RawDaisPostPop(pool, temple, carrier, dais, state, hooks);
            Assert.Throws<BoundaryException>(() => body.PostPop(mode == "dpp" ? 5 : 7, flags));
            Assert.True(cells[2] == string.Join(';', effects), $"행 {rows}: {cells[1]}\n기대 {cells[2]}\n실제 {string.Join(';', effects)}");
            string[] images = cells[3].Split(';');
            // 원본의 가상표 주소를 제외한 나머지 실제 슬롯 바이트를 전부 비교한다.
            foreach ((int sid, int index) in new[] { (5, 0), (7, 1), (8, 2), (9, 3) })
            {
                string actual = Convert.ToHexString(pool.Slot(sid)).ToLowerInvariant(); string expected = images[index];
                Assert.Equal(expected[8..], actual.Substring(8, expected.Length - 8));
            }
            var players = new List<string>();
            // 원본이 내보낸 아홉 Player의 grant와 SID 쌍을 비교한다.
            for (uint i = 0; i < 9; i++)
            {
                DaisPostPopPlayer p = state.Players[i]; int at = (int)i * (patch ? 0xb4 : 0xac) + (patch ? 0x8c : 0x84);
                // 바인딩된 Player의 지정 DWORD를 현재 기록에서 읽는다.
                uint field(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(at + offset));
                players.Add($"{dais.GrantFlag(i)},{(bound ? field(0) : p.First)},{(bound ? field(4) : p.FirstMirror)},{(bound ? field(8) : p.Second)},{(bound ? field(12) : p.SecondMirror)}");
            }
            Assert.Equal(cells[4], string.Join(';', players));
            if (rows == 0 || rows == 888)
            {
                // 같은 풀의 가상 분배는 두 가상표를 등록하고 전용 피해 경계에 한 번 도달한다.
                var dispatch = new RawPostPop(pool, types, new RawPostPopState());
                Assert.True(RawPostPop.RequiresDedicatedPostPop(pool, 5));
                Assert.True(RawPostPop.RequiresDedicatedPostPop(pool, 7));
                Assert.False(dispatch.HandlesDais(5));
                dispatch.SetDaisPostPop(body);
                Assert.True(dispatch.HandlesDerived(5)); Assert.True(dispatch.HandlesDerived(7));
                dispatch.Validate(5, 0, default);
                effects.Clear();
                Assert.Throws<BoundaryException>(() => dispatch.PostPopVirtual(5, 0));
                Assert.Equal(new[] { "postpop:5,0" }, effects);
                if (patch)
                {
                    // PATCH 분배는 가상표로 선택하되 명시 사전 검사는 현재 TYPE을 확인한다.
                    pool.RawSlot(5)[10] = 164;
                    Assert.True(dispatch.HandlesDais(5));
                    Assert.Throws<ArgumentException>(() => dispatch.Validate(5, 0, default));
                    pool.RawSlot(5)[10] = 165;
                }
                var other = new RawPostPop(new RawSidPool(24000, false, edition: edition), types, new RawPostPopState());
                Assert.Throws<ArgumentException>(() => other.SetDaisPostPop(body));
                dispatch.ReleaseRuntimeBindings();
                Assert.False(dispatch.HandlesDais(5)); Assert.False(dispatch.HandlesDais(7));
            }
            if (bound)
            {
                // grant와 SID 필드 이외의 실제 Player 바이트는 바뀌지 않아야 한다.
                for (int i = 0; i < records.Length; i++)
                {
                    int offset = i % (patch ? 0xb4 : 0xac), first = patch ? 0x8c : 0x84;
                    if (offset != (patch ? 0x71 : 0x69) && !(offset >= first && offset < first + 16)) Assert.Equal(before[i], records[i]);
                }
                if ((rows == 0 || rows == 888) && mode == "dpp")
                {
                    // Count 재진입 중 Player 저장소가 교체되면 PATCH는 이전 주소에, CD는 새 주소에 쓴다.
                    byte[] first = (byte[])records.Clone(), replacement = (byte[])records.Clone();
                    int offset = patch ? 0x71 : 0x69; first[offset] = replacement[offset] = 0x77;
                    dais.BindPlayerRecords(edition, first);
                    hooks.Count = _ => { dais.BindPlayerRecords(edition, replacement); return 3; };
                    var reentrant = new RawDaisPostPop(pool, temple, carrier, dais, state, hooks);
                    Assert.Throws<BoundaryException>(() => reentrant.PostPop(5, 0));
                    Assert.Equal(patch ? 2 : 0x77, first[offset]);
                    Assert.Equal(patch ? 0x77 : 2, replacement[offset]);
                }
                if (patch && mode == "app" && flags == 1 && Value(input, "reserve") == 1)
                {
                    // 확보 효과가 저항 시간을 바꾸면 부착 직전에 같은 제단 상태를 다시 읽는다.
                    var shared = new AltarSacrificeState { StruggleSeconds = 1 };
                    state.SharedAltar = shared;
                    hooks.ReserveRegular = () => { shared.StruggleSeconds = 4.25f; return true; };
                    var current = new RawDaisPostPop(pool, temple, carrier, dais, state, hooks);
                    effects.Clear();
                    Assert.Throws<BoundaryException>(() => current.PostPop(7, 1));
                    Assert.Equal(new[] { $"REG:21,7,{BitConverter.SingleToUInt32Bits(4.25f)}", "postpop:7,1" }, effects);
                }
            }
            rows++;
        }
        Assert.Equal(1776, rows);
    }
}
