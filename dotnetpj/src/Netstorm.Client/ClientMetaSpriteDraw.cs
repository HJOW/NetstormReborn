using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// cpppj/src/client/ClientMetaSpriteDraw.cpp의 현재 저장소와 화면 장치를 메타 그림 본체에 연결한다.
namespace Netstorm.Client;

/// <summary>현재 월드와 CS의 메타 섬을 빌린 픽셀 표면에 출력한다.</summary>
public static class ClientMetaSpriteDraw
{
    /// <summary>객체의 현재 Rig Form에서 실제 프로세스와 소유 이미지를 조회한다.</summary>
    public static ReadOnlyMemory<byte> RigImage(SquidProcessHost processes, uint form)
    {
        ArgumentNullException.ThrowIfNull(processes);
        return processes.FromForm(unchecked((int)form)) is NativeIslandRig rig
            ? rig.Image : throw new InvalidOperationException("메타 그림의 실제 IslandRig Form 미연결");
    }

    /// <summary>실제 SHP 프레임을 원색 배율로 현재 클립에 그린다.</summary>
    private static void Shape(GumpPixelTarget target, ShapeDatabase database, int block, uint index, ScreenPoint point, int x, int y)
    {
        var blocks = database.Blocks();
        if (block < 0 || block >= blocks.Count || index >= blocks[block].Frames.Count)
            throw new ArgumentOutOfRangeException(nameof(index), "메타 그림의 실제 SHP 프레임 범위");
        ShapeFrame frame = blocks[block].Frames[(int)index];
        if (!frame.IsSpecial()) target.ScaledImage(database.Decode(block, (int)index), frame, point, x, y);
    }

    /// <summary>원문 글자 바이트를 NUL 종료하여 현재 글꼴 측정기와 출력기에 전달한다.</summary>
    private static byte[] TextBytes(string value) => [.. Encoding.Latin1.GetBytes(Netstorm.Client.Host.HostSaveFortDialog.DisplayLatin1(value)), 0];

    /// <summary>동일 CS·TYPE·SHP·글꼴과 현재 표면을 동기 호출 동안 빌려 출력한다.</summary>
    public static void Draw(RawSurfaceStorage storage, ClientChallengeGlobals challenge, IReadOnlyList<RiftTypeFrames> frames,
        ShapeDatabase database, Func<FontStore> fonts, Func<string, string> translate,
        int sid, ScreenPoint point, byte[] pixels, int pitch, int height, ScreenRect clip,
        uint normalColor, uint ownColor, uint textColor, Func<uint, ReadOnlyMemory<byte>>? rigImage = null)
    {
        ArgumentNullException.ThrowIfNull(storage); ArgumentNullException.ThrowIfNull(challenge);
        ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(fonts); ArgumentNullException.ThrowIfNull(translate);
        _ = storage.Pool.Slot(sid);
        ReadOnlyMemory<byte> obj = storage.Pool.PhysicalMemory.Slice(checked(sid * storage.Pool.SlotStride), storage.Pool.SlotStride);
        var draw = new GumpDrawState(); GumpDraw.SetGumpDrawClip(draw, clip);
        var target = new GumpPixelTarget(pixels, pitch, height, draw);
        var glyphColors = new GumpGlyphColorState();
        var hooks = new NativeMetaSpriteDrawHooks
        {
            RigImage = rigImage,
            Type = () => storage.Pool.Slot(sid)[10],
            Shape = (type, frame, at, x, y) =>
            {
                if (type < 70 || type >= storage.Shapes.Count) throw new ArgumentOutOfRangeException(nameof(type), "메타 그림의 실제 TYPE 범위");
                if (storage.Shapes[(int)type].Loaded) Shape(target, database, checked((int)type - 70), frame, at, x, y);
            },
            Image = (image, at, x, y) =>
            {
                uint token = BinaryPrimitives.ReadUInt32LittleEndian(image.Span.Slice(4, 4));
                if (token != 0) Shape(target, new ShapeDatabase(challenge.ArrayBytes(token).ToArray()), 0, 0, at, x, y);
            },
            FirstFrame = (type, letter) => frames[checked((int)type)].Run(letter).First,
            Muzzle = (type, frame) =>
            {
                OriginalTypeRecord record = storage.Types[(int)type]; SquidDisplayShape shape = storage.Shapes[(int)type];
                var access = new RiftShapeAccessHooks
                {
                    TypeNumber = selected => selected.Token, FrameError = storage.RecordDisplayFrameError, Assertion = storage.AssertDisplay,
                    Shape = (selected, currentFrame) =>
                    {
                        SquidDisplayShape current = storage.Shapes[(int)selected];
                        if (!current.Loaded || currentFrame < 0 || currentFrame >= current.Frames.Count)
                            throw new ArgumentOutOfRangeException(nameof(currentFrame), "메타 그림의 실제 포구 프레임 범위");
                        SquidDisplayFrame header = current.Frames[currentFrame]; return [header.MuzzleX, header.MuzzleY];
                    },
                };
                float[] result = RawRiftShapeAccess.ReadFrame(new(type, record.Flags1, shape.FrameCount, shape.Loaded, record.MaxHitPoints), frame, 0, access);
                return (result[0], result[1]);
            },
            Translate = translate,
            Measure = (value, context) =>
            {
                int width = 0, measuredHeight = 0;
                new GumpText(fonts()).Measure(TextBytes(value), GumpText.DecodeGumpTextContext(context), ref width, ref measuredHeight);
                return new(width, measuredHeight);
            },
            Text = (value, at, context) =>
            {
                new GumpTextDraw(fonts(), GumpTextDraw.MakeGumpGlyphPixelHooks(target, glyphColors)).Draw(TextBytes(value), at, GumpText.DecodeGumpTextContext(context));
            },
            Assertion = storage.AssertDisplay,
        };
        NativeMetaSpriteDraw.Draw(obj, point, challenge, challenge.BattleType, normalColor, ownColor, textColor, hooks);
    }
}
