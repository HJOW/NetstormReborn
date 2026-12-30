using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Client.Gump;
using Netstorm.Client.Scripting;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 MoveDialogTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>대본 창 이동 명령을 원본 PE에서 얻은 73행과 대조한다. cpppj/tests/MoveDialogTests.cpp와 같은 자료를 쓴다. (2026-12-25 DN 2.466)</summary>
public sealed class MoveDialogTests
{
    /// <summary>좌표의 비트·떼기와 붙이기 순서·건드리지 않는 필드가 모든 행에서 원본과 같다.</summary>
    [Fact]
    public void MatchesOriginalRows()
    {
        int count = 0; // 실제로 비교한 행 수다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "move-dialog-x86.tsv"))) // 원본 관찰 한 행씩이다.
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] row = line.Split('\t');
            uint[] v = row[1].Split(',').Select(text => uint.Parse(text, CultureInfo.InvariantCulture)).ToArray();
            string where = row[0] == "-" ? "" : string.Concat(Convert.FromHexString(row[0]).Select(b => (char)b));
            byte[] expected = Convert.FromHexString(row[2]);
            var node = new GumpCreateNode { Width = F(v[3]), Height = F(v[4]), X = F(v[5]), Y = F(v[6]), Flags = 0x71717171, Depth = 0x7171 };
            var size = (Width: unchecked((int)v[1]), Height: unchecked((int)v[2]));
            string events = "";
            MoveDialog.Run(v[0] == 0 ? null : node, where, () => size, () =>
            {
                events = "P";
                if (v[7] == 0) return;
                size = (1920, 1080); // 떼는 동안 화면과 창이 바뀌는 행이다.
                node.Width = 123.5f; node.Height = 222.25f; node.X = -10.5f; node.Y = 12.25f;
            }, (x, y) => events += $";A:{B(x):x8},{B(y):x8},00000000,00000000");
            // 기대 바이트의 지정 오프셋에서 DWORD를 읽는다.
            uint At(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(expected.AsSpan(offset));
            Assert.Equal((At(0x3c), At(0x40), At(0x4c), At(0x50)), (B(node.Width), B(node.Height), B(node.X), B(node.Y)));
            Assert.Equal((0x71717171u, 0x7171u), (node.Flags, node.Depth));
            Assert.Equal(row[3], events.Length == 0 ? "-" : events);
            count++;
        }
        Assert.Equal(73, count);
        Assert.Equal(MoveDialog.Command, DialogScriptCommands.Lookup("MoveDialog"));

        // DWORD 비트를 float 값으로 바꾼다.
        static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);
        // float 값의 비트를 DWORD로 바꾼다.
        static uint B(float value) => BitConverter.SingleToUInt32Bits(value);
    }
}
