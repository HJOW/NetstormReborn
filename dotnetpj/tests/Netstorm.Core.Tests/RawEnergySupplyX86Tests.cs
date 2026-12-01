using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문 에너지 공급의 반환·문자열·선택 목록을 두 정밀도 관측과 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>기대 결과를 계산하지 않고 실행기 입력과 독립 관측을 비교한다.</summary>
public sealed class RawEnergySupplyX86Tests
{
    /// <summary>원문 DWORD 목록을 읽는다.</summary>
    private static uint[] Words(string value) => value.Split(',').Select(X86Fixture.UInt).ToArray();
    /// <summary>빈 표시 또는 Latin1의 원본 바이트를 복원한다.</summary>
    private static string Decode(string value) => value == "-" ? "" : Encoding.Latin1.GetString(Convert.FromHexString(value));
    /// <summary>원본 ASCII 바이트 또는 빈 표시로 기록한다.</summary>
    private static string Encode(string value) => value.Length == 0 ? "-" : Convert.ToHexString(Encoding.Latin1.GetBytes(value)).ToLowerInvariant();
    /// <summary>관측 DWORD를 단정도로 해석한다.</summary>
    private static float Float(uint value) => BitConverter.UInt32BitsToSingle(value);

    /// <summary>원문 1058입력의 두 정밀도에서 반환·문자열·물리 선택 목록을 비교한다.</summary>
    [Fact]
    public void MatchesEveryOriginalEnergyObservation()
    {
        string[][] rows = X86Fixture.Read("energy-supply"); Assert.Equal(1058, rows.Length);
        X86Fixture.CheckRows(rows, row =>
        {
            uint[] v = Words(row[0]); if (v.Length != 30 || row.Length != 15) throw new InvalidDataException("에너지 원문 열 개수 오류");
            string available = Decode(row[1]), required = Decode(row[2]), remainder = "sentinel", take = "-";
            var pool = new RawSidPool(24000, false); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            var providers = new RawPostPopList { Entries = new uint[v[8]], Count = v[8] }; var selected = new RawPostPopList { Entries = new uint[v[7]], Count = v[23] }; uint[] storage = new uint[30], alliances = new uint[81];
            // 선택 용량 밖의 원문 인접 DWORD는 초기값 그대로 보관한다.
            for (int index = 0; index < 30; index++) { storage[index] = index % 2 == 0 ? 0u : (uint)(10 + index); if (index < selected.Entries.Length) selected.Entries[index] = storage[index]; }
            // 공급 소유자 행에서 요청 소유자 열만 설정한다.
            for (uint owner = 0; owner < 9; owner++) alliances[owner * 9 + v[9]] = (v[10] >> (int)owner) & 1;
            types[100].FootX = unchecked((int)v[12]); types[100].FootY = unchecked((int)v[13]); types[100].Flags2 = v[22];
            // 실제 공급 목록과 각 현재 raw 슬롯에 관측 입력만 채운다.
            for (uint index = 0; index < Math.Max(1u, v[8]); index++)
            {
                int sid = (int)(10 + index), kind = (int)(101 + index % 8); if (index < v[8]) providers.Entries[index] = (uint)sid; Span<byte> raw = pool.RawSlot(sid); raw.Fill(0xa5);
                BinaryPrimitives.WriteUInt32LittleEndian(raw, ((v[20] >> (int)(index % 32)) & 1) != 0 ? 0x501ea0u : 0x501dd0u); raw[10] = (byte)kind; raw[11] = (byte)v[24]; raw[34] = (byte)(v[21] != 0 ? 1 + index % 3 : v[9]); BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], v[25]); BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], v[26]);
                types[kind].FootX = unchecked((int)v[27]); types[kind].FootY = unchecked((int)v[28]); types[kind].Theme = v[29] == 0 ? (int)(index % 4) : v[29] == 1 ? 1 : 6 + (int)(index % 2);
            }
            var state = new EnergySupplyState { Special = v[1], Mission = v[2], UserCheat = v[3], Ignore = v[4], Editor = v[5], Allied = v[6], RadiusSquared = Float(v[16]) };
            var supply = new RawEnergySupply(pool, types, providers, selected, alliances, unchecked((int)v[17]), state, new() { Requirement = _ => required, ProviderEntry = RawEnergySupply.EnergyProviderEntry });
            uint result = 0; float x = Float(v[14]), y = Float(v[15]); int theme = unchecked((int)v[19]);
            if (v[0] == 0) result = supply.Match(ref available, required, out remainder, theme);
            else if (v[0] == 1) available = supply.Collect(x, y, 100, v[9], theme);
            else if (v[0] == 2) result = supply.EvaluateCurrent(ref available, x, y, 100, v[9]);
            else if (v[0] == 3) result = supply.Covers(10, x, y, Float(v[16])) ? 1u : 0u;
            else { uint sid = supply.TakeSource(); result = sid != 0 ? 1u : 0u; take = sid.ToString(); }
            // 실제 소유 용량만 복사해 원문의 인접 꼬리까지 비교한다.
            for (int index = 0; index < selected.Entries.Length; index++) storage[index] = selected.Entries[index];
            byte[] bytes = new byte[120];
            // 원문 30DWORD를 little endian 전체 바이트로 기록한다.
            for (int index = 0; index < storage.Length; index++) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(index * 4), storage[index]);
            string[] actual = [result.ToString(), Encode(available), Encode(remainder), selected.Count.ToString(), Convert.ToHexString(bytes).ToLowerInvariant(), take];
            // 두 번째 정밀도의 '-'는 첫 결과와 같다는 관측이다.
            for (int index = 0; index < actual.Length; index++) if (actual[index] != row[3 + index] || (row[9 + index] != "-" && actual[index] != row[9 + index])) return false;
            return true;
        });
    }
}
