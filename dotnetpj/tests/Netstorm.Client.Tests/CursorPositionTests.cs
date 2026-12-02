using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원본 정수 이동의 독립 관측과 실제 수명·미리보기 사슬을 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>위치·역투영·절삭의 원본 623행과 실제 두 번 이동 사슬 64행이다.</summary>
public sealed partial class CursorPreviewTests
{
    /// <summary>원문 DWORD 비트를 그대로 표시한다.</summary>
    private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>원문 정수의 전체 비트를 signed로 읽는다.</summary>
    private static int Signed(uint value) => unchecked((int)value);

    /// <summary>현재 상태와 외부 효과의 원본 순서를 독립 단독 입력에서 관찰한다.</summary>
    private sealed class PositionScene
    {
        /// <summary>같은 커서 위치다.</summary>
        public readonly CursorDropState Drop = new();
        /// <summary>같은 이미지 크기와 기준점이다.</summary>
        public readonly CursorPlacementState Placement = new();
        /// <summary>현재 카메라 비트다.</summary>
        public readonly RawCameraViewState Camera = new();
        /// <summary>현재 스냅 DWORD다.</summary>
        public readonly UIntBox Snap = new();
        /// <summary>독립 입력이다.</summary>
        public uint[] Input = [];
        /// <summary>외부 효과 순서다.</summary>
        public readonly List<string> Events = [];
        /// <summary>원문 인자를 unsigned 비트로 기록한다.</summary>
        private void Event(string name, params uint[] values) => Events.Add(name + (values.Length == 0 ? "" : ":" + string.Join(':', values)));
        /// <summary>이전 행의 결과 없이 현재 입력만 설정한다.</summary>
        public void Prepare(uint[] v)
        {
            Input = v; Events.Clear(); Drop.Reset(); Placement.Reset(); Camera.WorldBits[0] = v[7]; Camera.WorldBits[1] = v[8]; Snap.Value = v[9];
            Drop.ScreenX = -3; Drop.ScreenY = 47; Drop.X = Float(v[10]); Drop.Y = Float(v[11]); Drop.LockDepth = v[12]; Drop.LegalGump = v[13];
            Placement.HotspotX = Signed(v[3]); Placement.HotspotY = Signed(v[4]); Placement.ImageWidth = Signed(v[5]); Placement.ImageHeight = Signed(v[6]);
        }
        /// <summary>원문 외부 효과가 요청한 재진입 변경만 수행한다.</summary>
        public CursorPositionHooks Hooks() => new()
        {
            Activate = force =>
            {
                Event("A", force, Bits(Drop.X), Bits(Drop.Y), unchecked((uint)Drop.ScreenX), unchecked((uint)Drop.ScreenY));
                if (Input[14] == 1) Drop.LockDepth = 3; if (Input[14] == 2) Drop.LockDepth = 0;
                if (Input[14] == 3) { Drop.X = 99; Drop.Y = -77; }
                if (Input[14] == 4) { Snap.Value = 0; Camera.WorldBits[0] = Bits(1.25f); Camera.WorldBits[1] = Bits(-2.5f); Placement.HotspotX = -5; Placement.HotspotY = 9; Placement.ImageWidth = 13; Placement.ImageHeight = 17; }
            },
            CreatePreviews = () =>
            {
                Event("B", Bits(Drop.X), Bits(Drop.Y), unchecked((uint)Drop.ScreenX), unchecked((uint)Drop.ScreenY), Drop.LockDepth);
                uint mode = Input[15]; Drop.LegalGump = mode is 1 or 2 ? 77u : 0; if (mode == 2) Drop.LockDepth = 5; if (mode == 3) { Drop.X = -11.25f; Drop.Y = 7.5f; }
            },
            SelectCursor = cursor => Event("C", cursor),
        };
        /// <summary>원문 전역과 출력의 전체 15DWORD를 순서대로 읽는다.</summary>
        public uint[] Snapshot((float X, float Y) result) =>
        [unchecked((uint)Drop.ScreenX), unchecked((uint)Drop.ScreenY), Bits(Drop.X), Bits(Drop.Y), Drop.LockDepth, Drop.LegalGump, Snap.Value,
            Camera.WorldBits[0], Camera.WorldBits[1], unchecked((uint)Placement.HotspotX), unchecked((uint)Placement.HotspotY),
            unchecked((uint)Placement.ImageWidth), unchecked((uint)Placement.ImageHeight), Bits(result.X), Bits(result.Y)];
    }

    /// <summary>단독 623행의 모든 효과·전역과 두 출력 비트를 검증한다.</summary>
    [Fact]
    public void NativeCursorPositionMatchesOriginalPoints()
    {
        string[][] rows = X86Fixture.Read("cursor-position").Where(row => row[0] == "Point").ToArray(); Assert.Equal(623, rows.Length); var scene = new PositionScene();
        X86Fixture.CheckRows(rows, row =>
        {
            uint[] input = Numbers(row[1]); scene.Prepare(input); var position = new RawCursorPosition(scene.Drop, scene.Placement, scene.Snap, scene.Camera, scene.Hooks());
            (float X, float Y) result = (Float(input[16]), Float(input[17]));
            if (input[0] == 0) position.Update(Signed(input[1]), Signed(input[2]));
            else if (input[0] == 1) result = RawCameraView.ScreenToWorld(scene.Camera, Signed(input[1]), Signed(input[2]));
            else result = RawCursorPosition.TruncatePoint(result.X, result.Y);
            return (scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events)) == row[2] && scene.Snapshot(result).SequenceEqual(Numbers(row[3]));
        });
    }

    /// <summary>각 이동 직후 원문 63DWORD를 별도로 기록한다.</summary>
    private static string PositionChainSnapshot(Scene scene, UIntBox snap, RawCameraViewState camera) => string.Join(',', scene.Snapshot().Concat(new uint[]
    { unchecked((uint)scene.Drop.ScreenX), unchecked((uint)scene.Drop.ScreenY), scene.Drop.LegalGump, scene.Life.CurrentGump, scene.Drop.LockDepth,
      snap.Value, camera.WorldBits[0], camera.WorldBits[1], scene.Drop.InputFlags, scene.Drop.CostFlags, scene.Placement.PlacementFlags }));

    /// <summary>실제 위치→정리→미리보기→판정 사슬의 두 이동을 원본 64행으로 검사한다.</summary>
    [Fact]
    public void NativeCursorPositionChainsRealLifecycleAndPreviews()
    {
        string[][] rows = X86Fixture.Read("cursor-position").Where(row => row[0] == "Chain").ToArray(); Assert.Equal(64, rows.Length); var scene = new Scene();
        X86Fixture.CheckRows(rows, row =>
        {
            uint[] input = Numbers(row[1]); scene.Prepare([input[0], 1, input[1], input[2], 1, 2, 1, 0, Bits(20.25f), Bits(21.75f), 0, 1, 0, 1]);
            var snap = new UIntBox { Value = input[3] }; var camera = new RawCameraViewState(); camera.WorldBits[0] = Bits(3.25f); camera.WorldBits[1] = Bits(-5.75f);
            scene.Drop.LockDepth = input[4]; if (input[2] != 0) scene.Drop.CostFlags |= 0x200;
            var previewHooks = scene.Hooks(); var placementHooks = scene.PlacementHooks(previewHooks);
            if (input[5] != 0)
            {
                placementHooks.GumpAt = (x, y) => { scene.Event("G", unchecked((uint)x), unchecked((uint)y)); return 1; };
                placementHooks.Accept = (gump, ev, first, second, third) => { scene.Event("A", gump, ev, first, second, third); return 2; };
                placementHooks.Parent = gump => { Assert.Equal(2u, gump); return 77; };
            }
            var placement = new RawCursorPlacement(scene.Pool, scene.Types, ReadOnlyMemory<ushort>.Empty, scene.Drop, scene.Life, scene.Placement, placementHooks);
            RawCursorPreviews.BindPlacement(previewHooks, scene.Pool, placement, placementHooks);
            var previews = new RawCursorPreviews(scene.Pool, scene.Types, scene.Drop, scene.Life, scene.Surfaces, previewHooks);
            var lifeHooks = new CursorLifecycleHooks { PrepareCursor = placement.Prepare, Destroy = (sid, flags) => scene.Event("D", unchecked((uint)sid), flags) };
            var life = new RawCursorLifecycle(scene.Pool, scene.Types, scene.Drop, scene.Life, lifeHooks);
            var position = new RawCursorPosition(scene.Drop, scene.Placement, snap, camera, RawCursorPosition.MakeHooks(life, previews, cursor => scene.Event("K", cursor)));
            var states = new List<string>(); var raws = new List<string>();
            // 두 이동 직후의 상태를 각각 보존해 뒤의 갱신이 앞 오류를 덮지 못하게 한다.
            foreach (var mouse in new[] { new ScreenPoint(320, 220), new ScreenPoint(337, 243) })
            { position.Update(mouse.X, mouse.Y); states.Add(PositionChainSnapshot(scene, snap, camera)); raws.Add(scene.Raws()); }
            return (scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events)) == row[2] && string.Join('|', states) == row[3] && string.Join('|', raws) == row[4];
        });
    }

    /// <summary>현재 카메라·스냅을 다시 읽고 판본·필수 효과를 검증한다.</summary>
    [Fact]
    public void CursorPositionUsesCurrentCameraSnapAndGuards()
    {
        var scene = new PositionScene(); scene.Prepare([0, 0, 0, 0, 0, 0, 0, Bits(1), Bits(2), 0, 0, 0, 1, 0, 0, 0, 0, 0]);
        var position = new RawCursorPosition(scene.Drop, scene.Placement, scene.Snap, scene.Camera, new()); var hooks = new CursorLifecycleHooks(); position.BindLifecycle(hooks);
        hooks.UpdatePosition!(0, 0); Assert.Equal(1, scene.Drop.X); Assert.Equal(2, scene.Drop.Y);
        scene.Camera.WorldBits[0] = Bits(3.75f); scene.Camera.WorldBits[1] = Bits(-5.5f); scene.Snap.Value = 1;
        hooks.UpdatePosition!(0, 0); Assert.Equal(3, scene.Drop.X); Assert.Equal(-5, scene.Drop.Y);
        scene.Drop.LockDepth = 0; Assert.Throws<InvalidOperationException>(() => position.Update(99, 77));
        Assert.Throws<ArgumentException>(() => new RawCursorPosition(scene.Drop, scene.Placement, scene.Snap, scene.Camera, new(), OriginalEdition.Cd1072));
    }
}
