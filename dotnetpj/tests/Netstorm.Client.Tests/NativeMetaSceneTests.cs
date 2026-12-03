using System.Buffers.Binary;
using System.Text;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 전체 메타 장면의 현재 구역 순회·두 링·마지막 예약을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 구역과 마커 장치를 연결한 장면 본체 검사다.</summary>
public sealed class NativeMetaSceneTests
{
    /// <summary>현재 구역 기록에 양수 상태를 쓴다.</summary>
    private static void SetZone(byte[] zones, int index, uint zone) => BinaryPrimitives.WriteUInt32LittleEndian(zones.AsSpan(index * 144, 4), zone);
    /// <summary>현재 구역 기록의 마커 SID를 읽는다.</summary>
    private static uint Sid(byte[] zones, int index) => BinaryPrimitives.ReadUInt32LittleEndian(zones.AsSpan(index * 144 + 0x4c, 4));

    /// <summary>자기 구역을 건너뛰고 두 링의 순서대로 세 마커와 후행 예약을 처리한다.</summary>
    [Fact]
    public void BuildsTwoRingsAndConsumesCurrentPending()
    {
        byte[] zones = new byte[7344]; SetZone(zones, 1, 1); SetZone(zones, 2, 2); SetZone(zones, 3, 3); SetZone(zones, 50, 50);
        var challenge = new ClientChallengeGlobals(); challenge.Projection.Camera.Sine = 0;
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        var pending = new UIntBox { Value = 1 };
        var globals = new NativeMetaSceneGlobals
        {
            Challenge = challenge, Zones = zones, View = new(renderer, new(0, 0, 640, 480), 1024, 768),
            GeometryMode = () => 0, ScreenFlags = () => 0, GlyphType = () => 161, Zone = () => 1, Target = () => (0, 0), Pending = pending,
        };
        var pool = new Dictionary<uint, byte[]>(); var events = new List<string>(); uint next = 9;
        var hooks = new NativeMetaSceneHooks
        {
            Prepare = () => { events.Add("prepare"); return new MetaScenePreparation(3, 7, 2, 0, 22); },
            Marker = new()
            {
                Create = (_, _) => { uint sid = ++next; pool[sid] = new byte[50]; events.Add($"create:{sid}"); return sid; },
                FrameCount = _ => 1, SelectFrame = _ => 0, Raw = sid => pool[sid],
                SetKind = (sid, index) => events.Add($"kind:{sid}:{index}"), Move = (sid, _, _, _) => events.Add($"move:{sid}"),
            },
            Labels = (_, sid, context) => { Assert.Equal(7u, context.White); events.Add($"labels:{sid}"); },
            ResetCamera = () => { events.Add("reset"); pending.Value = 9; },
        };
        NativeMetaScene.Build(globals, hooks);
        Assert.Equal(0u, Sid(zones, 1)); Assert.Equal(10u, Sid(zones, 2)); Assert.Equal(11u, Sid(zones, 3)); Assert.Equal(12u, Sid(zones, 50));
        Assert.Equal(0u, pending.Value);
        Assert.Equal(new[] { "prepare", "create:10", "kind:10:2", "move:10", "labels:10", "create:11", "kind:11:3", "move:11", "labels:11", "create:12", "kind:12:50", "move:12", "labels:12", "reset" }, events);
    }

    /// <summary>두 링의 실제 범위를 넘으면 진단하고 앞선 마커와 예약을 유지한다.</summary>
    [Fact]
    public void ThirdZeroCapacityMarkerPreservesFailurePrefix()
    {
        byte[] zones = new byte[7344]; SetZone(zones, 1, 1); SetZone(zones, 2, 2); SetZone(zones, 3, 3); SetZone(zones, 4, 4);
        var challenge = new ClientChallengeGlobals(); challenge.Projection.Camera.Sine = 0;
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        var pending = new UIntBox { Value = 1 }; var pool = new Dictionary<uint, byte[]>(); uint next = 9; int assertions = 0;
        var globals = new NativeMetaSceneGlobals
        {
            Challenge = challenge, Zones = zones, View = new(renderer, new(0, 0, 640, 480), 1024, 768),
            GeometryMode = () => 0, ScreenFlags = () => 0, GlyphType = () => 161, Zone = () => 1, Target = () => (0, 0), Pending = pending,
        };
        var hooks = new NativeMetaSceneHooks
        {
            Prepare = () => new MetaScenePreparation(3, 7, 2, 0, 0),
            Marker = new()
            {
                Create = (_, _) => { uint sid = ++next; pool[sid] = new byte[50]; return sid; },
                FrameCount = _ => 1, SelectFrame = _ => 0, Raw = sid => pool[sid], SetKind = (_, _) => { }, Move = (_, _, _, _) => { },
            },
            Labels = (_, _, _) => { }, Assertion = (expression, file, line) => { assertions++; Assert.Equal("rIndex < CL_NUM_ZONE_RINGS", expression); Assert.Equal(".\\Metadisplay.cpp", file); Assert.Equal(0x681u, line); },
        };
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMetaScene.Build(globals, hooks));
        Assert.Equal(1, assertions); Assert.Equal(10u, Sid(zones, 2)); Assert.Equal(11u, Sid(zones, 3)); Assert.Equal(0u, Sid(zones, 4)); Assert.Equal(1u, pending.Value);
    }

    /// <summary>보이는 구역의 마커에서 실제 세 이름표 본체까지 순서대로 연결한다.</summary>
    [Fact]
    public void BuildsMarkerAndThreeLabelsTogether()
    {
        byte[] zones = new byte[7344]; SetZone(zones, 1, 1); SetZone(zones, 2, 2);
        BinaryPrimitives.WriteInt32LittleEndian(zones.AsSpan(2 * 144 + 4, 4), 2);
        BinaryPrimitives.WriteInt32LittleEndian(zones.AsSpan(2 * 144 + 8, 4), 3);
        Encoding.Latin1.GetBytes("Rain\0").CopyTo(zones.AsSpan(2 * 144 + 0x5c));
        var challenge = new ClientChallengeGlobals(); challenge.Projection.Camera.Sine = 0;
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        var globals = new NativeMetaSceneGlobals
        {
            Challenge = challenge, Zones = zones, View = new(renderer, new(0, 0, 640, 480), 1024, 768),
            GeometryMode = () => 0, ScreenFlags = () => 0, GlyphType = () => 161, Zone = () => 1, Target = () => (0, 0), Pending = new(),
        };
        var raw = new byte[50]; var nodes = new Dictionary<uint, GumpCreateNode>(); var texts = new List<string>(); uint next = 0;
        var labels = new NativeMetaSceneLabelsHooks
        {
            Label = new()
            {
                CreateText = () => { uint token = ++next; nodes[token] = new GumpCreateNode(); return token; },
                FitText = (_, _, _) => { }, Gump = token => nodes[token], Reference = (_, _) => { }, Attach = (_, _, _, _, _) => { },
            },
            Translate = value => value, AppendText = (_, value, _, _) => texts.Add(value),
        };
        var hooks = new NativeMetaSceneHooks
        {
            Prepare = () => new MetaScenePreparation(1, 7, 2, 0, 22),
            Marker = new() { Create = (_, _) => 10, FrameCount = _ => 1, SelectFrame = _ => 0, Raw = _ => raw, SetKind = (_, _) => { }, Move = (_, _, _, _) => { } },
            Labels = (record, sid, context) => NativeMetaSceneLabels.Apply(record, sid, context.White, context.Green, context.Black, () => 1, labels),
        };
        NativeMetaScene.Build(globals, hooks);
        Assert.Equal(10u, Sid(zones, 2));
        Assert.Equal(new[] { "Players:2  Avg Level:3", "Rain", "2" }, texts);
        Assert.Equal(3, nodes.Count);
        Assert.All(nodes.Values, node => Assert.Equal(19u, node.Depth));
    }
}
