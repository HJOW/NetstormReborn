using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Session checkpoint의 부분 실패/미션 인계와 한 번 설치 수명을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 실제 Native 장면을 사용하며 빈 World/저장 성공을 만들지 않는다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>선택된 파일 실패는 앞선 이름 효과를 남기고 동기 범위만 닫으며 같은 Session 재시도를 막는다.</summary>
    [Fact]
    public void EditorCheckpointKeepsNameOnFileFailureAndRejectsReentry()
    {
        var (session, _, _) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            EditorObjectModes(session); string current = "first"; int writes = 0;
            var hooks = new ExistingEditorFortHooks
            {
                CurrentName = () => current, PendingName = () => "second", Compare = string.CompareOrdinal,
                InMission = () => 0, SetName = name => { current = name; writes++; },
                File = () => { Assert.True(session.EditorCheckpointRunning); throw new IOException("선택된 파일 중단"); },
            };
            Assert.Equal("선택된 파일 중단", Assert.Throws<IOException>(() => session.InstallExistingEditorCheckpoint(hooks)).Message);
            Assert.Equal("second", current); Assert.Equal(1, writes);
            Assert.False(session.EditorCheckpointRunning); Assert.False(session.EditorCheckpointReady); Assert.False(session.NativeLoaded);
            Assert.Throws<InvalidOperationException>(() => session.InstallExistingEditorCheckpoint(hooks));
            Assert.Throws<InvalidOperationException>(() => session.WithEditorPrefixUi(() => throw new IOException("금지된 prefix")));
            Assert.Throws<InvalidOperationException>(() => session.Load(new()));
            Assert.Equal(1, writes);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>원문 미션 요청 false 복귀는 World/후반/최종 공개를 완료하지 않고 동기 범위만 반납한다.</summary>
    [Fact]
    public void EditorCheckpointMissionRequestDoesNotPublishFortReady()
    {
        var (session, _, _) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            EditorObjectModes(session); int requests = 0;
            bool result = session.InstallExistingEditorCheckpoint(new()
            {
                CurrentName = () => "same", PendingName = () => "same", Compare = string.CompareOrdinal,
                InMission = () => 1, File = () => Assert.True(session.EditorCheckpointRunning),
                RequestMission = () => { requests++; Assert.True(session.EditorCheckpointRunning); },
            });
            Assert.False(result); Assert.Equal(1, requests); Assert.False(session.EditorCheckpointRunning);
            Assert.False(session.EditorCheckpointReady); Assert.False(session.EditorWorldLoaded); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
