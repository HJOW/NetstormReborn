using System.Buffers.Binary;
using Netstorm.Client.Audio;
using Netstorm.Client.Display;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 실제 PE의 마나 볼트 정기 프레임·위치·효과 순서를 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 입력과 독립 기대값으로 현재 표시와 공간 경계를 재생한다.</summary>
public sealed class RawManaBoltRegularTests
{
    /// <summary>행마다 현재 raw와 해시·카메라를 다시 채우는 물리 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>볼트와 건설 후보가 공유하는 풀이다.</summary>
        public readonly RawSidPool Pool = new(32768, true);
        /// <summary>현재 후보가 등록되는 실제 공간 해시다.</summary>
        public readonly RawSquidHash Hash = new();
        /// <summary>현재 후보 발자국과 볼트 SHP 유효성이다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>현재 방향 글자와 프레임 구간이다.</summary>
        public readonly RiftTypeFrames[] Frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        /// <summary>현재 볼트의 실제 프레임 헤더다.</summary>
        public readonly SquidDisplayShape[] Shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray();
        /// <summary>같은 풀과 해시의 원문 대상 검색이다.</summary>
        public readonly RawManaBoltArrival Arrival;
        /// <summary>현재 다음 호출 간격과 화면 간격이다.</summary>
        public readonly ManaBoltRegularState State = new();
        /// <summary>현재 정수 화면 원점이다.</summary>
        private (int X, int Y) _origin;
        /// <summary>원문에서 관측한 현재 월드 원점 비트다.</summary>
        private (uint X, uint Y) _camera;
        /// <summary>실제 선택 효과를 순서대로 기록한다.</summary>
        public readonly List<string> Events = [];
        /// <summary>원문과 같은 방향 표 및 네 프레임 헤더를 준비한다.</summary>
        public Scene()
        {
            Frames[105] = new([new((byte)'A', (byte)'P', 1, 0), new((byte)'A', (byte)'P', 2, 0), new((byte)'B', (byte)'P', 1, 0), new((byte)'B', (byte)'P', 2, 0)]);
            Types[105].MaxHitPoints = 100; Types[100].FootX = Types[100].FootY = 1; Shapes[105].Loaded = true; Shapes[105].FrameCount = 4;
            // 같은 TYPE의 물리 프레임 네 헤더를 독립 입력으로 준비한다.
            for (int index = 0; index < 4; index++) Shapes[105].Frames.Add(new());
            Arrival = new(Pool, Hash, Types, new(), new());
        }
        /// <summary>입력 raw의 비정렬 DWORD를 보존한다.</summary>
        private static void Put(Span<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes[offset..], value);
        /// <summary>한 원본 행의 현재 볼트·후보·카메라만 준비한다.</summary>
        public uint[] Prepare(string[] row)
        {
            Assert.Equal(7, row.Length); uint[] input = row[0].Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(8, input.Length); Hash.Reset(); Events.Clear(); Span<byte> bolt = Pool.RawSlot(50), target = Pool.RawSlot(60); bolt.Clear(); target.Clear();
            Put(bolt, 0, 0x509810); bolt[10] = 105; BinaryPrimitives.WriteUInt16LittleEndian(bolt[12..], (ushort)input[3]); Put(bolt, 14, BitConverter.SingleToUInt32Bits(20.75f)); Put(bolt, 18, BitConverter.SingleToUInt32Bits(21.9f)); bolt[34] = 1; Put(bolt, 36, input[2]);
            if (input[4] != 0)
            {
                target[10] = 100; target[40] = (byte)input[5]; target[34] = (byte)input[6]; Put(target, 14, BitConverter.SingleToUInt32Bits(20.5f)); Put(target, 18, BitConverter.SingleToUInt32Bits(21.5f)); Hash.Bucket(1, 20.5f, 21.5f) = 60;
            }
            (int X, int Y)[] origins = [(0, 0), (319, 127), (1920, 1080), (2147483600, -2147483600)]; (short Width, short Hotspot)[] headers = [(32, 5), (1, -7), (32767, 32767), (-16, -8)];
            _origin = origins[input[7]]; (short width, short hotspot) = headers[input[7]]; Shapes[105].Frames[0].Width = width; Shapes[105].Frames[0].HotspotX = hotspot;
            uint[] camera = row[6].Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(2, camera.Length); _camera = (camera[0], camera[1]); Assert.Equal(_camera, RawCameraView.CameraFromPixels(_origin.X, _origin.Y)); return input;
        }
        /// <summary>원문 테스트의 실제 투영과 외부 효과 순서를 제공한다.</summary>
        public ManaBoltRegularHooks Hooks() => new()
        {
            SetFrame = (sid, frame, flags) => { Events.Add($"F:{unchecked((uint)frame)}:{flags}"); BinaryPrimitives.WriteInt32LittleEndian(Pool.RawSlot(sid)[36..], frame); },
            Sound = (x, y, name) => { Assert.Equal("influenceIcon.wav", name); Events.Add($"S:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}"); },
            Project = (x, y) => { SoundPoint point = SoundGeometry.ToScreen(new(_origin.X, _origin.Y, 0, 0, 0, 0), x, y); return (point.X, point.Y); },
            Inverse = (x, y) => ((float)((double)unchecked(x + 16) * .0625f + BitConverter.UInt32BitsToSingle(_camera.X)), (float)((double)unchecked(y + 11) * BitConverter.UInt32BitsToSingle(0x3dba2e8c) + BitConverter.UInt32BitsToSingle(_camera.Y))),
            Unpop = (_, flags) => Events.Add($"U:{flags}"), Destroy = (_, flags) => Events.Add($"K:{flags}"),
            Pop = (sid, x, y, flags) => { Events.Add($"P:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}:{flags}"); Span<byte> raw = Pool.RawSlot(sid); Put(raw, 14, BitConverter.SingleToUInt32Bits(x)); Put(raw, 18, BitConverter.SingleToUInt32Bits(y)); },
        };
    }

    /// <summary>196행의 반환·프레임·좌표 비트와 원본 효과 순서를 비교한다.</summary>
    [Fact]
    public void MatchesOriginalRegularFramesAndPosition()
    {
        string[][] rows = X86Fixture.Read("mana-bolt-regular"); Assert.Equal(196, rows.Length); var scene = new Scene(); var body = new RawManaBoltRegular(scene.Pool, scene.Types, scene.Frames, scene.Shapes, scene.Arrival, scene.State, scene.Hooks());
        X86Fixture.CheckRows(rows, row =>
        {
            uint[] input = scene.Prepare(row); Assert.True(body.Handles(50)); Assert.Equal(X86Fixture.UInt(row[1]), BitConverter.SingleToUInt32Bits(body.Run(50, input[0], input[1]))); ReadOnlySpan<byte> raw = scene.Pool.Slot(50);
            Assert.Equal(X86Fixture.UInt(row[2]), BinaryPrimitives.ReadUInt32LittleEndian(raw[36..])); Assert.Equal(X86Fixture.UInt(row[3]), BinaryPrimitives.ReadUInt32LittleEndian(raw[14..])); Assert.Equal(X86Fixture.UInt(row[4]), BinaryPrimitives.ReadUInt32LittleEndian(raw[18..])); Assert.Equal(row[5], string.Join(';', scene.Events)); return true;
        });
    }

    /// <summary>현재 간격은 효과 뒤 다시 읽고 이미 확보한 프레임 헤더는 값으로 보존한다.</summary>
    [Fact]
    public void PreservesFrameSnapshotAndReadsCurrentSpacingAndInterval()
    {
        var scene = new Scene(); string[] row = X86Fixture.Read("mana-bolt-regular").First(item => item[0] == "1,0,0,0,1,1,1,0"); scene.Prepare(row); scene.State.SharedInterval = new() { Value = .05f }; ManaBoltRegularHooks original = scene.Hooks();
        ManaBoltRegularHooks hooks = original with
        {
            Project = (_, _) => { scene.Shapes[105].Frames[0].Width = 300; scene.State.Spacing = 20; return (100, 200); },
            Inverse = (x, y) => { Assert.Equal((43, 180), (x, y)); return (1, 2); },
            Unpop = (sid, flags) => { original.Unpop!(sid, flags); scene.State.SharedInterval!.Value = .125f; },
        };
        var body = new RawManaBoltRegular(scene.Pool, scene.Types, scene.Frames, scene.Shapes, scene.Arrival, scene.State, hooks); Assert.Equal(.125f, body.Run(50, 1, 0));
        Assert.Equal(new[] { "F:0:0", "U:0", $"P:{BitConverter.SingleToUInt32Bits(1)}:{BitConverter.SingleToUInt32Bits(2)}:0" }, scene.Events);
    }
}
