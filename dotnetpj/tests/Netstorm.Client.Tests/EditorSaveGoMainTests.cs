using Netstorm.Client;
using Netstorm.Client.Input;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 EditorSaveGoMainTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>Editor SaveGoMain의 원문 명령·뗌·저장 순서·실패 시 next 보존을 검사한다.</summary>
/// <remarks>2026-12-05 1.798에서 H-1f4c 메뉴 복귀 선행으로 추가했다. 근거: cpppj/tests/EditorSaveGoMainTests.cpp.</remarks>
public sealed class EditorSaveGoMainTests
{
    /// <summary>다른 명령/뗌은 next를 바꾸지 않고 y=0 누름은 저장 없이 next3을 쓴다.</summary>
    [Fact]
    public void OtherReleaseAndNoSavePressFollowOriginalOrder()
    {
        var next = new byte[144];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(next, 91);
        Assert.False(EditorSaveGoMain.Dispatch(new(0x020000ca, 0, 1), next, null));
        Assert.Equal(91u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(next));
        Assert.True(EditorSaveGoMain.Dispatch(new(EditorSaveGoMain.Command | InputCode.Release, 0, 1), next, null));
        Assert.Equal(91u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(next));
        Assert.True(EditorSaveGoMain.Dispatch(new(EditorSaveGoMain.Command, 1, 0), next, null));
        Assert.Equal(3u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(next));
    }

    /// <summary>y 비영 누름은 실제 저장 뒤에만 next3을 쓰고 저장 실패는 next를 보존한다.</summary>
    [Fact]
    public void SavePressWritesNextOnlyAfterSuccessfulSave()
    {
        var next = new byte[144];
        int saves = 0;
        Assert.True(EditorSaveGoMain.Dispatch(new(EditorSaveGoMain.Command, 0, 1), next, () =>
        {
            saves++;
            Assert.Equal(0u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(next));
        }));
        Assert.Equal(1, saves);
        Assert.Equal(3u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(next));

        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(next, 92);
        Assert.Throws<IOException>(() => EditorSaveGoMain.Dispatch(new(EditorSaveGoMain.Command, 0, 1), next, () => throw new IOException("저장 실패")));
        Assert.Equal(92u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(next));
        Assert.Throws<InvalidOperationException>(() => EditorSaveGoMain.Dispatch(new(EditorSaveGoMain.Command, 0, 1), next, null));
        Assert.Equal(92u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(next));
    }
}
