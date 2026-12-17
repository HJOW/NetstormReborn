using System.Buffers.Binary;
using Netstorm.Core.Original;

// 제단 해방 부모의 독립 CPU 관측과 선택된 장치의 실패 접두를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>실제 부모의 진단·저장 SID·현재 프레임 순서를 검증한다.</summary>
public sealed class RawAltarReleaseParentTests
{
    /// <summary>원본 관측의 입력 바이트와 외부 장치만 구성한다.</summary>
    private sealed class Scene
    {
        /// <summary>원본 관측과 같은 제단 원시 바이트다.</summary>
        public readonly byte[] Raw = new byte[50];
        /// <summary>진단과 조회 장치가 공유하는 현재 값이다.</summary>
        public uint Checking, Found, Capacity, FrameBase, Action, Directions;
        /// <summary>첫 번째와 두 번째 방향 조회의 독립 입력이다.</summary>
        public int First, Second;
        /// <summary>장치 호출을 원본 관측 형식으로 누적한다.</summary>
        public string Events = "";
        /// <summary>부모가 사용할 외부 장치다.</summary>
        public readonly AltarReleaseParentHooks Hooks;
        /// <summary>진단 관문에서 현재 입력을 읽는 비소유 뷰다.</summary>
        public readonly RawCheckingFlag Flag = new();

        /// <summary>관측 행의 입력과 동일한 바이트·호출 장치를 만든다.</summary>
        public Scene(string[] row)
        {
            First = int.Parse(row[1]); Second = int.Parse(row[2]); Checking = uint.Parse(row[3]);
            Found = uint.Parse(row[4]); Capacity = uint.Parse(row[5]); FrameBase = uint.Parse(row[6]); Action = uint.Parse(row[7]);
            // 예약 바이트까지 원본 입력을 보존한다.
            for (int i = 0; i < Raw.Length; i++) Raw[i] = unchecked((byte)(i * 7 + 19));
            Put(0, 0x61f000); Raw[10] = 164; Raw[11] = 0; Put(14, 0x3fa00000); Put(18, 0xc0200000); Put(36, 0x55667788);
            Flag.Bind(() => Checking);
            Hooks = new()
            {
                FindDais = sid =>
                {
                    Assert.Equal(50, sid);
                    uint found = Found;
                    Events += $"F,{Get(14)},{Get(18)},165,{found};";
                    if ((Action & 1) != 0) { Checking = 0x80000000; Put(14, 0x40b00000); Put(18, 0x40d00000); }
                    return (int)found;
                },
                Direction = sid =>
                {
                    Assert.Equal(50, sid);
                    int result = Directions != 0 ? Second : First;
                    Events += $"G,{Directions},{result};";
                    if (Directions == 0 && (Action & 2) != 0) Checking = 0;
                    Directions++;
                    return result;
                },
                Assertion = (expression, file, line) =>
                {
                    Events += $"A,{line}:{expression}:{file};";
                    if ((Action & 4) != 0) { Checking = 0; Capacity = 2; Raw[10] = 165; Put(14, 0x40700000); Put(18, 0x40900000); }
                    if ((Action & 32) != 0) Found = Found != 0 ? 0u : 127u;
                },
                Valid = sid => sid > 0 && sid < Capacity,
                Release = sid =>
                {
                    Events += $"R,{sid};";
                    if ((Action & 8) != 0) { Raw[10] = 166; Put(14, 0x40900000); Capacity = 1; Found = 0; }
                },
                Unpop = (sid, flags) =>
                {
                    Assert.Equal(50, sid); Assert.Equal(0u, flags); Events += "U,50,0;";
                    if ((Action & 16) != 0) { Raw[10] = 167; Put(18, 0xc0d00000); }
                },
                PlainP = sid =>
                {
                    Assert.Equal(50, sid);
                    uint frame = unchecked(FrameBase + Raw[10] * 17u);
                    Events += $"T,{Raw[10]},{frame};"; Put(36, frame);
                },
                Repop = (sid, flags) => { Assert.Equal(50, sid); Assert.Equal(0u, flags); Events += "P,50,0;"; },
            };
        }

        /// <summary>관측의 리틀엔디언 DWORD를 입력 바이트에 쓴다.</summary>
        private void Put(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(Raw.AsSpan(offset), value);
        /// <summary>관측 장치가 현재 좌표 비트를 읽는다.</summary>
        private uint Get(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(Raw.AsSpan(offset));
        /// <summary>부모를 실행하고 원본 관측과 같은 출력 필드를 반환한다.</summary>
        public string[] Run()
        {
            RawAltarReleaseParent.Run(50, Flag, Hooks);
            return [Convert.ToHexString(Raw).ToLowerInvariant(), Checking.ToString(), Found.ToString(), Capacity.ToString(), Directions.ToString(), Events.Length == 0 ? "-" : Events];
        }
    }

    /// <summary>1,596개 실제 CPU 관측에서 전체 바이트와 장치 호출을 비교한다.</summary>
    [Fact]
    public void MatchesNativeReleaseParent()
    {
        int count = 0;
        // 관측 행의 기대값을 변경하지 않고 각 원시 입력으로 실행한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "altar-release-parent-hardware-x86.tsv")))
        {
            if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;
            string[] row = line.Split('\t');
            Assert.Equal(14, row.Length);
            string[] actual = new Scene(row).Run();
            Assert.True(row.Skip(8).SequenceEqual(actual), $"관측 행 {row[0]} 기대 {string.Join('|', row.Skip(8))} 실제 {string.Join('|', actual)}");
            count++;
        }
        Assert.Equal(1596, count);
    }

    /// <summary>미선택 장치는 요구하지 않고 선택 실패의 선행 효과는 보존한다.</summary>
    [Fact]
    public void SelectedDeviceFailuresPreservePrefix()
    {
        string[] row = ["0", "12", "0", "0", "0", "128", "7", "0"];
        var skipped = new Scene(row);
        skipped.Hooks.Direction = null; skipped.Hooks.Assertion = null; skipped.Hooks.Release = null;
        skipped.Run();
        Assert.Equal(0u, skipped.Directions);
        Assert.Equal(2795u, BinaryPrimitives.ReadUInt32LittleEndian(skipped.Raw.AsSpan(36)));

        row[3] = "2147483648";
        var missing = new Scene(row); missing.Hooks.Assertion = null;
        Assert.Throws<InvalidOperationException>(() => missing.Run());
        Assert.Equal(1u, missing.Directions); Assert.DoesNotContain("U,", missing.Events);
        Assert.Equal(0x55667788u, BinaryPrimitives.ReadUInt32LittleEndian(missing.Raw.AsSpan(36)));

        var stopped = new Scene(row);
        stopped.Hooks.Assertion = (_, _, _) => { stopped.Checking = 0; stopped.Raw[10] = 165; throw new InvalidOperationException("진단 중단"); };
        Assert.Throws<InvalidOperationException>(() => stopped.Run());
        Assert.Equal(0u, stopped.Checking); Assert.Equal(165, stopped.Raw[10]);
        Assert.Equal(0x55667788u, BinaryPrimitives.ReadUInt32LittleEndian(stopped.Raw.AsSpan(36)));

        row[3] = "0";
        var noRepop = new Scene(row); noRepop.Hooks.Repop = null;
        Assert.Throws<InvalidOperationException>(() => noRepop.Run());
        Assert.Contains("U,50,0;", noRepop.Events);
        Assert.Equal(2795u, BinaryPrimitives.ReadUInt32LittleEndian(noRepop.Raw.AsSpan(36)));
    }
}
