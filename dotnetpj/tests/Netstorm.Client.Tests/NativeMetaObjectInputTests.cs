using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 메타 영역의 실제 명령과 확인 요청 경계를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/NativeMetaObjectInput.cpp의 영역 명령을 검사한다.</summary>
public sealed class NativeMetaObjectInputTests
{
    /// <summary>원문 네 주소만 해당 명령값으로 해석한다.</summary>
    [Theory]
    [InlineData(0x542754u, 0x02000017u)]
    [InlineData(0x542ac0u, 0x020000f3u)]
    [InlineData(0x5428a4u, 0x0200006bu)]
    [InlineData(0x542a94u, 0x020000e8u)]
    public void RecognizesOriginalCommand(uint address, uint command)
    {
        Assert.Equal(command, NativeMetaObjectInput.CommandValue(address));
        Assert.Null(NativeMetaObjectInput.CommandValue(0));
    }

    /// <summary>입력 마스크와 부호 있는 현재 영역 번호를 보존하고 실제 확인 요청만 보낸다.</summary>
    [Fact]
    public void RequestsCurrentSignedZoneOnlyOnPress()
    {
        var calls = new List<string>();
        Assert.False(NativeMetaObjectInput.DispatchZoneRequest(new(0x020000e7, 0, 3), null));
        Assert.True(NativeMetaObjectInput.DispatchZoneRequest(new(0x120000e8, 0, -12), calls.Add));
        Assert.Equal(["QueryDecendToChalLevel(-12)"], calls);
        Assert.True(NativeMetaObjectInput.DispatchZoneRequest(new(0x820000e8, 0, 4), null));
        Assert.Single(calls);
        Assert.Throws<InvalidOperationException>(() => NativeMetaObjectInput.DispatchZoneRequest(new(0x020000e8, 0, 7), null));
    }

    /// <summary>현재 객체 물리를 만든다. 0x30바이트이며 필요한 필드만 채운다.</summary>
    private static byte[] ObjectBytes(uint type, uint index)
    {
        var bytes = new byte[0x30];
        bytes[10] = (byte)type;
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(0x0c, 2), (ushort)index);
        return bytes;
    }

    /// <summary>현재 CS를 준비한다.</summary>
    private static ClientChallengeGlobals Challenge()
    {
        var challenge = new ClientChallengeGlobals();
        Assert.True(challenge.Prepare());
        return challenge;
    }

    /// <summary>기본 메뉴 하위 장치를 묶는다. 번역은 그대로 돌려준다.</summary>
    private static NativeMetaObjectInputHooks MenuHooks(List<string> hooks, Func<string>? typeName = null, Func<string?>? helpWord = null)
    {
        return new()
        {
            Begin = () => hooks.Add("begin"),
            TypeName = typeName ?? (() => "Workshop"),
            Title = title => hooks.Add("title:" + title),
            HelpWord = helpWord ?? (() => "Help"),
            Command = address => NativeMetaObjectInput.CommandValue(address) ?? throw new InvalidOperationException("명령 미등록"),
            Item = (text, command, argument) => hooks.Add($"item:{text}:{command:x}:{argument}"),
            DescriptionParameter = battle => 0x100u + battle,
            Translate = key => key,
            Reference = (sid, point) => hooks.Add($"reference:{sid}:{point.X},{point.Y}"),
            Project = (x, y) => new ScreenPoint(0, 0),
            FrameZero = _ => [30, 30, 0, 0],
            Query = query => hooks.Add("query:" + query),
            Queue = (command, first, second) => hooks.Add($"queue:{command:x}:{first}:{second}"),
            Assertion = (expression, file, line) => hooks.Add($"assert:{expression}:{line}"),
            PlayerMenu = (index, point) => hooks.Add($"player:{index}:{point.X},{point.Y}"),
        };
    }

    /// <summary>배율이 맞지 않으면 메뉴 없이 거짓이다.</summary>
    [Fact]
    public void RejectsMismatchedFixedScaleWithoutMenu()
    {
        var challenge = Challenge();
        var hooks = MenuHooks([]);
        byte[] @object = ObjectBytes(challenge.BattleType, 1);
        BinaryPrimitives.WriteUInt16LittleEndian(@object.AsSpan(8, 2), 1);
        var globals = new NativeMetaObjectInputGlobals { Challenge = challenge, LocalOwner = 1 };
        Assert.False(NativeMetaObjectInput.InputNativeMetaObject(7, @object, new(InputCode.RightButton, 3, 4), globals, hooks));
        byte[] zone = ObjectBytes(161, 3);
        BinaryPrimitives.WriteUInt16LittleEndian(zone.AsSpan(8, 2), 1);
        Assert.False(NativeMetaObjectInput.InputNativeMetaZoneObject(7, zone, new(InputCode.RightButton, 3, 4), new byte[51 * 144], hooks));
    }

    /// <summary>전투 섬이 아니면 같은 참가자 메뉴에 현재 좌표를 전달한다.</summary>
    [Fact]
    public void OpensPlayerMenuForNonBattleType()
    {
        var challenge = Challenge();
        var calls = new List<string>();
        byte[] @object = ObjectBytes(108, 2);
        var globals = new NativeMetaObjectInputGlobals { Challenge = challenge, LocalOwner = 1 };
        Assert.True(NativeMetaObjectInput.InputNativeMetaObject(9, @object, new(InputCode.RightButton, 11, 12), globals, MenuHooks(calls)));
        Assert.Equal(["player:2:11,12"], calls);
    }

    /// <summary>오른쪽 전투 섬은 제목·도움말·부착 순서로 메뉴를 만든다.</summary>
    [Fact]
    public void BuildsBattleTitleMenuOnRightButton()
    {
        var challenge = Challenge();
        var calls = new List<string>();
        byte[] @object = ObjectBytes(challenge.BattleType, 1);
        var globals = new NativeMetaObjectInputGlobals { Challenge = challenge, LocalOwner = 1 };
        Assert.True(NativeMetaObjectInput.InputNativeMetaObject(9, @object, new(InputCode.RightButton, 11, 12), globals, MenuHooks(calls)));
        Assert.Equal(["begin", "title:Workshop\n", "item:Help:2000017:109", "reference:9:11,12"], calls);
    }

    /// <summary>자기 전투 섬의 설명 조건이 맞으면 변경 행을 덧붙인다.</summary>
    [Fact]
    public void AppendsDescriptionForOwnedBattleWithFlag()
    {
        var challenge = Challenge();
        Memory<byte> own = challenge.Participant(1);
        BinaryPrimitives.WriteUInt32LittleEndian(own.Span.Slice(0xa4, 4), 1);
        own.Span[0x64] = 4;
        var calls = new List<string>();
        byte[] @object = ObjectBytes(challenge.BattleType, 1);
        var globals = new NativeMetaObjectInputGlobals { Challenge = challenge, LocalOwner = 1 };
        Assert.True(NativeMetaObjectInput.InputNativeMetaObject(9, @object, new(InputCode.RightButton, 1, 2), globals, MenuHooks(calls)));
        Assert.Equal(["begin", "title:Workshop\n", "item:Help:2000017:109", "item:Change Description...:20000f3:257", "reference:9:1,2"], calls);
    }

    /// <summary>제목이 256바이트에 닿으면 원문과 같이 거부한다.</summary>
    [Fact]
    public void RejectsTitleAt256Bytes()
    {
        var challenge = Challenge();
        byte[] @object = ObjectBytes(challenge.BattleType, 1);
        var globals = new NativeMetaObjectInputGlobals { Challenge = challenge, LocalOwner = 1 };
        var hooks = MenuHooks([], () => new string('a', 255));
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMetaObjectInput.InputNativeMetaObject(9, @object, new(InputCode.RightButton, 0, 0), globals, hooks));
    }

    /// <summary>도움말 NULL은 원문 진단 뒤 명시 실패한다.</summary>
    [Fact]
    public void AssertsMissingHelpWord()
    {
        var challenge = Challenge();
        byte[] @object = ObjectBytes(challenge.BattleType, 1);
        var globals = new NativeMetaObjectInputGlobals { Challenge = challenge, LocalOwner = 1 };
        var calls = new List<string>();
        var hooks = MenuHooks(calls, null, () => null);
        Assert.Throws<InvalidOperationException>(() => NativeMetaObjectInput.InputNativeMetaObject(9, @object, new(InputCode.RightButton, 0, 0), globals, hooks));
        Assert.Equal(["begin", "title:Workshop\n", "assert:helpWord:510"], calls);
    }

    /// <summary>빈 좌석은 자기 전투일 때 실제 입력 큐에 예약한다.</summary>
    [Fact]
    public void QueuesEmptySeatForOwnBattle()
    {
        var challenge = Challenge();
        Memory<byte> record = challenge.Battle(1);
        BinaryPrimitives.WriteInt32LittleEndian(record.Span.Slice(0x18, 4), 0);
        BinaryPrimitives.WriteInt32LittleEndian(record.Span.Slice(0x1c, 4), 100);
        var calls = new List<string>();
        byte[] @object = ObjectBytes(challenge.BattleType, 1);
        var globals = new NativeMetaObjectInputGlobals { Challenge = challenge, LocalOwner = 1 };
        Assert.True(NativeMetaObjectInput.InputNativeMetaObject(9, @object, new(InputCode.LeftButton, 5, 5), globals, MenuHooks(calls)));
        Assert.Equal(["queue:200006b:0:260"], calls);
    }

    /// <summary>남의 전투 좌석은 확인 요청을 보낸다.</summary>
    [Fact]
    public void QueriesLeaveJoinForForeignBattleSeat()
    {
        var challenge = Challenge();
        Memory<byte> record = challenge.Battle(1);
        BinaryPrimitives.WriteInt32LittleEndian(record.Span.Slice(0x18, 4), 0);
        BinaryPrimitives.WriteInt32LittleEndian(record.Span.Slice(0x1c, 4), 100);
        Memory<byte> own = challenge.Participant(1);
        BinaryPrimitives.WriteUInt32LittleEndian(own.Span.Slice(0xa4, 4), 2);
        var calls = new List<string>();
        byte[] @object = ObjectBytes(challenge.BattleType, 1);
        var globals = new NativeMetaObjectInputGlobals { Challenge = challenge, LocalOwner = 1 };
        Assert.True(NativeMetaObjectInput.InputNativeMetaObject(9, @object, new(InputCode.LeftButton, 5, 5), globals, MenuHooks(calls)));
        Assert.Equal(["query:QueryLeaveJoinChalBattle(260)"], calls);
    }

    /// <summary>영역 표식은 제목·하강·도움말·부착 순서로 메뉴를 만든다.</summary>
    [Fact]
    public void BuildsZoneMenuWithCurrentNumber()
    {
        var zones = new byte[51 * 144];
        BinaryPrimitives.WriteUInt32LittleEndian(zones.AsSpan(3 * 144, 4), 3);
        var calls = new List<string>();
        byte[] @object = ObjectBytes(161, 3);
        var hooks = MenuHooks(calls);
        Assert.True(NativeMetaObjectInput.InputNativeMetaZoneObject(9, @object, new(InputCode.RightButton, 7, 8), zones, hooks));
        Assert.Equal(["begin", "title:Challenge Area (id 3)\n", "item:Decend to this Level:20000e8:3", "item:Help:2000017:161", "reference:9:7,8"], calls);
    }

    /// <summary>영역 범위를 벗어나면 원문 포인터 대신 명시 실패한다.</summary>
    [Fact]
    public void RejectsZoneOutsideRecords()
    {
        byte[] @object = ObjectBytes(161, 60);
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMetaObjectInput.InputNativeMetaZoneObject(9, @object, new(InputCode.RightButton, 0, 0), new byte[51 * 144], MenuHooks([])));
    }
}
