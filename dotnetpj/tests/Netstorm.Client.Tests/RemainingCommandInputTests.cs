using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RemainingCommandInputTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>받는 곳이 없던 명령과 화면 모드·설정 저장의 순서를 확인한다. 2026-12-25 DN 2.471에서 추가했다.</summary>
public sealed class RemainingCommandInputTests
{
    /// <summary>팁 단추는 번호를 바꿔 저장하고, OK는 저장만 한다. 뗌은 효과 없이 소비한다.</summary>
    /// <param name="start">누르기 전 번호다.</param><param name="parameter">단추 값이다.</param>
    /// <param name="expected">저장할 번호다.</param><param name="shown">다음 팁을 여는지다.</param>
    [Theory]
    [InlineData(5u, 1, 4u, true)]
    [InlineData(5u, 2, 6u, true)]
    [InlineData(5u, 3, 6u, false)]
    [InlineData(5u, 0, 5u, true)]
    [InlineData(0u, 1, 0u, true)]
    [InlineData(0x7fffffffu, 2, 0u, true)]
    public void TellTipStoresNumberAndReopens(uint start, int parameter, uint expected, bool shown)
    {
        var number = new UIntBox { Value = start }; var calls = new List<string>();
        Assert.True(TellTipInput.Dispatch(new(TellTipInput.Command, 0, parameter), number, (key, value) => calls.Add(key + "=" + value), calls.Add));
        Assert.Equal(expected, number.Value);
        Assert.Equal(shown ? ["tipNumber=" + expected, "Tips"] : new[] { "tipNumber=" + expected }, calls);
        calls.Clear();
        Assert.True(TellTipInput.Dispatch(new(TellTipInput.Command | InputCode.Release, 0, 2), number, (_, _) => calls.Add("set"), calls.Add));
        Assert.False(TellTipInput.Dispatch(new(0x02000013, 0, 2), number, (_, _) => calls.Add("set"), calls.Add));
        Assert.Empty(calls);
    }

    /// <summary>잠긴 구역은 안내만 하고, 열린 구역은 상태 전송·항해·상태 실행 뒤 구역 표를 그대로 둔다.</summary>
    [Fact]
    public void ZoneDescendKeepsOriginalOrder()
    {
        byte[] records = new byte[NativeMetaZoneDescend.Stride * NativeMetaZoneDescend.Count], current = new byte[0x80];
        Put(records, 3 * 144 + 0x84, 1); Put(records, 7 * 144, 2); Put(records, 7 * 144 + 0x88, 11); Put(records, 7 * 144 + 0x8c, 12);
        var calls = new List<string>();
        var hooks = new NativeMetaZoneDescendHooks
        {
            Subscriber = () => 0x01020304, Tell = calls.Add, SendStatus = packet => calls.Add(Convert.ToHexString(packet)),
            Sail = (x, y) => calls.Add($"sail {x},{y}"), LeaveDisplay = () => calls.Add("leave"),
            RunState = () => { calls.Add("run"); Array.Clear(records); },
        };
        NativeMetaZoneDescend.Run(3, records, current, hooks);
        Assert.Equal(["ZoneLocked"], calls); Assert.Equal(new byte[0x80], current); calls.Clear();
        NativeMetaZoneDescend.Run(2, records, current, hooks);
        Assert.Equal(["011F0C000403020180000000", "sail 11,12", "leave", "run"], calls);
        Assert.Equal(19u, BinaryPrimitives.ReadUInt32LittleEndian(current)); Assert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(current.AsSpan(0x34))); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(current.AsSpan(0x40)));
        Assert.Equal(11u, BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(7 * 144 + 0x88)));
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMetaZoneDescend.Run(51, records, current, hooks));
    }

    /// <summary>창 모드 요청은 전체화면 비트를 정리하고, 바뀐 실제 모드를 다음 실행 모드로 저장한다.</summary>
    [Fact]
    public void ScreenModeTransitionRemembersActualMode()
    {
        uint mode = 1; var calls = new List<string>();
        ScreenModeTransitionHooks hooks = new() { Current = () => mode, Change = next => { calls.Add("change " + next); mode = next; }, Diagnostic = calls.Add, Remember = full => calls.Add("save " + full), Refresh = () => calls.Add("refresh") };
        ScreenModeTransition.Run(0x54, hooks);
        Assert.Equal(["change 2", "save 0", "refresh"], calls); calls.Clear();
        ScreenModeTransition.Run(2, hooks); // 같은 모드면 장치는 건드리지 않고 저장과 다시 그리기만 한다.
        Assert.Equal(["save 0", "refresh"], calls);
    }

    /// <summary>전환이 실패하면 기록하고 이전 모드로 돌아간 결과를 저장한다. 복구 실패는 숨기지 않는다.</summary>
    [Fact]
    public void ScreenModeTransitionRestoresPreviousMode()
    {
        uint mode = 2; bool broken = false; var calls = new List<string>();
        ScreenModeTransitionHooks hooks = new() { Current = () => mode, Change = next => { calls.Add("change " + next); if (next == 9 || broken) throw new InvalidOperationException("모드 없음"); mode = next; }, Diagnostic = calls.Add, Remember = full => calls.Add("save " + full), Refresh = () => calls.Add("refresh") };
        ScreenModeTransition.Run(9, hooks);
        Assert.Equal(["change 9", ScreenModeTransition.FailureText, "change 2", "save 0", "refresh"], calls); calls.Clear(); broken = true;
        Assert.Throws<InvalidOperationException>(() => ScreenModeTransition.Run(9, hooks));
        Assert.Equal(["change 9", ScreenModeTransition.FailureText, "change 2"], calls);
    }

    /// <summary>매핑 오류일 때만 새 파일로 바꿔 끼우고 임시 폴더를 남기지 않는다. 다른 오류는 그대로 낸다.</summary>
    [Fact]
    public void MappedOptionsFileIsReplaced()
    {
        string root = Directory.CreateTempSubdirectory("ns-options-").FullName;
        try
        {
            string path = Path.Combine(root, "options.cfg"); File.WriteAllBytes(path, [1, 2]);
            OptionsDiskWriter.Write(path, [3, 4, 5], (_, _) => throw new IOException("매핑", unchecked((int)0x800704c8)));
            Assert.Equal<byte>([3, 4, 5], File.ReadAllBytes(path));
            Assert.Equal([path], Directory.GetFileSystemEntries(root));
            Assert.Throws<IOException>(() => OptionsDiskWriter.Write(path, [9], (_, _) => throw new IOException("공유", unchecked((int)0x80070020))));
            Assert.Equal<byte>([3, 4, 5], File.ReadAllBytes(path));
            OptionsDiskWriter.Write(path, [7]);
            Assert.Equal<byte>([7], File.ReadAllBytes(path));
        }
        finally { Directory.Delete(root, true); }
    }

    /// <summary>네 바이트를 낮은 자리부터 쓴다.</summary>
    /// <param name="bytes">쓸 배열이다.</param><param name="at">시작 자리다.</param><param name="value">값이다.</param>
    private static void Put(byte[] bytes, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(at), value);
}
