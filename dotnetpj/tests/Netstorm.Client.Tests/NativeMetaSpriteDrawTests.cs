using System.Buffers.Binary;
using System.Text;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Tests;

// 원본 C++ 메타 섬 그림과 현재 CS·배율 경계를 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 타입·이미지·글꼴 장치의 선택과 그림 순서를 검증한다.</summary>
public sealed class NativeMetaSpriteDrawTests
{
    /// <summary>현재 CS와 원본 호출 순서를 관찰하는 장치다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 CS 할당이다.</summary>
        public readonly ClientChallengeGlobals Challenge = new();
        /// <summary>원문 50바이트 객체다.</summary>
        public readonly byte[] Object = new byte[50];
        /// <summary>실제 하위 장치의 호출 순서다.</summary>
        public readonly List<string> Trace = [];
        /// <summary>분리 원본 대조가 사용하는 실제 장치다.</summary>
        public readonly NativeMetaSpriteDrawHooks Hooks;
        /// <summary>참가자 이미지와 전투 기록을 원본 관측과 같은 값으로 준비한다.</summary>
        public Scene()
        {
            Assert.True(Challenge.Prepare());
            BinaryPrimitives.WriteUInt32LittleEndian(Challenge.Participant(0).Span.Slice(0xc0, 4), 123);
            Span<byte> battle = Challenge.Battle(0).Span;
            BinaryPrimitives.WriteInt32LittleEndian(battle[0x18..], 62); BinaryPrimitives.WriteInt32LittleEndian(battle[0x1c..], 37);
            BinaryPrimitives.WriteUInt32LittleEndian(battle[0x38..], 1); BinaryPrimitives.WriteUInt32LittleEndian(battle[0x3c..], 2);
            Encoding.ASCII.GetBytes("hello\0").CopyTo(battle[0xf9..]);
            Hooks = new()
            {
                Type = () => { Trace.Add("type"); return Object[10]; },
                Image = (image, point, x, y) => Trace.Add($"image:{point.X}:{point.Y}:{x}:{y}:{BinaryPrimitives.ReadUInt32LittleEndian(image.Span[4..])}"),
                Shape = (type, frame, point, x, y) => Trace.Add($"shape:{type}:{frame}:{point.X}:{point.Y}:{x}:{y}"),
                FirstFrame = (_, letter) => { Trace.Add("first:" + (char)letter); return letter == 'C' ? 100 : 200; },
                Muzzle = (_, frame) => { Trace.Add("muzzle:" + frame); return (frame - 100, -2); },
                Translate = key => { Trace.Add("translate:" + key); return "translated"; },
                Measure = (text, context) => { Trace.Add($"measure:{text}:{context[1]}:{context[2]}:{context[5]}"); return new(20, 10); },
                Text = (text, point, _) => Trace.Add($"text:{text}:{point.X}:{point.Y}"),
                Assertion = (expression, _, line) => throw new InvalidOperationException($"{expression}:{line}"),
            };
        }
        /// <summary>현재 배율·타입으로 실제 본체를 실행해 하위 호출을 반환한다.</summary>
        public string Draw(uint raw, byte type)
        {
            Trace.Clear(); Object[10] = type;
            BinaryPrimitives.WriteUInt32LittleEndian(Object.AsSpan(26), raw >> 16); BinaryPrimitives.WriteUInt16LittleEndian(Object.AsSpan(8), unchecked((ushort)raw));
            NativeMetaSpriteDraw.Draw(Object, new(100, 50), Challenge, 109, 7, 5, 0, Hooks);
            return string.Join(';', Trace);
        }
    }

    /// <summary>CPP 본체에서 별도 생성한 541개 배율과 좌석 호출을 순서대로 비교한다.</summary>
    [Fact]
    public void MetaSpriteDrawMatchesCpp541Cases()
    {
        string[][] rows = X86Fixture.ReadFile("meta-sprite-draw-cpp.tsv"); Assert.Equal(541, rows.Length);
        var scene = new Scene(); int serial = 0;
        // 참가자 이미지의 고정소수점 경계와 곱셈 감김을 대조한다.
        foreach (uint high in new uint[] { 0, 1, 0x1fff, 0x3fff })
        {
            // 각 상위 값마다 분수 부분의 경계를 순서대로 검사한다.
            foreach (uint low in new uint[] { 0, 1, 58982, 58983, 65535 })
            {
                Assert.Equal("R" + serial, rows[serial][0]); Assert.Equal(rows[serial][1], scene.Draw((high << 16) + low, 108)); serial++;
            }
        }
        // 전투 버전 표시의 0.9·1.1 경계와 좌석 위치를 대조한다.
        foreach (uint raw in new uint[] { 0, 1, 58982, 58983, 65535, 65536, 72089, 72090, 131072 })
        {
            Assert.Equal("R" + serial, rows[serial][0]); Assert.Equal(rows[serial][1], scene.Draw(raw, 109)); serial++;
        }
        // 독립 C++ 실행과 같은 결정적 입력을 사용하되 기대값은 제품 결과로 만들지 않는다.
        for (uint index = 0; index < 512; index++)
        {
            uint raw = index % 4 == 0 ? 58900u + index % 300u : unchecked(index * 2654435761u) & 0x3fffffffu;
            Assert.Equal("R" + serial, rows[serial][0]); Assert.Equal(rows[serial][1], scene.Draw(raw, (byte)(index % 2 == 0 ? 108 : 109))); serial++;
        }
        Assert.Equal(rows.Length, serial);
    }

    /// <summary>숨김은 CS와 다른 장치를 조회하기 전에 반환한다.</summary>
    [Fact]
    public void HiddenMetaObjectNeedsNoChallengeAllocationOrDevices()
    {
        byte[] raw = new byte[30]; BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(26), 0x4000);
        NativeMetaSpriteDraw.Draw(raw, new(0, 0), new ClientChallengeGlobals(), 109, 0, 0, 0, new());
    }

    /// <summary>참가자 번호 진단이 복귀하면 객체의 변경된 번호를 다시 읽는다.</summary>
    [Fact]
    public void ParticipantDiagnosticRereadsChangedObject()
    {
        var scene = new Scene(); scene.Object[10] = 108; BinaryPrimitives.WriteUInt16LittleEndian(scene.Object.AsSpan(12), 40); int assertions = 0, images = 0;
        var hooks = new NativeMetaSpriteDrawHooks
        {
            Assertion = (_, _, line) => { Assert.Equal(0x2fdu, line); assertions++; BinaryPrimitives.WriteUInt16LittleEndian(scene.Object.AsSpan(12), 0); },
            Image = (image, _, _, _) => { Assert.Equal(123u, BinaryPrimitives.ReadUInt32LittleEndian(image.Span[4..])); images++; },
        };
        NativeMetaSpriteDraw.Draw(scene.Object, new(0, 0), scene.Challenge, 109, 0, 0, 0, hooks);
        Assert.Equal(1, assertions); Assert.Equal(1, images);
    }
}
