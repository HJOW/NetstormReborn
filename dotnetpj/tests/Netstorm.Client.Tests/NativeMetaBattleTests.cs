using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Tests;

// 실제 cpppj 전투 섬 갱신의 관측 바이트와 효과를 비교한다.
namespace Netstorm.Client.Tests;

/// <summary>단일 전투 섬의 현재 기록·객체·투영 검사다.</summary>
public sealed class NativeMetaBattleTests
{
    /// <summary>독립 C++의 256개 입력에서 전체 객체·기록과 효과 순서를 비교한다.</summary>
    [Fact]
    public void MatchesCppBattleObservations()
    {
        string[][] rows = X86Fixture.ReadFile("native-meta-battle-cpp.tsv"); Assert.Equal(256, rows.Length);
        // 각 관측은 별도의 실제 CS와 렌더러에서 재생한다.
        for (int i = 0; i < rows.Length; i++)
        {
            var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
            Memory<byte> battle = challenge.Battle((uint)(i % 10)); battle.Span.Fill(0xa5);
            byte[] raw = new byte[50]; Array.Fill(raw, (byte)0xa5); battle.Span[0] = (byte)(i % 4 == 0 ? 0 : 1);
            BinaryPrimitives.WriteUInt32LittleEndian(battle.Span[0x20..], 50);
            BinaryPrimitives.WriteSingleLittleEndian(battle.Span[0x10..], (i % 31 - 15) * .5f);
            BinaryPrimitives.WriteSingleLittleEndian(battle.Span[0x14..], (i % 27 - 13) * .25f);
            raw[0x28] = (byte)(i % 4 == 1 ? 8 : 0); raw[0x0b] = (byte)(i % 4 == 2 ? 4 : 0);
            var renderer = new RawCameraViewState(); renderer.Pixels[0] = i % 11 - 5; renderer.Pixels[1] = i % 13 - 6;
            renderer.CellFloatBits[0] = BitConverter.SingleToUInt32Bits(16); renderer.CellFloatBits[1] = BitConverter.SingleToUInt32Bits(11);
            var view = new MetaProjectionView(renderer, new(0, 0, 640, 480), 1024, 768);
            var projection = new MetaProjectionState(); projection.Camera.Height = (i % 21 - 10) * .25f;
            var events = new List<string>(); var hooks = new NativeMetaBattleHooks
            {
                Raw = sid => { events.Add("R" + sid); return raw; }, Unpop = (sid, _) => events.Add("U" + sid),
                SetKind = (sid, kind) => { events.Add("K" + sid); BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(12), (ushort)kind); },
                Move = (sid, x, y, _) => events.Add($"M{sid},{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)}"),
            };
            NativeMetaBattle.Update(challenge, projection, () => view, i % 2 != 0 ? 16u : 0, (uint)(i % 10), hooks);
            Assert.Equal("B" + i, rows[i][0]); Assert.Equal(rows[i][1], Convert.ToHexStringLower(raw));
            Assert.Equal(rows[i][2], Convert.ToHexStringLower(battle.Span));
            Assert.Equal(rows[i][3], events.Count == 0 ? "-" : string.Join(';', events));
        }
    }

    /// <summary>선행 kind 효과가 바꾼 실제 화면 경계와 전투 좌표를 투영에서 다시 읽는다.</summary>
    [Fact]
    public void ProjectionReadsViewAndBattleAfterKindCallback()
    {
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        Memory<byte> record = challenge.Battle(0); record.Span[0] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span[0x20..], 50);
        byte[] raw = new byte[50]; var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        var view = new MetaProjectionView(renderer, new(0, 0, 640, 480), 1024, 768);
        var projection = new MetaProjectionState(); projection.Camera.Height = 1;
        float observedX = 0, observedY = 0; var hooks = new NativeMetaBattleHooks
        {
            Raw = _ => raw, Unpop = (_, _) => { },
            SetKind = (_, _) =>
            {
                view = new(renderer, new(0, 0, 320, 240), 800, 600);
                BinaryPrimitives.WriteSingleLittleEndian(record.Span[0x10..], 5);
                BinaryPrimitives.WriteSingleLittleEndian(record.Span[0x14..], 3);
            },
            Move = (_, x, y, _) => { observedX = x; observedY = y; },
        };
        NativeMetaBattle.Update(challenge, projection, () => view, 0, 0, hooks);
        var expected = NativeMetaProjection.Project(projection.Camera, view, 5, 3, 0);
        Assert.Equal(expected.X, observedX); Assert.Equal(expected.Y, observedY);
    }
}
