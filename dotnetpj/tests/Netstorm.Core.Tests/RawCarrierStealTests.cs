using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 크리스탈 크랩의 정지·포획·후처리·수신 전체를 원본 1,105행과 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>cpppj CarrierStealTests의 전체 원본 관측을 제품 본체로 재생한다.</summary>
/// <remarks>2026-12-18 2.261에서 RawCarrierSteal 전체 본체 이식 검증용으로 추가했다.</remarks>
public sealed class RawCarrierStealTests
{
    /// <summary>원본과 같은 풀·공간·TYPE·전역 값을 보관하는 독립 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>원본과 같은 50BYTE 물리 저장소다.</summary>
        public readonly RawSidPool Pool = new(24000, true);
        /// <summary>실제 네 단계 후보 공간이다.</summary>
        public readonly RawSquidHash Hash = new();
        /// <summary>현재 188 TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>현재 역방향·정방향 동맹 81칸이다.</summary>
        public readonly uint[] Alliances = new uint[81];
        /// <summary>호출 사이에 다시 읽고 효과가 바꾸는 현재 전역 상태다.</summary>
        public readonly CarrierStealState State = new();
        /// <summary>이번 입력의 30개 DWORD 원본 관측이다.</summary>
        public uint[] Row = [];
        /// <summary>효과 호출 순서를 원본 형식으로 보관한다.</summary>
        private string _trace = "";
        /// <summary>송신 hook이 관찰한 마지막 명령 바이트 문자열이다.</summary>
        private string _packet = "-";
        /// <summary>Receive가 직접 받은 현재 명령 배열이며 hook이 같은 배열을 바꿀 수 있다.</summary>
        private byte[]? _currentPacket;

        /// <summary>지정 슬롯의 가변 50바이트를 원본 장면처럼 제공한다.</summary>
        public Span<byte> Raw(int sid) => Pool.RawSlot(sid);

        /// <summary>작은 little endian 값을 지정 폭만 기록한다.</summary>
        private static void Put(Span<byte> raw, int offset, uint value, int width = 4)
        {
            // 원본 낮은 바이트부터 기록한다.
            for (int index = 0; index < width; ++index) raw[offset + index] = (byte)(value >> (8 * index));
        }

        /// <summary>원본과 같은 소문자 16진수 문자열을 만든다.</summary>
        private static string Hex(ReadOnlySpan<byte> bytes) => Convert.ToHexString(bytes).ToLowerInvariant();

        /// <summary>호출 이름과 인자를 원본 trace 형식으로 덧붙인다.</summary>
        private void Event(string name, params uint[] values)
        {
            if (_trace.Length != 0) _trace += ';';
            _trace += name;
            // 각 인자를 부호 없이 십진수로 기록한다.
            foreach (uint value in values) _trace += ":" + value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>효과 위치와 입력 모드에 따라 원본과 같은 현재 raw/전역 변이를 적용한다.</summary>
        private void Mutate(string where)
        {
            uint mode = Row[17];
            // 최초 부모 내용물 조회 뒤 편집 모드를 켠다.
            if (mode == 1 && where == "find-parent") State.Editor = 1;
            // 기증자 내용물 조회 뒤 내용물을 사제로 바꾸고 현재 WORD를 1로 만든다.
            if (mode == 2 && where == "find-donor") { Put(Raw(52), 18, 158, 2); Raw(52)[12] = 1; }
            // 기증자 내용물 조회 뒤 현재 사제 TYPE 전역을 바꾼다.
            if (mode == 3 && where == "find-donor") State.PriestType = 154;
            // 분리 뒤 두 슬롯을 free로 만든다.
            if (mode == 4 && where == "detach") { Raw(52)[11] = 1; Raw(50)[11] = 1; }
            // 부착 뒤 기증자 TYPE을 바꾼다.
            if (mode == 5 && where == "attach") Raw(60)[10] = 71;
            // 미리보기 뒤 내용물 TYPE WORD를 155로 바꾼다.
            if (mode == 6 && where == "preview") Put(Raw(52), 18, 155, 2);
            // 방송 뒤 기증자 TYPE과 내용물 WORD를 함께 바꾼다.
            if (mode == 7 && where == "broadcast") { Raw(60)[10] = 71; Put(Raw(52), 18, 155, 2); }
            // 이동 제거 뒤 내용물 TYPE WORD를 155로 바꾼다.
            if (mode == 8 && where == "remove") Put(Raw(52), 18, 155, 2);
            // 음향 뒤 내용물 WORD를 바꾸고 권한을 끈다.
            if (mode == 9 && where == "sound") { Put(Raw(52), 18, 155, 2); State.Boss = false; }
            // 분리 hook 안에서 같은 명령 배열의 부모 WORD를 61로 바꾼다.
            if (mode == 10 && where == "detach" && _currentPacket is not null) Put(_currentPacket, 4, 61, 2);
            // 부착 hook 안에서 같은 명령 배열의 부모 WORD를 60으로 바꾼다.
            if (mode == 11 && where == "attach" && _currentPacket is not null) Put(_currentPacket, 4, 60, 2);
            // 정기 예약 hook 안에서 권한을 끄고 extra를 9로 만든다.
            if (mode == 12 && where == "allocation") { State.Boss = false; Raw(50)[40] = 9; }
            // 운반체 검사 hook 안에서 권한을 켜고 extra를 4로 만든다.
            if (mode == 13 && where == "check") { State.Boss = true; Raw(50)[40] = 4; }
        }

        /// <summary>입력 30개 DWORD로 슬롯·공간·TYPE·전역 초기 상태를 원본과 같게 만든다.</summary>
        public void Prepare(uint[] row)
        {
            Row = row;
            if (row.Length != 30) throw new ArgumentException("원본 관측 입력은 30개 DWORD여야 한다", nameof(row));
            State.Boss = row[1] != 0; State.Editor = row[2]; State.LocalOwner = row[23]; State.HaltCounter = row[24];
            State.CarrierType = row[21]; State.PriestType = row[22];
            State.Header = new FormPacketHeader((byte)row[19], (byte)row[18], (ushort)row[20]);
            State.Alliances = Alliances;
            _trace = ""; _packet = "-"; _currentPacket = null;
            Hash.Reset();
            Array.Clear(Alliances); Alliances[row[6] * 9 + row[7]] = row[8]; Alliances[row[7] * 9 + row[6]] = row[9];
            // 모든 TYPE은 한 칸 발자국으로 두고 입력이 고른 TYPE 플래그만 바꾼다.
            foreach (OriginalTypeRecord type in Types) { type.FootX = 1; type.FootY = 1; type.Flags2 = 0; }
            Types[row[10]].Flags2 = row[5]; Types[154].Flags2 = row[16]; Types[158].Flags2 = row[16]; Types[155].Flags2 = row[16] ^ 0x8000u;
            // 원본과 같은 네 슬롯에 미사용 바이트 패턴 a5를 채운다.
            foreach (int sid in new[] { 50, 52, 60, 61 })
            {
                Span<byte> raw = Raw(sid);
                raw.Fill(0xa5); Put(raw, 0, 0x12200000);
                raw[10] = (byte)(sid == 50 ? 156u : sid == 52 ? 6u : sid == 60 ? row[10] : 71u);
                raw[11] = (byte)(sid == 52 ? row[15] : sid == 50 ? row[14] : 0u);
                raw[34] = (byte)(sid == 50 ? row[6] : sid == 60 ? row[7] : sid == 52 ? 0u : 2u);
                raw[40] = (byte)(sid == 50 ? row[26] : 0u);
                Put(raw, 14, BitConverter.SingleToUInt32Bits(20.75f)); Put(raw, 18, BitConverter.SingleToUInt32Bits(21.5f));
            }
            Put(Raw(52), 18, row[12], 2); Raw(52)[12] = (byte)row[13];
            int[] chain = row[4] == 0 ? [50] : row[4] == 1 ? [60, 50] : [61, 60, 50];
            // 같은 버킷 체인의 다음 연결을 설치한다.
            for (int index = 0; index < chain.Length; ++index)
                Put(Raw(chain[index]), 4, index + 1 < chain.Length ? (uint)chain[index + 1] : 0u, 2);
            Hash.Bucket(1, 20.75f, 21.5f) = (ushort)chain[0];
        }

        /// <summary>Receive 시험에서 같은 명령 배열을 hook이 바꿀 수 있도록 등록한다.</summary>
        public void SetCurrentPacket(byte[] packet) => _currentPacket = packet;

        /// <summary>원본과 같은 큰 하위 효과를 기록하고 현재 raw/전역 변이를 실행한다.</summary>
        public CarrierStealHooks Hooks() => new()
        {
            CommonHalt = sid => { Event("B", (uint)sid); return Row[29]; },
            AllocateRegular = () => { Event("N", 0x28); Mutate("allocation"); return Row[27] != 0; },
            Regular = (sid, ev, payload) => Event("R", (uint)sid, ev, BitConverter.SingleToUInt32Bits(payload)),
            Check = sid => { Event("K", (uint)sid); Mutate("check"); },
            DamageablePostPop = (sid, flags) => Event("Z", (uint)sid, flags),
            Find = (sid, mask, kind, index) =>
            {
                Event("F", (uint)sid, mask, kind, index); Mutate(sid == 50 ? "find-parent" : "find-donor");
                return (int)(ushort)(sid == 50 ? Row[3] : sid == 60 && Row[11] != 0 ? 52u : 0u);
            },
            Detach = (sid, flags) => { Event("D", (uint)sid, flags); Mutate("detach"); },
            Attach = (sid, parent, flags) => { Event("A", (uint)sid, (uint)parent, flags); Mutate("attach"); },
            Preview = sid => { Event("P", (uint)sid); Mutate("preview"); },
            Broadcast = bytes => { _packet = Hex(bytes.Span); if (_trace.Length != 0) _trace += ';'; _trace += "S:" + _packet; Mutate("broadcast"); },
            MovementType = type => { Event("M", type, 0, 1); return 40u; },
            RemoveMovement = (sid, type) => { Event("X", (uint)sid, type, 0, 1); Mutate("remove"); },
            GoHome = sid => Event("H", (uint)sid),
            Sound = (name, loop, volume, pan, priority, limit) =>
            {
                if (_trace.Length != 0) _trace += ';';
                _trace += "W:" + name;
                // 원본 다섯 unsigned 인자를 모두 기록한다.
                foreach (uint value in new[] { loop, volume, pan, priority, limit }) _trace += ":" + value.ToString(CultureInfo.InvariantCulture);
                Mutate("sound");
            },
        };

        /// <summary>현재 전역과 반환 값을 원본 상태 문자열로 만든다.</summary>
        public string StateText(uint result) => string.Join(',', new[]
        {
            result, State.Boss ? 1u : 0u, State.Editor, State.PriestType, State.HaltCounter,
        }.Select(value => value.ToString(CultureInfo.InvariantCulture)));

        /// <summary>관찰한 trace와 송신 문자열을 원본 열 형식으로 돌려준다.</summary>
        public string TraceText => _trace.Length == 0 ? "-" : _trace;
        /// <summary>송신 hook이 관찰한 명령 문자열이다.</summary>
        public string PacketText => _packet;

        /// <summary>네 슬롯의 전체 50바이트를 원본 순서의 소문자 16진수로 돌려준다.</summary>
        public string RawText => string.Join(',', new[] { 50, 52, 60, 61 }.Select(sid => Hex(Pool.Slot(sid))));
    }

    /// <summary>원본 1,105개 입력 전체의 효과·상태·raw·송신 바이트를 두 정밀도와 대조한다.</summary>
    [Fact]
    public void MatchesIndependentNativeRows()
    {
        var scene = new Scene(); int count = 0;
        // 기대값은 원본 출력 열에서만 읽고 제품 로직으로 생성하지 않는다.
        foreach (string[] fields in X86Fixture.Read("carrier-steal"))
        {
            Assert.Equal(9, fields.Length);
            uint[] row = fields[0].Split(',').Select(X86Fixture.UInt).ToArray();
            scene.Prepare(row);
            var body = new RawCarrierSteal(scene.Pool, scene.Hash, scene.Types, scene.State, scene.Hooks());
            uint result = 0;
            int kind = (int)row[0];
            if (kind == 0) result = body.Try(50);
            else if (kind == 2) result = body.Halt(50);
            else if (kind == 3) body.PostPop(50, row[25]);
            else
            {
                byte[] packet = new byte[10];
                packet[0] = (byte)(row[18] & 0x7f); packet[1] = (byte)row[19];
                BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), (ushort)row[20]);
                BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), 50);
                BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), 52);
                BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(8), 60);
                scene.SetCurrentPacket(packet);
                body.Receive(scene.State.LocalOwner, 0, packet);
            }
            Assert.Equal(fields[1], scene.TraceText);
            Assert.Equal(fields[2], scene.StateText(result));
            Assert.Equal(fields[3], scene.RawText);
            Assert.Equal(fields[4], scene.PacketText);
            Assert.Equal(fields[1], fields[5]); Assert.Equal(fields[2], fields[6]);
            Assert.Equal(fields[3], fields[7]); Assert.Equal(fields[4], fields[8]);
            count++;
        }
        Assert.Equal(1105, count);
    }

    /// <summary>비권한 조기 종료와 도달한 누락 장치·잘못된 명령 길이를 구분한다.</summary>
    [Fact]
    public void LazyBoundariesAndPacketBounds()
    {
        var scene = new Scene();
        var steal = new RawCarrierSteal(scene.Pool, scene.Hash, scene.Types, scene.State, new());
        Assert.Equal(10u, steal.Try(50));
        Assert.Same(scene.Pool, steal.Pool);
        var parents = new List<int>();
        var shared = new RawCarrierSteal(scene.Pool, scene.Hash, scene.Types, scene.State, new()
        {
            CommonHalt = parent => { parents.Add(parent); return 11u; },
        });
        Assert.Equal(11u, shared.Halt(50)); Assert.Equal(11u, shared.Halt(60));
        Assert.Equal(11u, shared.Halt(50)); Assert.Equal(10u, shared.Halt(60));
        Assert.Equal(0u, scene.State.HaltCounter);
        Assert.Equal(new[] { 50, 60, 50 }, parents);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Raw(50), 0x503f20);
        Assert.True(shared.Handles(50));
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Raw(50), 0x503ff0);
        Assert.True(shared.Handles(50));
        scene.State.Boss = true;
        Assert.Throws<InvalidOperationException>(() => steal.Try(50));
        Assert.Throws<ArgumentException>(() => steal.Receive(0, 0, new byte[7]));
    }
}
