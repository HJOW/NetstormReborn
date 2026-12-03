using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Tests;

// cpppj Spring 본체의 독립 관측과 고정 간격 경계를 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 바이트와 현재 시계의 Spring 이동을 검증한다.</summary>
public sealed class NativeSpring3dTests
{
    /// <summary>단정도 입력을 원문 비정렬 필드에 쓴다.</summary>
    private static void PutFloat(byte[] bytes, int offset, float value) => BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(offset, 4), value);

    /// <summary>독립 cpppj 실행의 1024개 전체 필드와 진행 여부를 비교한다.</summary>
    [Fact]
    public void CurrentFieldsMatchCppObservations()
    {
        string[][] rows = X86Fixture.ReadFile("native-spring3d-cpp.tsv"); Assert.Equal(1024, rows.Length);
        uint[] flags = [4, 8, 12, 28];
        // 각 입력은 별도의 실제 0x5c바이트와 현재 전역으로 실행한다.
        for (int serial = 0; serial < rows.Length; serial++)
        {
            int i = serial % 512; bool speed = serial >= 512;
            byte[] bytes = new byte[0x5c]; Array.Fill(bytes, (byte)0xa5);
            double now = 10; uint fast = (uint)(i & 1); float camera = i % 9 - 4;
            var spring = new NativeSpring3d(bytes, () => now, () => fast, () => camera); spring.Initialize();
            PutFloat(bytes, 0x0c, (i % 13 - 6) * .25f); PutFloat(bytes, 0x10, (i % 11 - 5) * .5f); PutFloat(bytes, 0x14, i % 7 - 3);
            spring.Target((i % 19 - 9) * .2f, (i % 17 - 8) * .25f, i % 15 - 7, flags[i % 4]);
            // 두 번째 묶음은 큰 초기 속도와 가속으로 속도 제한 경로를 실행한다.
            if (speed)
            {
                PutFloat(bytes, 0x20, .5f); PutFloat(bytes, 0x3c, (i % 21 - 10) * 2.0f);
                PutFloat(bytes, 0x40, (i % 17 - 8) * 3.0f); PutFloat(bytes, 0x30, i % 5 - 2); PutFloat(bytes, 0x34, i % 7 - 3);
            }
            now = 10.0 + (double)(i % 150) / (speed ? 60.0 : 300.0); bool advanced = spring.Advance();
            Assert.Equal("S" + serial, rows[serial][0]); Assert.Equal(rows[serial][1] == "1", advanced);
            Assert.Equal(rows[serial][2], Convert.ToHexStringLower(bytes));
        }
    }

    /// <summary>정확한 한 간격은 대기하고 다음 표현 가능한 시각에서만 진행한다.</summary>
    [Fact]
    public void ExactStepDoesNotAdvance()
    {
        double now = 0; byte[] bytes = new byte[0x5c]; var spring = new NativeSpring3d(bytes, () => now, () => 0, () => 0);
        spring.Initialize(); spring.Target(0, 0, 2, 8); now = 1.0 / 30.0;
        Assert.False(spring.Advance()); now = double.BitIncrement(now); Assert.True(spring.Advance());
    }
}
