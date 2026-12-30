using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Net;

// State 공통 확정과 Editor 수신 등록의 대여·반납을 검증한다.
namespace Netstorm.Client.Tests;

// H-1f1c2 State 공통 확정·수신 등록을 검사한다. 2026-12-02 H-1f1c에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>첫 DWORD와 나머지 채움 값으로 144바이트 편집 확정 블록을 만든다.</summary>
    private static byte[] CommitBlock(uint first, uint fill = 0)
    {
        byte[] block = new byte[144];
        BinaryPrimitives.WriteUInt32LittleEndian(block.AsSpan(0, 4), first);
        // 블록의 4바이트 이후를 4바이트 단위로 채움 값으로 채운다.
        for (int index = 4; index < 144; index += 4) BinaryPrimitives.WriteUInt32LittleEndian(block.AsSpan(index, 4), fill);
        return block;
    }

    /// <summary>원문 State 확정 계약의 모든 분기를 값으로만 판정한다. 2026-12-02 H-1f1c에서 추가됐다.</summary>
    [Fact]
    public void NativeEditorCommitStateConfirmationCoversAllBranches()
    {
        byte[] request = CommitBlock(1, 7), previous = CommitBlock(2, 8);
        byte[] current = CommitBlock(0, 7), immediate = CommitBlock(0, 9), next = CommitBlock(4, 10);
        byte[] phase = (byte[])request.Clone(), old = (byte[])previous.Clone();
        ExistingEditorCommitState.Confirm(request, previous, current, immediate, next, phase, old);
        Assert.True(ExistingEditorCommitState.IsExistingFortEntry(1, false));
        Assert.True(ExistingEditorCommitState.IsExistingFortEntry(2, false));
        Assert.True(ExistingEditorCommitState.IsExistingFortEntry(6, true));
        Assert.False(ExistingEditorCommitState.IsExistingFortEntry(6, false));
        Assert.False(ExistingEditorCommitState.IsExistingFortEntry(7, true));
        // 편집 분기(요청6)는 일반 복귀 다음0을 요구한다.
        byte[] request6 = CommitBlock(6, 7);
        byte[] phase6 = (byte[])request6.Clone();
        ExistingEditorCommitState.Confirm(request6, previous, current, immediate, CommitBlock(0, 10), phase6, old);
        // 입력 블록을 복사해 첫 DWORD를 1 늘린 값을 돌려준다.
        static byte[] Bumped(byte[] source) { var copy = (byte[])source.Clone(); BinaryPrimitives.WriteUInt32LittleEndian(copy.AsSpan(0, 4), BinaryPrimitives.ReadUInt32LittleEndian(copy.AsSpan(0, 4)) + 1); return copy; }
        // 입력 블록을 복사해 두 번째 DWORD를 1 늘린 값을 돌려준다.
        static byte[] BumpedTail(byte[] source) { var copy = (byte[])source.Clone(); BinaryPrimitives.WriteUInt32LittleEndian(copy.AsSpan(4, 4), BinaryPrimitives.ReadUInt32LittleEndian(copy.AsSpan(4, 4)) + 1); return copy; }
        Assert.Throws<InvalidOperationException>(() => ExistingEditorCommitState.Confirm(request, previous, Bumped(current), immediate, next, phase, old));
        Assert.Throws<InvalidOperationException>(() => ExistingEditorCommitState.Confirm(request, previous, current, Bumped(immediate), next, phase, old));
        Assert.Throws<InvalidOperationException>(() => ExistingEditorCommitState.Confirm(request, previous, current, immediate, CommitBlock(5, 10), phase, old));
        Assert.Throws<InvalidOperationException>(() => ExistingEditorCommitState.Confirm(request6, previous, current, immediate, CommitBlock(4, 10), phase6, old));
        Assert.Throws<InvalidOperationException>(() => ExistingEditorCommitState.Confirm(request, previous, current, immediate, next, Bumped(phase), old));
        Assert.Throws<InvalidOperationException>(() => ExistingEditorCommitState.Confirm(request, previous, current, immediate, next, phase, Bumped(old)));
        Assert.Throws<InvalidOperationException>(() => ExistingEditorCommitState.Confirm(request, previous, BumpedTail(current), immediate, next, phase, old));
        Assert.Throws<ArgumentException>(() => ExistingEditorCommitState.Confirm(new byte[10], previous, current, immediate, next, phase, old));
    }

    /// <summary>준비되지 않은 Session의 확정은 등록에 닿기 전에 명시 실패한다. 2026-12-02 H-1f1c에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeEditorCommitRejectsUnpreparedSessionBeforeBinding()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        EditorObjectModes(session);
        Assert.Throws<ArgumentNullException>(() => session.ConfirmExistingEditorInstall(null!));
        var missing = Assert.Throws<InvalidOperationException>(() => session.ConfirmExistingEditorInstall(session.LocalState));
        Assert.Contains("checkpoint", missing.Message);
        Assert.False(session.NativeLoaded);
    }

    /// <summary>공개는 확정 관문 뒤에만 다다르며 강제 쓰기 없이 거부된다. 2026-12-02 H-1f1c에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeEditorPublishRequiresSameConfirmationGates()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        EditorObjectModes(session);
        Assert.Throws<ArgumentNullException>(() => session.PublishNativeEditorLoaded(null!));
        var missing = Assert.Throws<InvalidOperationException>(() => session.PublishNativeEditorLoaded(session.LocalState));
        Assert.Contains("checkpoint", missing.Message);
        Assert.False(session.NativeLoaded);
    }

    /// <summary>4x2 화면으로 편집 확정 시험에 필요한 최소 게임 객체를 만든다.</summary>
    private static ClientHostGame MinimalCommitGame()
    {
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        return new ClientHostGame(driver, HostOptions.Parse([]));
    }

    /// <summary>Game 확정은 null을 거부하고 State 확정 뒤에만 수신 등록으로 넘어간다. 2026-12-02 H-1f1c에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeEditorCommitGameConfirmsBeforeBinding()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var game = MinimalCommitGame();
        using var scene = new BombStrikeContext();
        EditorObjectModes(scene.Session);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        Assert.Throws<ArgumentNullException>(() => game.CommitNativeEditorInstall(null!, scene.Session.LocalState, dispatch, scene.Surface.Storage));
        Assert.Throws<ArgumentNullException>(() => game.CommitNativeEditorInstall(scene.Session, null!, dispatch, scene.Surface.Storage));
        Assert.Throws<ArgumentNullException>(() => game.CommitNativeEditorInstall(scene.Session, scene.Session.LocalState, null!, scene.Surface.Storage));
        Assert.Throws<ArgumentNullException>(() => game.CommitNativeEditorInstall(scene.Session, scene.Session.LocalState, dispatch, null!));
        // State 확정이 등록보다 먼저이므로 미준비 Session에서는 등록 오류가 아닌 확정 관문에서 멈춘다.
        var missing = Assert.Throws<InvalidOperationException>(() => game.CommitNativeEditorInstall(scene.Session, scene.Session.LocalState, dispatch, scene.Surface.Storage));
        Assert.Contains("checkpoint", missing.Message);
    }

    /// <summary>반납된 대여로는 최종 공개하지 않고 활성 대여도 확정 관문 뒤에만 닿는다. 2026-12-02 H-1f1c에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeEditorPublishNeedsActiveLeaseBeforeGates()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var game = MinimalCommitGame();
        using var scene = new BombStrikeContext();
        EditorObjectModes(scene.Session);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        using var probe = dispatch.Registrations.BindSession(scene.Session);
        Assert.Throws<ArgumentNullException>(() => game.PublishNativeEditorLoaded(null!, scene.Session.LocalState, probe));
        Assert.Throws<ArgumentNullException>(() => game.PublishNativeEditorLoaded(scene.Session, null!, probe));
        Assert.Throws<ArgumentNullException>(() => game.PublishNativeEditorLoaded(scene.Session, scene.Session.LocalState, null!));
        probe.Detach();
        using var lease = dispatch.Registrations.BindSession(scene.Session);
        lease.Detach();
        var dead = Assert.Throws<InvalidOperationException>(() => game.PublishNativeEditorLoaded(scene.Session, scene.Session.LocalState, lease));
        Assert.Contains("반납된 대여", dead.Message);
        Assert.False(scene.Session.NativeLoaded);
        using var live = dispatch.Registrations.BindSession(scene.Session);
        var missing = Assert.Throws<InvalidOperationException>(() => game.PublishNativeEditorLoaded(scene.Session, scene.Session.LocalState, live));
        Assert.Contains("checkpoint", missing.Message);
        Assert.False(scene.Session.NativeLoaded);
    }
}
