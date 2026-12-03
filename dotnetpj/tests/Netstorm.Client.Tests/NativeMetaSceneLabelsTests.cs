using System.Buffers.Binary;
using System.Text;
using Netstorm.Client;
using Netstorm.Client.Gump;

// 메타 구역의 세 이름표와 현재 기록·문자 문맥을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>한 구역의 통계·설명·번호 이름표 검사다.</summary>
public sealed class NativeMetaSceneLabelsTests
{
    /// <summary>번역 뒤 수정된 현재 구역을 읽고 세 종류의 이름표를 원본 순서로 부착한다.</summary>
    [Fact]
    public void BuildsThreeLabelsUsingCurrentRecord()
    {
        byte[] record = new byte[144];
        BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0, 4), 23);
        BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(4, 4), 1);
        BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(8, 4), 3);
        Encoding.Latin1.GetBytes("Cloud\0").CopyTo(record.AsSpan(0x5c));
        uint next = 0; var nodes = new Dictionary<uint, GumpCreateNode>(); var events = new List<string>();
        var label = new NativeMetaSceneLabelHooks
        {
            CreateText = () => { uint token = ++next; nodes[token] = new GumpCreateNode { BaseWidth = 20, BaseHeight = 8 }; events.Add($"create:{token}"); return token; },
            FitText = (token, _, _) => events.Add($"fit:{token}"), Gump = token => nodes[token],
            Reference = (token, sid) => events.Add($"ref:{token}:{sid}"),
            Attach = (token, x, y, parent, _) => { events.Add($"attach:{token}:{parent}"); Assert.Equal(-10, x); Assert.Equal(token == 3 ? -4 : 10, y); },
        };
        var hooks = new NativeMetaSceneLabelsHooks
        {
            Label = label,
            Translate = text =>
            {
                events.Add($"translate:{text}");
                if (text.StartsWith("Players")) BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(4, 4), 7);
                return text;
            },
            AppendText = (token, text, context, length) =>
            {
                events.Add($"text:{token}:{text}"); Assert.Equal(-1, length);
                Assert.Equal(token == 3 ? new uint[] { 2, 0, 2, 0, 0, 0, 1, 1 } : new uint[] { 2, 6, 7, 0, 0, 0, 1, 1 }, context);
            },
        };
        NativeMetaSceneLabels.Apply(record, 15, 7, 2, 0, () => 10, hooks);
        Assert.Equal(new[]
        {
            "create:1", "translate:Players:%d  Avg Level:%d", "text:1:Players:7  Avg Level:3", "fit:1", "ref:1:15", "attach:1:10",
            "create:2", "translate:%s", "text:2:Cloud", "fit:2", "ref:2:15", "attach:2:10",
            "create:3", "text:3:23", "fit:3", "ref:3:15", "attach:3:10",
        }, events);
        Assert.All(nodes.Values, node => Assert.Equal(19u, node.Depth));
    }

    /// <summary>통계가 없으면 통계 서식 호출을 생략하고 종단 없는 설명에서 앞선 효과를 유지한다.</summary>
    [Fact]
    public void InvalidDescriptionKeepsStatisticsPrefix()
    {
        byte[] record = new byte[144]; record.AsSpan(0x5c).Fill(65);
        uint next = 0; var events = new List<string>(); var node = new GumpCreateNode();
        var hooks = new NativeMetaSceneLabelsHooks
        {
            Label = new()
            {
                CreateText = () => { events.Add("create"); return ++next; },
                FitText = (_, _, _) => events.Add("fit"), Gump = _ => node,
                Reference = (_, _) => events.Add("reference"), Attach = (_, _, _, _, _) => events.Add("attach"),
            },
            Translate = text => { events.Add($"translate:{text}"); return text; },
            AppendText = (_, _, _, _) => throw new InvalidOperationException("잘못된 문자 호출"),
        };
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMetaSceneLabels.Apply(record, 15, 7, 2, 0, () => 10, hooks));
        Assert.Equal(new[] { "create", "fit", "reference", "attach", "create", "translate:%s" }, events);
    }
}
