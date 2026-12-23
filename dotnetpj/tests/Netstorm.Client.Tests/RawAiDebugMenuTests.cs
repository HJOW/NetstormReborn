using System.Buffers.Binary;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Xunit;

// 원문 413dd0 AI 디버그 메뉴 이식(RawAiDebugMenu)의 단락·작성 순서 시험이다. (2026-12-24 DN 2.429 R6-05에서 추가)
namespace Netstorm.Client.Tests;

/// <summary>AI 디버그 메뉴의 단락 조건과 cpp와 같은 항목 순서를 고정한다.</summary>
/// <remarks>근거: cpppj client/RawAiDebugMenu.cpp. 2026-12-24 DN 2.429에서 추가했다.</remarks>
public sealed class RawAiDebugMenuTests
{
    /// <summary>기록용 메뉴 작성기와 읽기를 만든다.</summary>
    private static (AiDebugMenuReads Reads, AiDebugMenuHooks Hooks, List<string> Log) Scene(uint checking, uint brain, byte[] body)
    {
        var log = new List<string>();
        byte[] player = new byte[9 * 180];
        BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(2 * 180 + 0xb0), brain);
        uint taken = 100;
        var reads = new AiDebugMenuReads
        {
            Checking = () => checking,
            Player = owner => player.AsMemory(checked((int)owner * 180), 180),
            Body = token => token == brain ? body : throw new InvalidOperationException("다른 brain"),
            Debug = address => address == 0x52f3d4 ? 29u : 0u,
            Command = address => address switch { 0x542a34 => 0xd0u, 0x542a38 => 0xd1u, _ => 0x78u },
        };
        var hooks = new AiDebugMenuHooks
        {
            Format = (width, pattern, arguments) => $"{width}:{pattern.Replace("%d", arguments[0].Number.ToString(System.Globalization.CultureInfo.InvariantCulture)).Replace("%s", arguments[0].Text)}",
            Header = value => log.Add("H " + value.TrimEnd('\n')),
            Checked = (check, label, command, parameter, include, enabled) => log.Add($"C {(check ? 1 : 0)} {label} {command:x} {parameter:x}"),
            Begin = _ => log.Add("B"),
            Take = () => taken++,
            Submenu = (label, child, enabled, check) => log.Add($"S {label} {child}"),
        };
        return (reads, hooks, log);
    }

    /// <summary>showSoftAsserts가 0이거나 brain이 없으면 아무것도 쓰지 않는다.</summary>
    [Fact]
    public void ShortCircuitsWithoutCheckingOrBrain()
    {
        var off = Scene(0, 7, new byte[0xb04]);
        RawAiDebugMenu.Open(2, off.Reads, off.Hooks);
        Assert.Empty(off.Log);
        var noBrain = Scene(1, 0, new byte[0xb04]);
        RawAiDebugMenu.Open(2, noBrain.Reads, noBrain.Hooks);
        Assert.Empty(noBrain.Log);
        RawAiDebugMenu.Open(0, off.Reads, off.Hooks);
        Assert.Throws<ArgumentOutOfRangeException>(() => RawAiDebugMenu.Open(9, Scene(1, 7, new byte[0xb04]).Reads, off.Hooks));
    }

    /// <summary>켜져 있으면 머리·진단 7행·파라미터 하위 메뉴를 원문 순서로 쓴다.</summary>
    [Fact]
    public void WritesOriginalOrder()
    {
        byte[] body = new byte[0xb04];
        BinaryPrimitives.WriteInt32LittleEndian(body.AsSpan(0x2d8), 1234); BinaryPrimitives.WriteUInt32LittleEndian(body.AsSpan(0x2d4), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(body.AsSpan(0x220), 0x40000000); BinaryPrimitives.WriteUInt32LittleEndian(body.AsSpan(0x230), 6);
        var scene = Scene(1, 7, body);
        RawAiDebugMenu.Open(2, scene.Reads, scene.Hooks);
        Assert.Equal("H NOT INITIALIZED", scene.Log[0]);
        Assert.Equal("H 80:~kMoney=1234~.", scene.Log[1]);
        Assert.Equal("H 80:~kGoal=Geyser~.", scene.Log[2]);
        Assert.Equal("C 0 AI Reporting d0 2", scene.Log[3]);
        Assert.Equal("B", scene.Log[4]);
        Assert.Equal("C 1 Debug Build d1 52f3d4", scene.Log[8]);
        Assert.Equal("S AI Debug 100", scene.Log[12]);
        Assert.Contains("C 1 2 78 20002", scene.Log);
        Assert.Contains("C 1 6 78 60022", scene.Log);
        Assert.Equal("S AI Parameters 106", scene.Log[^1]);
        Assert.Equal(24, scene.Log.Count(line => line.StartsWith("C ", StringComparison.Ordinal)));
        Assert.Equal(7, scene.Log.Count(line => line == "B"));
    }
}
