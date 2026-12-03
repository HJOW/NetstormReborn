using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;

// 같은 CS 참가자와 현재 객체·Gump의 원문 갱신 순서를 제공한다.
namespace Netstorm.Client;

/// <summary>참가자 갱신이 필요할 때만 다시 읽는 실제 Client 전역이다.</summary>
public sealed class NativeMetaParticipantGlobals
{
    /// <summary>실제 장기 CS 소유자다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }
    /// <summary>같은 장기 투영 상태다.</summary>
    public required MetaProjectionState Projection { get; init; }
    /// <summary>현재 렌더러·화면 경계다.</summary>
    public required Func<MetaProjectionView> View { get; init; }
    /// <summary>현재 참가자 확인 상태다.</summary>
    public required Func<uint> PlayerKnown { get; init; }
    /// <summary>현재 객체 풀의 상한이다.</summary>
    public required Func<uint> Capacity { get; init; }
    /// <summary>현재 로컬 소유자다.</summary>
    public required Func<uint> LocalOwner { get; init; }
    /// <summary>현재 메타 표시 모드다.</summary>
    public required Func<uint> MetadataMode { get; init; }
    /// <summary>현재 Gump 부착 부모다.</summary>
    public required Func<uint> AttachParent { get; init; }
    /// <summary>자기 참가자 색이다.</summary>
    public required Func<uint> OwnColor { get; init; }
    /// <summary>다른 참가자 색이다.</summary>
    public required Func<uint> NormalColor { get; init; }
    /// <summary>추가 안내 색이다.</summary>
    public required Func<uint> NoticeColor { get; init; }
    /// <summary>글자 그림자 색이다.</summary>
    public required Func<uint> TextColor { get; init; }
}

/// <summary>선택된 실제 객체·글자·화면 가상 효과다.</summary>
public sealed class NativeMetaParticipantHooks
{
    /// <summary>현재 객체의 실제 물리다.</summary>
    public Func<uint, Memory<byte>>? Raw { get; init; }
    /// <summary>객체의 등록을 해제한다.</summary>
    public Action<uint, uint>? Unpop { get; init; }
    /// <summary>객체의 현재 kind를 설정한다.</summary>
    public Action<uint, uint>? SetKind { get; init; }
    /// <summary>객체의 소유자를 다시 칠한다.</summary>
    public Action<uint, uint>? PaintOwner { get; init; }
    /// <summary>객체를 실제 위치에 다시 등록한다.</summary>
    public Action<uint, float, float, uint>? Move { get; init; }
    /// <summary>현재 등록된 같은 Gump 노드를 조회한다.</summary>
    public Func<uint, GumpCreateNode>? Gump { get; init; }
    /// <summary>현재 Gump를 분리한다.</summary>
    public Action<uint>? Push { get; init; }
    /// <summary>기존 글을 교체한다.</summary>
    public Action<uint, string, uint>? ReplaceText { get; init; }
    /// <summary>명시된 문맥으로 안내를 덧붙인다.</summary>
    public Action<uint, string, uint[], int, uint>? AppendText { get; init; }
    /// <summary>현재 문맥으로 참가자 이름을 처리한다.</summary>
    public Action<uint, string>? ParseName { get; init; }
    /// <summary>글자 내용에 크기를 맞춘다.</summary>
    public Action<uint, int, int>? Fit { get; init; }
    /// <summary>글자 스크롤을 설정한다.</summary>
    public Action<uint, int>? Scroll { get; init; }
    /// <summary>현재 Gump 부모에 위치를 지정해 붙인다.</summary>
    public Action<uint, float, float, uint, uint>? Attach { get; init; }
    /// <summary>현재 언어의 안내를 조회한다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>원본 복귀형 진단을 전달한다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
}

/// <summary>0047d8c0의 단일 참가자 섬과 이름표 갱신이다.</summary>
public static class NativeMetaParticipant
{
    /// <summary>선택한 실제 하위 장치만 호출 위치에서 요구한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("메타 참가자 갱신의 실제 장치 미연결");
    /// <summary>비정렬 원본 DWORD를 읽는다.</summary>
    private static uint Read(ReadOnlyMemory<byte> value, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(value.Span.Slice(offset, 4));
    /// <summary>비정렬 원본 DWORD를 쓴다.</summary>
    private static void Put(Memory<byte> value, int offset, uint word) => BinaryPrimitives.WriteUInt32LittleEndian(value.Span.Slice(offset, 4), word);
    /// <summary>현재 기록의 NUL 종료 이름 바이트를 읽는다.</summary>
    private static string Name(ReadOnlyMemory<byte> record)
    {
        ReadOnlySpan<byte> name = record.Span[0xd8..]; int end = name.IndexOf((byte)0);
        if (end < 0) throw new ArgumentOutOfRangeException(nameof(record), "메타 이름표의 실제 이름 NUL 없음");
        return Encoding.Latin1.GetString(name[..end]);
    }
    /// <summary>원본 NEG 하위 DWORD를 유지한다.</summary>
    private static int Neg(int value) => unchecked(-value);
    /// <summary>현재 이미지 크기와 노드 크기로 자리별 이름표 위치를 계산한다.</summary>
    private static (float X, float Y) Position(ReadOnlyMemory<byte> record, GumpCreateNode label, byte mask)
    {
        if ((mask & 6) == 0) return (label.X, label.Y);
        int width = unchecked((int)Read(record, 0xc4)), height = unchecked((int)Read(record, 0xc8));
        float center = (float)((double)Neg(width / 2) - (double)label.BaseWidth * .5);
        if (Read(record, 0xa4) == 0) return (center, (float)((double)Neg(height / 2) - (double)label.BaseHeight * .5));
        float left = (float)((double)Neg(width) - label.BaseWidth), top = (float)((double)Neg(height) - label.BaseHeight);
        return Read(record, 0xa8) switch
        {
            0 => (center, 0), 1 => (center, top), 2 => (left, Neg(height)), 3 => (0, Neg(height)),
            4 => (-label.BaseWidth, top), 5 => (Neg(width), 0), 6 => (-label.BaseWidth, 0), 7 => (Neg(width), top),
            _ => (label.X, label.Y),
        };
    }
    /// <summary>안내문에 사용할 원본 여덟 DWORD 문맥이다.</summary>
    private static uint[] Notice(uint color) => [0, 0, color, 0, 0, 0, 1, 1];

    /// <summary>선택된 참가자의 객체와 이름표만 현재 물리·장치로 갱신한다.</summary>
    public static void Update(uint participant, byte mask, NativeMetaParticipantGlobals globals, NativeMetaParticipantHooks hooks)
    {
        if (globals.PlayerKnown() == 0) return;
        Memory<byte> record = globals.Challenge.Participant(participant); if ((record.Span[0x64] & 1) == 0) return;
        uint sid = Read(record, 0xb8); if (sid < 1 || sid >= globals.Capacity()) return;
        Memory<byte> raw = Need(hooks.Raw)(sid); if ((raw.Span[0x0b] & 1) != 0) return;
        uint clipped = 0;
        if ((mask & 1) != 0 && (raw.Span[0x28] & 8) == 0)
        {
            bool placed = (raw.Span[0x0b] & 4) == 0; if (placed) Need(hooks.Unpop)(sid, 0);
            Need(hooks.SetKind)(sid, participant);
            if ((raw.Span[0x0b] & 4) == 0) Need(hooks.Assertion)("isVoid()", "c:\\ns\\o\\squid.h", 0x282);
            raw.Span[0x28] &= 0xfe; Put(raw, 0x1a, 0); raw.Span[0x23] = 0; Need(hooks.PaintOwner)(sid, participant);
            var point = NativeMetaProjection.ProjectObject(raw, globals.Projection, globals.View(), 0,
                BitConverter.UInt32BitsToSingle(Read(record, 0x9c)), BitConverter.UInt32BitsToSingle(Read(record, 0xa0)), 0, false);
            clipped = point.Clipped; if (placed) Need(hooks.Move)(sid, point.X, point.Y, 0);
        }
        uint token = Read(record, 0xd4); bool own = raw.Span[0x22] == globals.LocalOwner(); GumpCreateNode label = Need(hooks.Gump)(token);
        if (Read(record, 0xd0) != label.Serial) Need(hooks.Assertion)("c->gumpHandle == tg->uniqueHandle", ".\\Metadisplay.cpp", 0x55d);
        Need(hooks.Push)(token); uint color = globals.TextColor(), ownColor = globals.OwnColor(), normalColor = globals.NormalColor();
        uint[] ownContext = [2, 0, ownColor, 0, color, 0, 1, 1], normalContext = [2, 0, normalColor, 0, color, 0, 1, 1];
        if ((mask & 4) != 0)
        {
            Need(hooks.ReplaceText)(token, "", 0); uint flags = Read(record, 0x64);
            if ((flags & 0x1000) != 0) Need(hooks.AppendText)(token, "BETA:", Notice(globals.NoticeColor()), -1, 0);
            else if ((flags & 0x100) != 0) Need(hooks.AppendText)(token, "DEMO:", Notice(globals.NoticeColor()), -1, 0);
            (own && globals.MetadataMode() != 0 ? ownContext : normalContext).CopyTo(label.TextContext, 0);
            Need(hooks.ParseName)(token, Name(record));
            if ((record.Span[0x64] & 4) != 0)
            {
                string text = Need(hooks.Translate)("BATTLEMASTER\n");
                Need(hooks.AppendText)(token, text, Notice(globals.NoticeColor()), -1, 0);
            }
            Need(hooks.Fit)(token, 0, 0); Need(hooks.Scroll)(token, 0);
        }
        (float x, float y) = Position(record, label, mask); if (clipped == 0) label.Flags |= 1; else label.Flags &= ~1u;
        Need(hooks.Attach)(token, x, y, globals.AttachParent(), 1);
    }
}
