using Netstorm.Client.Host;

// 실제 Session의 편집 객체 취득 경계와 반납 관문을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 월드·커서 조립에서 물리 SID 및 수명 오류를 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>커서 설치 전에는 원본 슬롯을 바꾸지 않고 취득을 거부한다.</summary>
    [Fact]
    public void CursorObjectPickupRequiresInstalledCursorBeforeMutation()
    {
        var (session, _) = Scene(); session.BuildPlayerWorldHooks(); byte[] before = session.Pool.Slot(5).ToArray();
        Assert.Throws<InvalidOperationException>(() => session.TakeWorldObjectCursor(5, 0));
        Assert.Equal(before, session.Pool.Slot(5).ToArray());
        session.ReleasePlayerProcesses(); session.ReleasePlayerRecordViews();
    }

    /// <summary>잘못된 원문 DWORD는 객체를 분리하기 전 거부하고 반납 뒤 재호출도 거부한다.</summary>
    [Fact]
    public void CursorObjectPickupRejectsInvalidOrRetiredSession()
    {
        var (session, _) = CursorDeviceScene();
        Assert.Throws<ArgumentOutOfRangeException>(() => session.TakeWorldObjectCursor(uint.MaxValue, 0));
        session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => session.TakeWorldObjectCursor(5, 0));
        session.ReleasePlayerRecordViews();
    }
}
