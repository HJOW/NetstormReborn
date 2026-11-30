using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 실제 원문 메시지192BYTE와 경계 순서를 대조하는 영역이다.

/// <summary>원본464관측과 현재 문자열/필드·판본/선택 실패를 같은 생성자에서 확인한다.</summary>
public sealed class MessageGumpTests
{
    /// <summary>격리 원문 노드의 실제 관측 주소다.</summary>
    private const uint Token = 0x12401000;
    /// <summary>생성자가 쓰지 않는 필드의 원문 입력이다.</summary>
    private const uint Canary = 0xa5a5a5a5;
    /// <summary>실제 외부 입력/원문 직렬화만 공유하고 기대값을 계산하지 않는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 공통 생성 판본이다.</summary>
        public GumpCreateState Create { get; } = new();
        /// <summary>같은 기본/파생 필드를 소유하는 실제 노드다.</summary>
        public MessageGumpNode Node { get; } = new();
        /// <summary>현재 명시 메타 이름 선택 입력이다.</summary>
        public uint Challenge;
        /// <summary>명시 번역 반환 입력 번호다.</summary>
        public int Translation;
        /// <summary>외부 효과가 현재 필드를 바꾸는 명시 입력 단계다.</summary>
        public uint Mutation;
        /// <summary>실제 현재 시각 입력이며 원문 double 비트 그대로 쓴다.</summary>
        public double Wall;
        /// <summary>실제 외부 효과 순서/인자를 보존한다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>기존 원문 BYTE입력 전체를 기반 노드와 같은 객체로 옮긴다.</summary>
        public Scene()
        {
            GumpCreateNode original = GumpRawSupport.Decode(Enumerable.Repeat((byte)0xa5, 160).ToArray());
            // 같은 기본 속성의 물리 입력만 복사하며 생성/기대 계산은 하지 않는다.
            foreach (var property in typeof(GumpCreateNode).GetProperties()) if (property.CanWrite) property.SetValue(Node, property.GetValue(original));
            original.Positioning.CopyTo(Node.Positioning, 0); original.TextContext.CopyTo(Node.TextContext, 0);
            Node.Head = Node.Reserved = Node.Trailing = Canary; Node.Kind = Node.Player = Node.Parameter = unchecked((int)Canary);
            Node.Deadline = BitConverter.UInt64BitsToDouble(0xa5a5a5a5a5a5a5a5);
        }
        /// <summary>명시 외부 효과만 현재 필드를 변경한다.</summary>
        private void Mutate(uint phase)
        {
            if (Mutation != phase) return;
            if (phase == 1) { Node.Player = 3; Node.Deadline = 42.5; } else { Node.Player = 8; Node.Parameter = 123; }
        }
        /// <summary>공통 Text/이름/번역/Style/Fit의 입력 경계만 재생한다.</summary>
        public MessageGumpHooks Hooks() => new()
        {
            Node = token => { Assert.Equal(Token, token); return Node; },
            ConstructText = token => { Assert.Equal(Token, token); Trace.Add("Text"); Node.Vtable = 0x5144d4; Node.Flags = 0x400001; Node.Command = 45; Node.Serial = 41; Node.Head = 0; Array.Clear(Node.TextContext); Node.TextContext[6] = Node.TextContext[7] = 1; },
            Challenge = () => Challenge,
            PlayerName = player => { Trace.Add("PlayerName," + unchecked((uint)player)); Mutate(1); },
            ChallengePlayerName = player => { Trace.Add("ChallengeName," + unchecked((uint)player)); Mutate(1); },
            Translate = value => { Trace.Add("Translate," + Hex(value)); Mutate(2); return new[] { "~E~wGame Paused!", "", "~E~yPause\xff!" }[Translation]; },
            Style = (token, value) => { Assert.Equal(Token, token); Trace.Add("Style," + Hex(value)); Node.Head = 0x12408000; },
            Fit = (token, x, y) => { Assert.Equal(Token, token); Trace.Add($"Fit,{x},{y}"); Node.BaseWidth = Node.Width = 51.25f; Node.BaseHeight = Node.Height = 13.5f; },
        };
        /// <summary>기존 기반160BYTE 뒤 실제 파생32BYTE만 원문 offset으로 직렬화한다.</summary>
        public string Snapshot()
        {
            byte[] raw = new byte[192]; Convert.FromHexString(GumpRawSupport.Encode(Node)).CopyTo(raw, 0);
            BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(0xa0), Node.Head); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0xa4), Node.Kind); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0xa8), Node.Player); BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(0xac), Node.Reserved);
            BinaryPrimitives.WriteDoubleLittleEndian(raw.AsSpan(0xb0), Node.Deadline); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0xb8), Node.Parameter); BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(0xbc), Node.Trailing); return Convert.ToHexStringLower(raw);
        }
        /// <summary>원문 현재 벽시각과 같은 Idle 등록 경계만 추가한다.</summary>
        public MessageGumpHooks TimedHooks() => Hooks() with
        {
            WallSeconds = () => { Trace.Add("Wall," + DoubleHex(Wall)); return Wall; },
            Idle = (token, value) => { Assert.Equal(Token, token); Assert.True(value); Trace.Add("Idle,1"); Node.Flags |= 0x80; },
            WarningSound = () => Trace.Add("Sound"),
        };
    }
    /// <summary>원문 BYTE 문자열을 부호/재인코딩 손실 없이 관측한다.</summary>
    private static string Hex(string value) => Convert.ToHexStringLower(Encoding.Latin1.GetBytes(value));
    /// <summary>double의 실제 little endian 관측 문자열이다.</summary>
    private static string DoubleHex(double value) { byte[] raw = new byte[8]; BinaryPrimitives.WriteDoubleLittleEndian(raw, value); return Convert.ToHexStringLower(raw); }
    /// <summary>원본324Pause의 전체192BYTE·이름/번역/측정 순서와 외부 현재 필드 변화를 대조한다.</summary>
    [Fact]
    public void Original324PauseConstructorsMatchAllBytesAndEffects()
    {
        int count = 0;
        // 기대 결과는 제품 생성자와 무관한 기존 원문 fixture에서만 읽는다.
        foreach (string[] row in X86Fixture.Read("message-gump"))
        {
            uint[] input = row[0].Split(',').Select(X86Fixture.UInt).ToArray(); var scene = new Scene { Challenge = input[0], Translation = (int)input[3], Mutation = input[4] };
            var message = new MessageGump(scene.Create, scene.Hooks()); Assert.Equal(Token, message.Construct(Token, 11, unchecked((int)input[1]), unchecked((int)input[2])));
            Assert.Equal(row[1], scene.Snapshot()); Assert.Equal(row[2], string.Join(';', scene.Trace)); count++;
        }
        Assert.Equal(324, count);
    }
    /// <summary>원본90시간 메시지의 signed CRT초·stamp와192BYTE·10분의1초 기한을 대조한다.</summary>
    [Fact]
    public void Original90GameTimeConstructorsMatchCurrentClockAndBytes()
    {
        int count = 0;
        // 원문 시계/번역/벽시각 입력과 기대 출력을 섞지 않는다.
        foreach (string[] row in X86Fixture.Read("game-time-message"))
        {
            var scene = new Scene { Wall = BinaryPrimitives.ReadDoubleLittleEndian(Convert.FromHexString(row[2])) }; var game = new ClientGameplayGlobals(); game.BattleClockStamp.Value = 0x87654321; game.BattleClockOrigin.Value = X86Fixture.UInt(row[1]);
            var hooks = scene.TimedHooks() with { GameTimeSeconds = () => game.ReadGameTimeSeconds(() => { scene.Trace.Add("Clock," + row[0]); return X86Fixture.UInt(row[0]); }),
                Translate = value => { scene.Trace.Add("Translate," + Hex(value)); return new[] { "~E~yGame Time~r:~w %d:%02d:%02d", "~ETime %d/%02d/%02d", "" }[X86Fixture.Int(row[3])]; } };
            Assert.Equal(Token, new MessageGump(scene.Create, hooks).Construct(Token, 16, 1, 0)); Assert.Equal(row[4], scene.Snapshot()); Assert.Equal(X86Fixture.UInt(row[5]), game.BattleClockStamp.Value);
            string expected = string.Join(';', row[6].Split(';').Where(value => !value.StartsWith("Format,"))); Assert.Equal(expected, string.Join(';', scene.Trace)); count++;
        }
        Assert.Equal(90, count);
    }
    /// <summary>원본50경고의 NULL/빈/첫NUL/폭·정밀도·시간과 전체192BYTE를 대조한다.</summary>
    [Fact]
    public void Original50WarningsMatchTextAbiBytesAndEffects()
    {
        int count = 0; ReadOnlyMemory<byte>?[] sources = ["Warning"u8.ToArray(), Array.Empty<byte>(), "A\0tail"u8.ToArray(), Encoding.Latin1.GetBytes("~B~E~yWarning\xff"), null];
        // 실제 서로 다른50원문 입력의 결과를 하나씩 비교한다.
        foreach (string[] row in X86Fixture.Read("warning-message"))
        {
            var scene = new Scene { Wall = BinaryPrimitives.ReadDoubleLittleEndian(Convert.FromHexString(row[2])) };
            var hooks = scene.TimedHooks() with { Translate = value => { scene.Trace.Add("Translate," + Hex(value)); return new[] { "%s", "~E~w[%s]", "", "%.3s", "%% %s" }[X86Fixture.Int(row[1])]; } };
            new MessageGump(scene.Create, hooks).Construct(Token, 17, 0, 0, sources[X86Fixture.Int(row[0])]); Assert.Equal(row[3], scene.Snapshot()); Assert.Equal(row[4], string.Join(';', scene.Trace)); count++;
        }
        Assert.Equal(50, count);
    }
    /// <summary>현재 입력 문자열은 음향/번역 뒤에 읽고 실패 위치의 파생 필드/기한 접두를 보존한다.</summary>
    [Fact]
    public void CurrentSourceAndSelectedFailureKeepNativePrefix()
    {
        byte[] input = new byte[32]; "before\0"u8.CopyTo(input); var scene = new Scene(); string? shown = null;
        var hooks = scene.TimedHooks() with { WarningSound = () => { "sound\0"u8.CopyTo(input); scene.Node.Player = 8; scene.Node.Parameter = 41; }, Translate = _ => { "translated\0"u8.CopyTo(input); return "[%s]"; }, Style = (_, text) => shown = text };
        new MessageGump(scene.Create, hooks).Construct(Token, 17, 0, 0, input); Assert.Equal("[translated]", shown); Assert.Equal((8, 41, 10.0), (scene.Node.Player, scene.Node.Parameter, scene.Node.Deadline));
        var failure = new Scene(); var failHooks = failure.TimedHooks() with { Translate = _ => "%s", Idle = (_, _) => throw new IOException("Idle 실패") };
        Assert.Throws<IOException>(() => new MessageGump(failure.Create, failHooks).Construct(Token, 17, 0, 0, "warning"u8.ToArray())); Assert.Equal(10, failure.Node.Deadline); Assert.Equal(0x12408000u, failure.Node.Head); Assert.DoesNotContain(failure.Trace, value => value.StartsWith("Fit,"));
    }
    /// <summary>원문 문자열 폭/정밀도·NUL/NULL과 지역 버퍼·미공급 인자 범위를 구별한다.</summary>
    [Fact]
    public void WarningFormattingPreservesByteContract()
    {
        Assert.Equal("(null)", MessageTextFormat.Warning("%s", null)); Assert.Equal("", MessageTextFormat.Warning("%s", Array.Empty<byte>())); Assert.Equal("A", MessageTextFormat.Warning("%s", "A\0tail"u8.ToArray()));
        Assert.Equal("value", MessageTextFormat.Warning("%s\0%q", "value"u8.ToArray())); Assert.Equal("%", MessageTextFormat.Warning("%%", null)); Assert.Equal("abc  ", MessageTextFormat.Warning("%-5.3s", "abcdef"u8.ToArray())); Assert.Equal("abc", MessageTextFormat.Warning("%.999s", "abc"u8.ToArray()));
        Assert.Equal(255, MessageTextFormat.Warning("%s", Enumerable.Repeat((byte)'x', 255).ToArray()).Length); Assert.Throws<ArgumentOutOfRangeException>(() => MessageTextFormat.Warning("%s", new byte[256].Select(_ => (byte)'x').ToArray())); Assert.Throws<InvalidOperationException>(() => MessageTextFormat.Warning("%s %s", "one"u8.ToArray()));
    }
    /// <summary>clock이 바꾼 현재 원점과 실패 전후 stamp를 보존하고 FrameTime으로 대체하지 않는다.</summary>
    [Fact]
    public void CurrentClockOriginAndFailurePreserveExactStamp()
    {
        var game = new ClientGameplayGlobals(); game.BattleClockStamp.Value = 9;
        Assert.Equal(1, game.ReadGameTimeSeconds(() => { game.BattleClockOrigin.Value = 2000; return 3001; })); Assert.Equal(3001u, game.BattleClockStamp.Value);
        Assert.Throws<IOException>(() => game.ReadGameTimeSeconds(() => throw new IOException())); Assert.Equal(3001u, game.BattleClockStamp.Value); game.BattleClockOrigin.Value = 0x80000000; Assert.Equal(-2147483, game.ReadGameTimeSeconds(() => 0));
    }
}
