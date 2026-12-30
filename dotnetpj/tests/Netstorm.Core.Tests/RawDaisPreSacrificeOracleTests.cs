using System.Buffers.Binary;
using System.Text.Json;
using Netstorm.Assets;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 제단 24 Form과 기존 희생 완료를 같은 Host에서 원본 관측에 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>다이스 삭제 전처리가 실제 희생 완료를 Form마다 호출하는지 검증한다.</summary>
public sealed class RawDaisPreSacrificeOracleTests
{
    /// <summary>두 판본의 24 Form이 있는 삭제 관측 96행을 실제 의식 본체와 비교한다.</summary>
    [Fact]
    public void MatchesNativeRowsWithAltarForms()
    {
        int checkedRows = 0;
        // 완료 Form이 실제로 선택되는 원본 행만 이 결합 검사에 사용한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "altarsacrifice-x86.tsv")))
        {
            if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;
            string[] row = line.Split('\t');
            using JsonDocument json = JsonDocument.Parse(row[1]); JsonElement input = json.RootElement;
            if (input.GetProperty("mode").GetString() != "pre" || input.GetProperty("forms").GetUInt32() == 0 || input.GetProperty("extra").GetUInt32() != 0) continue;
            // JSON 입력에서 지정 키의 부호 없는 정수를 읽는다.
            uint Number(string key) => input.GetProperty(key).GetUInt32();
            bool patch = row[0] == "originals"; var edition = patch ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072;
            var pool = new RawSidPool(24000, false, edition: edition); var hash = new RawSquidHash(); byte[] spots = new byte[65536];
            int typeCount = patch ? 188 : 171;
            OriginalTypeRecord[] types = Enumerable.Range(0, typeCount).Select(_ => new OriginalTypeRecord()).ToArray();
            RiftTypeFrames[] frames = Enumerable.Range(0, typeCount).Select(_ => new RiftTypeFrames([])).ToArray();
            SquidDisplayShape[] shapes = Enumerable.Range(0, typeCount).Select(_ => new SquidDisplayShape()).ToArray();
            // 원본 관측의 현재 TYPE·방향 코드와 발자국 입력이다.
            foreach ((int type, string pattern) in new[]
            {
                (158, "AEKLMNOP" + new string('P', 24)), (164, "AEMLP" + new string('P', 11)),
                (165, new string('A', 180)), (166, new string('A', 6)),
                (169, new string('A', 3) + new string('B', 42) + new string('C', 3) + new string('D', 132)),
            })
            {
                types[type].FootX = types[type].FootY = type == 165 ? 3 : 1;
                frames[type] = new RiftTypeFrames(pattern.Select((side, index) => new RiftFrameCode((byte)side, (byte)'P', unchecked((byte)(index + 1)), 0)).ToList());
            }
            // 해당 제단 관측은 두 자산 코드표를 원본 입력의 별도 구간으로 덮어쓴다.
            foreach ((int type, string pattern) in new[]
            {
                (165, new string('K', 8) + new string('L', 8) + new string('M', 8) + new string('N', 8) + new string('O', 8) + new string('P', 8) + new string('A', 132)),
                (164, new string('A', 3) + new string('O', 4) + new string('M', 3) + new string('L', 3) + new string('P', 3)),
            })
                frames[type] = new RiftTypeFrames(pattern.Select((side, index) => new RiftFrameCode((byte)side, (byte)'P', unchecked((byte)(index + 1)), 0)).ToList());
            types[158].Flags2 = 0x210000; types[158].MaxHitPoints = 200; types[158].Flags1 = 16;
            // 비교 객체와 내용물 SID를 실제 할당하고 원본 해시 순서를 재현한다.
            for (int sid = 5; sid <= 11; sid++) { Assert.Equal(sid, pool.Allocate(SidAllocation.Client)); pool.RawSlot(sid).Clear(); }
            // 타입과 고정 좌표를 가진 객체를 슬롯에 만든다.
            void Insert(int sid, byte type)
            {
                Span<byte> raw = pool.RawSlot(sid);
                BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = type;
                BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 40.75f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 41.25f);
                ref ushort head = ref hash.Bucket(1, 40.75f, 41.25f);
                BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)sid;
                raw[patch ? 33 : 31] = 1;
            }
            Insert(5, 165); Insert(6, 158); Insert(7, 164);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5), patch ? 0x00507950u : 0x00504090u);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(7), patch ? 0x005076b8u : 0x00504200u);
            if (patch) { BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5)[36..], Number("daisFrame")); BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(7)[36..], Number("altarFrame")); }
            else { pool.RawSlot(5)[34] = (byte)Number("daisFrame"); pool.RawSlot(7)[34] = (byte)Number("altarFrame"); }
            pool.RawSlot(5)[patch ? 34 : 32] = (byte)Number("owner"); pool.RawSlot(6)[patch ? 34 : 32] = 1; pool.RawSlot(7)[patch ? 34 : 32] = 1;
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(7)[12..], (ushort)Number("oldOwner"));
            RawSquidHitPoints.Set(pool, 6, 100);
            uint captured = Number("captured");
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(5)[6..], (ushort)(captured == 0 ? 0 : 10));
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(10), 0x11010000); pool.RawSlot(10)[10] = 6;
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[12..], (ushort)Number("oldOwner"));
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[18..], (ushort)captured);
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[20..], 36);

            OriginalTypeRecord[] commonTypes = patch ? types : Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            commonTypes[158].MaxHitPoints = 200; commonTypes[158].Flags1 = 16;
            types[80].ConstructorAddress = OriginalConstructors.Address(edition, 2);
            commonTypes[80].ConstructorAddress = OriginalConstructors.Address(edition, 2);
            var unpop = new RawUnpop(pool, hash, spots); var native = new RawPostPop(pool, commonTypes, new RawPostPopState());
            var factory = new RawSquidFactory(pool, commonTypes, false, unpop);
            factory.BindDiagnostics(new() { Assertion = (expression, file, line) => throw new InvalidOperationException($"{expression} {file}:{line}") });
            var kernel = new Kernel(); var clock = new SquidProcessState { CurrentProcessFormType = new UIntBox { Value = 80 } };
            var host = new SquidProcessHost(pool, types, kernel, new RawSquidDestroy(pool, unpop, commonTypes), clock);
            host.BindFormFactory(factory);
            // 원본과 같은 24 Form 개수를 실제 Host에 부착한다.
            for (int index = 0; index < Number("forms"); index++)
                Assert.Equal(12 + index, Assert.IsType<RegularProcess>(host.AddSharedRegular(7, 24, 0.12f)).Form());
            if (Number("forms") == 2)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(7)[6..], 12);
                BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(12)[4..], 13);
                BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(12)[14..], 0);
                BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(13)[4..], 0);
                BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(13)[14..], 12);
            }
            var footprint = new RawSquidNeighbors(pool, hash, spots, types, new RiftFrameCodeTables(frames));
            var store = new RawSpStore(new GameRandom(1), () => 1); store.Initialize();
            var rewardState = new SquidRewardState { CdLocalSp = 125.5f };
            var reward = new RawSquidReward(pool, commonTypes, new RawPostPopState(), rewardState, store);
            var templeState = new TempleRitualState { Boss = true };
            var runeState = new RunePostPopState { SuppressDuration = Number("suppress") != 0 };
            var rune = new RawRunePostPop(pool, hash, types, runeState, native, new()
            {
                ReserveRegular = () => throw new InvalidOperationException("희생 완료는 룬을 예약하지 않는다"),
                AddRegular = (_, _, _) => throw new InvalidOperationException("희생 완료는 룬을 부착하지 않는다"),
                StartConstruction = (_, _) => throw new InvalidOperationException("희생 완료는 룬 건설을 시작하지 않는다"),
            });
            var actions = new RawPriestRitualActions(pool, frames, new()
            {
                SetFrame = (_, _, _) => throw new InvalidOperationException("삭제는 사제 의식을 시작하지 않는다"),
                ReserveShared = () => throw new InvalidOperationException("삭제는 사제 정기를 예약하지 않는다"),
                AddShared = (_, _, _) => throw new InvalidOperationException("삭제는 사제 정기를 부착하지 않는다"),
            });
            RawTempleRitual? ritual = null;
            ritual = new RawTempleRitual(pool, hash, types, frames, shapes, spots, footprint, reward, actions, templeState, new()
            {
                Create = (_, _) => throw new InvalidOperationException("삭제는 룬을 생성하지 않는다"),
                SetHitPoints = (_, _) => throw new InvalidOperationException("삭제는 룬 HP를 쓰지 않는다"),
                SetOwner = (_, _) => throw new InvalidOperationException("삭제는 룬 owner를 쓰지 않는다"),
                Pop = (_, _, _, _) => throw new InvalidOperationException("삭제는 룬을 배치하지 않는다"),
                PlayAt = (_, _, _, _) => throw new InvalidOperationException("삭제는 의식 위치 소리를 사용하지 않는다"),
                ReserveShared = () => throw new InvalidOperationException("삭제는 신전 307을 예약하지 않는다"),
                AddShared = (_, _, _) => throw new InvalidOperationException("삭제는 신전 307을 부착하지 않는다"),
                Count = sid => ritual!.Count(sid),
            });
            var carrier = new RawCarrierPreDestroy(pool, new ContainedFinderState(), new()
            {
                ValidateDamageable = (_, _) => throw new InvalidOperationException("내용물 검색은 삭제 검사를 실행하지 않는다"),
                DamageablePre = (_, _) => throw new InvalidOperationException("내용물 검색은 피해 전처리를 실행하지 않는다"),
                DependentFound = () => throw new InvalidOperationException("내용물 검색은 종속 후처리를 실행하지 않는다"),
            });
            var lookup = new RawContainedLookup(pool, (_, _) => throw new InvalidOperationException("희생 완료는 경로 종속을 삭제하지 않는다"));
            var frame = new SquidFrame(pool, types, new()
            {
                FrameSize = (_, _) => throw new InvalidOperationException("희생 프레임은 명시 관측 경계다"),
                Update = (_, _) => throw new InvalidOperationException("희생 프레임은 명시 관측 경계다"),
                Unpop = (_, _) => throw new InvalidOperationException("희생 프레임은 명시 관측 경계다"),
                Pop = (_, _, _, _) => throw new InvalidOperationException("희생 프레임은 명시 관측 경계다"),
            });
            var path = new RawPathStart(pool, hash, types, host, lookup, frame, new RawPathStartState(new SquidProcessState()), new()
            {
                ProcessType = _ => throw new InvalidOperationException("삭제는 경로 종류를 읽지 않는다"),
                Create = _ => throw new InvalidOperationException("삭제는 경로를 생성하지 않는다"),
                Metadata = _ => throw new InvalidOperationException("삭제는 경로 메타를 읽지 않는다"),
                ClearBlocked = (_, _, _) => throw new InvalidOperationException("삭제는 경로 장애물을 정리하지 않는다"),
            });
            var state = new DaisRegularState(templeState, runeState, clock, rewardState, Number("local")) { VoiceCue = 99 };
            state.Alliances[Number("oldOwner") + Number("owner") * 9] = unchecked((int)Number("alliance"));
            Array.Fill(state.GrantFlags, (byte)1);
            var effects = new List<string>();
            // 프레임 설정 호출을 기록하고 판본에 맞는 위치에 번호를 쓴다.
            void SetFrame(int sid, int number, uint flags)
            {
                effects.Add($"F:{sid},{unchecked((uint)number)},{flags}");
                if (patch) BinaryPrimitives.WriteInt32LittleEndian(pool.RawSlot(sid)[36..], number);
                else pool.RawSlot(sid)[34] = unchecked((byte)number);
            }
            var hooks = new DaisRegularHooks
            {
                SetFrame = SetFrame, Destroy = (sid, flags) => effects.Add($"destroy:{sid},{flags}"),
                ReserveShared = () => throw new InvalidOperationException("완료는 새 정기를 예약하지 않는다"),
                AddShared = (_, _, _) => throw new InvalidOperationException("완료는 새 정기를 부착하지 않는다"),
                PlayAt = (_, _, _, _) => throw new InvalidOperationException("완료는 위치 소리를 사용하지 않는다"),
                ReserveSound = () => throw new InvalidOperationException("완료는 지연 소리를 예약하지 않는다"),
                LoadSound = (_, _, _) => throw new InvalidOperationException("완료는 지연 소리를 읽지 않는다"),
                AttachSound = (_, _, _, _) => throw new InvalidOperationException("완료는 지연 소리를 부착하지 않는다"),
                WallSeconds = () => throw new InvalidOperationException("완료는 벽시계를 읽지 않는다"),
                SetSoundStart = (_, _) => throw new InvalidOperationException("완료는 지연 소리를 쓰지 않는다"),
                StopVoice = (cue, a, b) => effects.Add($"V:{cue},{a},{b}"),
                ProcessType = _ => throw new InvalidOperationException("완료는 경로 종류를 읽지 않는다"),
                PathMetadata = _ => throw new InvalidOperationException("완료는 경로 메타를 읽지 않는다"),
                Damageable = (_, _, _, _) => throw new InvalidOperationException("완료는 자산 정기를 실행하지 않는다"),
                AddLocalSp = delta =>
                {
                    if (patch) effects.Add($"SP:{BitConverter.SingleToUInt32Bits(delta)}");
                    else { rewardState.CdLocalSp += delta; effects.Add($"SP:{BitConverter.SingleToUInt32Bits(rewardState.CdLocalSp)}"); }
                },
                NormalizeForeignSp = _ => throw new InvalidOperationException("이 관측은 다른 SP 변환을 실행하지 않는다"),
                GrantForeignType = (owner, type) => effects.Add($"H:{owner},{type}"),
                LocalSpecial = value => effects.Add($"L:{value}"), LocalType = type => effects.Add($"T:{type}"),
                RefreshOwner = owner => effects.Add($"R:{owner}"),
                RefreshLocal = () => { if (patch) effects.AddRange(["UI:0x44fc00", "UI:0x4beb30", "UI:0x4bfac0"]); else effects.Add("UI:0x4825f0"); },
                PriestExists = _ => true, MultiplayerStatus = () => 3,
                Chat = notice => effects.Add(notice.Kind switch
                {
                    DaisChatKind.Upgrade => "CHAT:AltarUpgrade",
                    DaisChatKind.Stormpower => "CHAT:SacrificeForStormpower",
                    DaisChatKind.LocalPriestDead => patch ? "CHAT:MultiplayerPriestDead(%s,%s,%d)" : "CHAT:MultiplayerPriestDead(%s,%d)",
                    DaisChatKind.OtherPriestDead => patch ? "CHAT:MultiplayerOtherPriestDead(%s,%s,%s,%s)" : "CHAT:MultiplayerOtherPriestDead(%s,%s)",
                    _ => throw new InvalidOperationException("미관측 희생 안내"),
                }),
                Count = sid => ritual.Count(sid),
            };
            var dais = new RawDaisRegular(pool, hash, types, frames, ritual, rune, carrier, host, lookup, path, state, hooks);
            var body = new RawDaisPreDestroy(pool, hash, types, footprint, new()
            {
                FindAltar = dais.FindAltarAt,
                FinishForms = (sid, altar) => RawDaisFinishForms.Run(pool, host, sid, altar, () => 46, () => 61, dais.FinishSacrifice),
                FindPriest = ritual.FindStrongOwnedPriest, StopPriest = dais.StopPriestRitual,
                AltarType = () => 164, Destroy = (sid, flags) => effects.Add($"destroy:{sid},{flags}"),
                RefreshOwner = owner => effects.Add($"R:{owner}"), Pre = (sid, flags) => effects.Add($"B:{sid},{flags}"),
            });
            body.PreDestroy(5, 0x400000);
            // Q는 Host의 Form 조회 관측이며 실제 Kernel 프로세스를 별도로 확인한다.
            string[] expectedEffects = row[3].Split(';').Where(value => !value.StartsWith("Q:", StringComparison.Ordinal)).ToArray();
            Assert.Equal(string.Join(';', expectedEffects), string.Join(';', effects));
            string[] images = row[4].Split(';');
            // 마지막 Damageable 진입의 다섯 슬롯을 원본 VT DWORD를 제외하고 비교한다.
            foreach ((int sid, int index) in new[] { (5, 0), (6, 1), (7, 2), (8, 3), (10, 4) })
            {
                string actual = Convert.ToHexString(pool.Slot(sid)).ToLowerInvariant();
                Assert.Equal(images[index][8..], actual.Substring(8, images[index].Length - 8));
            }
            Assert.Equal(row[6], string.Join(',', state.PlayerResults));
            // 사용한 Form은 실제 Host의 사건 24 프로세스여야 한다.
            for (int index = 0; index < Number("forms"); index++) Assert.Equal(24u, Assert.IsType<RegularProcess>(host.FromForm(12 + index)).Event());
            kernel.DrainOwnedForShutdown();
            checkedRows++;
        }
        Assert.Equal(96, checkedRows);
    }
}
