using System.Buffers.Binary;
using Netstorm.Client.Input;

namespace Netstorm.Client.Tests; // 테마 재장전의 목록 순서와 동적 조회를 검증한다.

/// <summary>현재 목록과 실제 좌표를 지형 갱신에 전달하는 명령 경계다.</summary>
public sealed class GameMenuReloadThemesTests
{
    /// <summary>첫 목록이 갱신 중 늘어나면 다시 읽고 두 번째 목록은 그 뒤에 처리한다.</summary>
    [Fact]
    public void ReloadRechecksCurrentCountAndPreservesFormBits()
    {
        var first = new List<uint> { 1 }; var second = new List<uint> { 3 };
        var calls = new List<(uint X, uint Y)>();
        var hooks = new GameMenuReloadThemesHooks
        {
            Metamap = () => false, Count = isSecond => (isSecond ? second : first).Count,
            Sid = (isSecond, index) => (isSecond ? second : first)[checked((int)index)],
            Form = sid =>
            {
                byte[] raw = new byte[22]; BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(14), sid * 10);
                BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(18), sid * 100); return raw;
            },
            Reload = (x, y) => { calls.Add((x, y)); if (x == 10) first.Add(2); }
        };
        Assert.True(GameMenuReloadThemes.Dispatch(new InputEvent(0x02000123u, 0, 0), hooks));
        Assert.Equal(new[] { (10u, 100u), (20u, 200u), (30u, 300u) }, calls);
    }

    /// <summary>다른 명령·뗌·메타맵은 목록이나 폼을 조회하지 않는다.</summary>
    [Fact]
    public void ReleaseAndMetamapAvoidLists()
    {
        var hooks = new GameMenuReloadThemesHooks
        {
            Metamap = () => true, Count = _ => throw new InvalidOperationException(),
            Sid = (_, _) => throw new InvalidOperationException(), Form = _ => throw new InvalidOperationException(),
            Reload = (_, _) => throw new InvalidOperationException()
        };
        Assert.False(GameMenuReloadThemes.Dispatch(new InputEvent(0x02000124u, 0, 0), null!));
        Assert.True(GameMenuReloadThemes.Dispatch(new InputEvent(0x82000123u, 0, 0), null!));
        Assert.True(GameMenuReloadThemes.Dispatch(new InputEvent(0x02000123u, 0, 0), hooks));
    }
}
