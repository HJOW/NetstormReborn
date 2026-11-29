using System.Buffers.Binary;
using Netstorm.Core.Original;

// 기존/신규/손상 파일 부모의 재조회와 선행 부분 효과를 직접 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>Editor 파일의 현재 owner·헤더 억제·재선택·조기 반환 계약이다.</summary>
public sealed class ExistingEditorFileRetryTests
{
    /// <summary>현재20BYTE 헤더의 저장 억제 DWORD만 읽는다.</summary>
    private static uint ReadOnly(byte[] header) => BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(8, 4));
    /// <summary>선행 존재 검사를 반복하지 않고 Path/Load/State/Notify/Subscriber 뒤 현재 owner를 각각 사용한다.</summary>
    [Fact]
    public void PresentFileRequeriesOwnerAndKeepsCapturedState()
    {
        uint owner = 1, loaded = 0, validated = 0, notified = 0, subscriber = 0; int paths = 0, titles = 0; string handle = "before", configured = "";
        byte[][] states = Enumerable.Range(0, 9).Select(_ => new byte[] { 0x80, 0x5a }).ToArray(); List<uint> assertions = [];
        var hooks = new ExistingEditorFileHooks
        {
            Path = () => { paths++; owner = 2; return "current.fort"; }, Owner = () => owner,
            Load = (slot, path) => { loaded = slot; Assert.Equal("current.fort", path); owner = 3; },
            Valid = slot => { validated = slot; return 1; }, Manager = slot => { Assert.Equal(3u, slot); return 0; }, Assertion = assertions.Add,
            State = slot => { Assert.Equal(3u, slot); owner = 4; return states[slot]; }, Notify = slot => { notified = slot; owner = 5; },
            Subscriber = slot => { subscriber = slot; handle = "Sub" + slot; }, Handle = () => handle,
            SetConfig = (key, value) => { Assert.Equal("fort.mySubHandle", key); configured = value; }, Title = () => titles++,
        };
        RawExistingEditorInstallOuter.InstallPresentEditorFile(hooks);
        Assert.Equal(1, paths); Assert.Equal((2u, 3u, 4u, 5u), (loaded, validated, notified, subscriber)); Assert.Equal(new uint[] { 410 }, assertions);
        Assert.Equal(new byte[] { 0x81, 0x5a }, states[3]); Assert.Equal(new byte[] { 0x80, 0x5a }, states[4]); Assert.Equal("Sub5", configured); Assert.Equal(1, titles);
    }
    /// <summary>부재 분기는 실제 신규 child를 한 번 실행하고 기존/손상 파일 장치를 요구하지 않는다.</summary>
    [Fact]
    public void MissingFileUsesNewFortChildAndItsCurrentOwner()
    {
        uint owner = 1, alternate = 0xcccccccc, managerOwner = 0, subscriberOwner = 0; byte[] state = [0x80, 0x5a]; int titles = 0, data = 0; string configured = "";
        var missing = new NewFortMissingFileHooks
        {
            Path = () => "new.fort", Exists = _ => 0, Owner = () => owner,
            Manager = (slot, path, argument) => { Assert.Equal("new.fort", path); Assert.Equal(0u, argument); managerOwner = slot; },
            State = _ => state, Notify = slot => Assert.Equal(1u, slot), Data = () => { data++; owner = 2; },
            Subscriber = slot => subscriberOwner = slot, Handle = () => "new-handle", Configure = (key, value) => { Assert.Equal("fort.mySubHandle", key); configured = value; }, Title = () => titles++,
        };
        RawExistingEditorInstallOuter.InstallEditorFortFile(ref alternate, missing, new(), new());
        Assert.Equal(1u, alternate); Assert.Equal(1u, managerOwner); Assert.Equal(2u, subscriberOwner); Assert.Equal(new byte[] { 0x81, 0x5a }, state); Assert.Equal((1, 1), (data, titles)); Assert.Equal("new-handle", configured);
    }
    /// <summary>손상 파일 Clear 뒤 owner 변경과 로그 뒤 경로 변경을 현재 주소로 처리하고 기본 이름부터 다시 시도한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InvalidFileRetryUsesCurrentHeadersAndPath(bool defaultName)
    {
        uint owner = 1, alternate = 7; string path = "bad.fort"; int loads = 0, clears = 0, defaults = 0, titles = 0; string erased = "";
        byte[][] headers = Enumerable.Range(0, 9).Select(_ => Enumerable.Repeat((byte)0xcc, 20).ToArray()).ToArray(); byte[][] states = Enumerable.Range(0, 9).Select(_ => new byte[] { 0x80, 0x5a }).ToArray(); List<string> logs = [];
        var missing = new NewFortMissingFileHooks { Path = () => path, Exists = _ => 1 };
        var present = new ExistingEditorFileHooks
        {
            Path = () => path, Owner = () => owner, Load = (slot, name) => { loads++; Assert.Equal(loads == 1 ? "bad.fort" : "new.fort", name); }, Valid = _ => loads == 1 ? 0 : 1,
            Manager = _ => 1, State = slot => states[slot], Notify = slot => Assert.Equal(2u, slot), Subscriber = slot => Assert.Equal(2u, slot),
            Handle = () => "sub", SetConfig = (key, value) => Assert.Equal(("fort.mySubHandle", "sub"), (key, value)), Title = () => titles++,
        };
        var invalid = new InvalidEditorFileHooks
        {
            Header = slot => headers[slot], Clear = slot => { Assert.Equal(1u, slot); Assert.Equal(1u, ReadOnly(headers[slot])); clears++; owner = 2; },
            Log = (level, text) => { Assert.Equal(29u, level); logs.Add(text); if (text.StartsWith("Killing", StringComparison.Ordinal)) path = "changed-before-erase.fort"; },
            IsDefaultName = () => defaultName ? 1 : 0, Erase = name => erased = name, DefaultName = () => { defaults++; path = "new.fort"; },
        };
        RawExistingEditorInstallOuter.InstallEditorFortFile(ref alternate, missing, present, invalid);
        Assert.Equal((2, 1, 1, 1), (loads, clears, defaults, titles)); Assert.Equal(7u, alternate); Assert.Equal(1u, ReadOnly(headers[1])); Assert.Equal(0u, ReadOnly(headers[2]));
        Assert.Equal(defaultName ? "changed-before-erase.fort" : "", erased); Assert.Equal(defaultName ? 2 : 1, logs.Count); Assert.Equal("Game file was invalid.\n", logs[0]);
        Assert.Equal(new byte[] { 0x81, 0x5a }, states[2]); Assert.Equal(0xcc, headers[1][7]); Assert.Equal(0xcc, headers[1][12]);
    }
    /// <summary>Clear가 실패하면 이미 쓴 억제1을 보존하고 후속 로그/재선택을 실행하지 않는다.</summary>
    [Fact]
    public void InvalidClearFailurePreservesReadOnlyOne()
    {
        uint alternate = 0; byte[] header = new byte[20]; int logs = 0;
        var missing = new NewFortMissingFileHooks { Path = () => "bad", Exists = _ => 1 };
        var present = new ExistingEditorFileHooks { Path = () => "bad", Owner = () => 0, Load = (_, _) => logs++, Valid = _ => 0 };
        var invalid = new InvalidEditorFileHooks { Header = _ => header, Clear = _ => throw new IOException("명시 반납 중단"), Log = (_, _) => logs += 100 };
        Assert.Throws<IOException>(() => RawExistingEditorInstallOuter.InstallEditorFortFile(ref alternate, missing, present, invalid)); Assert.Equal(1u, ReadOnly(header)); Assert.Equal(1, logs);
    }
    /// <summary>헤더는 정확한20BYTE여야 하며 물리 거부 앞뒤에 Clear를 실행하지 않는다.</summary>
    [Theory]
    [InlineData(19)]
    [InlineData(21)]
    public void InvalidHeaderWidthIsRejectedBeforeClear(int width)
    {
        uint alternate = 0; byte[] header = new byte[width]; int loads = 0; bool cleared = false;
        var missing = new NewFortMissingFileHooks { Path = () => "bad", Exists = _ => 1 };
        var present = new ExistingEditorFileHooks { Path = () => "bad", Owner = () => 0, Load = (_, _) => loads++, Valid = _ => 0 };
        var invalid = new InvalidEditorFileHooks { Header = _ => header, Clear = _ => cleared = true };
        Assert.Throws<ArgumentOutOfRangeException>(() => RawExistingEditorInstallOuter.InstallEditorFortFile(ref alternate, missing, present, invalid)); Assert.False(cleared); Assert.Equal(1, loads); Assert.All(header, value => Assert.Equal(0, value));
    }
}
