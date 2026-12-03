using System.Text;
using Netstorm.Client.Display;

// cpppj/src/client/NativeMetaSpriteDraw.cpp의 메타 섬 추가 그림이 현재 CS와 선택된 장치만 동기 조회한다.
namespace Netstorm.Client;

/// <summary>원본 메타 섬 추가 그림의 도달한 외부 장치다.</summary>
public sealed class NativeMetaSpriteDrawHooks
{
    /// <summary>현재 참가자 Rig의 20바이트 이미지다.</summary>
    public Func<uint, ReadOnlyMemory<byte>>? RigImage { get; init; }
    /// <summary>현재 객체 타입을 다시 읽는다.</summary>
    public Func<uint>? Type { get; init; }
    /// <summary>현재 타입의 배율 셰이프를 그린다.</summary>
    public Action<uint, uint, ScreenPoint, int, int>? Shape { get; init; }
    /// <summary>현재 CS 동적 이미지의 배율 그림을 그린다.</summary>
    public Action<ReadOnlyMemory<byte>, ScreenPoint, int, int>? Image { get; init; }
    /// <summary>타입의 애니메이션 첫 프레임을 읽는다.</summary>
    public Func<uint, byte, int>? FirstFrame { get; init; }
    /// <summary>현재 프레임의 포구 좌표를 읽는다.</summary>
    public Func<uint, int, (float X, float Y)>? Muzzle { get; init; }
    /// <summary>현재 번역을 화면 글자 바이트에 대응하는 문자열로 반환한다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>현재 글꼴과 문맥으로 문자열의 크기를 잰다.</summary>
    public Func<string, uint[], ScreenPoint>? Measure { get; init; }
    /// <summary>현재 글꼴과 문맥으로 문자열을 그린다.</summary>
    public Action<string, ScreenPoint, uint[]>? Text { get; init; }
    /// <summary>원본 범위·이미지 진단을 처리한다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
}

/// <summary>00478d10 메타 섬의 이미지·버전·설명·참가 자리 그림이다.</summary>
public static class NativeMetaSpriteDraw
{
    /// <summary>원본의 여덟 자리 그림 순서다.</summary>
    private static readonly int[] SeatOrder = [4, 0, 6, 2, 7, 3, 5, 1];
    /// <summary>도달한 실제 장치가 없으면 해당 위치에서 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("메타 섬 추가 그림의 실제 장치 미연결");
    /// <summary>비정렬 필드의 지정 폭을 원본 little endian으로 읽는다.</summary>
    private static uint Read(ReadOnlyMemory<byte> data, int offset, int width = 4)
    {
        if (offset < 0 || width < 1 || width > 4 || offset > data.Length - width) throw new ArgumentOutOfRangeException(nameof(data), "메타 섬 현재 필드 범위");
        uint value = 0;
        // 각 바이트를 낮은 자리부터 합친다.
        for (int index = 0; index < width; index++) value |= (uint)data.Span[offset + index] << (index * 8);
        return value;
    }
    /// <summary>고정소수점 배율을 구성하고 원본처럼 0만 1배로 대체한다.</summary>
    private static int Scale(ReadOnlyMemory<byte> obj)
    {
        uint value = unchecked(((Read(obj, 0x1a) & 0x3fffu) << 16) + Read(obj, 8, 2));
        return unchecked((int)(value == 0 ? 0x10000u : value));
    }
    /// <summary>전투 기록의 NUL 종료 설명을 실제 기록에서 읽는다.</summary>
    private static string Description(ReadOnlyMemory<byte> battle)
    {
        var tail = battle.Span[0xf9..]; int length = tail.IndexOf((byte)0);
        if (length < 0) throw new ArgumentOutOfRangeException(nameof(battle), "전투 섬 설명의 NUL 범위");
        return Encoding.Latin1.GetString(tail[..length]);
    }
    /// <summary>원본 32바이트 글꼴 문맥을 만든다.</summary>
    private static uint[] Context(uint font, uint color, uint shadow) => [2, font, color, 0, 0, shadow, 1, 1];
    /// <summary>실제 글꼴 측정 뒤 원본의 정수 나눗셈으로 가운데에 그린다.</summary>
    private static void Center(string text, ScreenPoint point, uint[] context, int offset, NativeMetaSpriteDrawHooks hooks)
    {
        ScreenPoint size = Need(hooks.Measure)(text, context);
        Need(hooks.Text)(text, new(unchecked(point.X - size.X / 2), unchecked(point.Y - size.Y / 2 - offset)), context);
    }
    /// <summary>현재 객체와 CS, 색상 및 선택된 실제 그림 장치를 원본 순서대로 사용한다.</summary>
    public static void Draw(ReadOnlyMemory<byte> obj, ScreenPoint point, ClientChallengeGlobals challenge, uint battleType,
        uint normalColor, uint ownColor, uint textColor, NativeMetaSpriteDrawHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(challenge); ArgumentNullException.ThrowIfNull(hooks);
        uint flags = Read(obj, 0x1a);
        if ((flags & 0x4000) != 0) return;
        if (Read(obj, 10, 1) != battleType)
        {
            ReadOnlyMemory<byte> image;
            if ((flags & 0x8000) != 0)
            {
                uint qa = Read(obj, 0x0c, 2); if (qa == 0) throw new ArgumentOutOfRangeException(nameof(obj), "메타 참가자 Rig NULL");
                image = Need(hooks.RigImage)(qa);
            }
            else
            {
                uint qa = Read(obj, 0x0c, 2);
                if (qa >= 40) Need(hooks.Assertion)("q >= 0 && q < CL_NUM_CHAL_PLAYERS", ".\\Metadisplay.cpp", 0x2fd);
                image = challenge.Participant(Read(obj, 0x0c, 2)).Slice(0xbc, 20);
            }
            if (Read(image, 4) == 0) Need(hooks.Assertion)("imgPtr->shape != NULL", ".\\Metadisplay.cpp", 0x305);
            int fixedScale = Scale(obj), product = unchecked(fixedScale * 11);
            Need(hooks.Image)(image, point, fixedScale, product / 16); return;
        }
        ReadOnlyMemory<byte> battle = default; int maximum = -1, minimum = 256; bool hasDescription = false;
        if ((flags & 0x8000) != 0)
        {
            uint qa = Read(obj, 0x0c, 2); if (qa != 0) _ = Need(hooks.RigImage)(qa);
        }
        else
        {
            uint qa = Read(obj, 0x0c, 2);
            if (qa >= 10) Need(hooks.Assertion)("q >= 0 && q < CL_NUM_CHAL_BATTLES", ".\\Metadisplay.cpp", 0x27a);
            battle = challenge.Battle(Read(obj, 0x0c, 2)); minimum = unchecked((int)Read(battle, 0x1c)); maximum = unchecked((int)Read(battle, 0x18));
            hasDescription = Read(battle, 0xf9, 1) != 0;
        }
        int scale = Scale(obj); uint frame = Read(obj, 0x24), type = Need(hooks.Type)(); Need(hooks.Shape)(type, frame, point, scale, scale);
        double extended = (double)scale / 65536.0; float stored = (float)extended;
        bool outside = !((extended >= 0.9 && stored <= 1.1) || stored == 0.0f);
        if (maximum >= 0 && minimum < 256 && !outside)
        {
            if (maximum <= 78 && minimum >= 78)
            {
                if (hasDescription) Center(Description(battle), point, Context(6, normalColor, textColor), 0, hooks);
            }
            else
            {
                string key = maximum switch { 37 => "Netstorm 37", 62 => "Netstorm 62 Patch", 63 => "Netstorm 63 Alpha Patch", 64 => "Netstorm 64", 65 => "Dark Skies Expansion 65", _ => "Incompatible" };
                string version = Need(hooks.Translate)(key);
                if (hasDescription) Center(Description(battle), point, Context(6, normalColor, textColor), 0, hooks);
                Center(version, point, Context(0, ownColor, textColor), 15, hooks);
            }
        }
        if (battle.IsEmpty) return;
        uint overlayType = Need(hooks.Type)();
        // 현재 전투의 비어 있지 않은 자리만 고정 순서의 포구·셰이프로 출력한다.
        for (int seat = 0; seat < SeatOrder.Length; seat++)
        {
            if (Read(battle, 0x38 + seat * 4) == 0) continue;
            int offset = SeatOrder[seat], source = unchecked(Need(hooks.FirstFrame)(overlayType, (byte)'C') + offset);
            var muzzle = Need(hooks.Muzzle)(overlayType, source);
            int y = RawCameraView.FtolLow((double)muzzle.Y * stored + point.Y), x = RawCameraView.FtolLow((double)muzzle.X * stored + point.X);
            uint target = unchecked((uint)(Need(hooks.FirstFrame)(overlayType, (byte)'B') + offset));
            Need(hooks.Shape)(overlayType, target, new(x, y), scale, scale);
        }
    }
}
