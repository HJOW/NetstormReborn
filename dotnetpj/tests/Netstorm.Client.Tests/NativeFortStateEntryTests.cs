using System.Buffers.Binary;
using Netstorm.Core.Original;

// 같은 원문 Editor 앞단의 BYTE 물리/출처/이탈 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 HTML 배경 버퍼를 복사하지 않는 State1/2 공통 앞단 계약이다.</summary>
public sealed class NativeFortStateEntryTests
{
    /// <summary>다섯 실제 크기 상태 블록을 새로 소유하여 부분 효과를 검사한다.</summary>
    private static LocalMissionStateStorage Blocks() => new()
    {
        Old = new byte[144], Phase = new byte[144], Immediate = new byte[144],
        Current = new byte[144], Next = new byte[144],
    };

    /// <summary>배경의 이웃을 남기고 첫BYTE만 지우며 진단 전 출처 쓰기를 유지한다.</summary>
    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    public void EditorPrefixUsesSameByteBackgroundAndPreservesPartialEffects(uint current)
    {
        var state = Blocks();
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, current);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Phase.Span, 14);
        var source = new UIntBox { Value = 0x12345678 }; byte[] background = [0xe3, 0x81, 0x82, 0];
        bool left = false;
        NativeMainMenuState.PrepareNativeEditorEntryBytes(state, source, background, true, () =>
        {
            Assert.Equal(0x12345678u, source.Value); Assert.Equal(new byte[] { 0, 0x81, 0x82, 0 }, background); left = true;
        });
        Assert.True(left); Assert.Equal(current, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
        background[0] = 0xe3;
        Assert.Throws<InvalidOperationException>(() => NativeMainMenuState.PrepareNativeEditorEntryBytes(state, source, background, true, null));
        Assert.Equal(0, background[0]); Assert.Equal(0x12345678u, source.Value);
    }

    /// <summary>현재 상태 검증과 signed 출처 정규화/빈 물리 실패가 원문 위치에서 발생한다.</summary>
    [Fact]
    public void SelectedStateAndEmptyByteBufferFailInOriginalOrder()
    {
        var state = Blocks(); var source = new UIntBox { Value = 17 }; byte[] background = [7, 8];
        Assert.Throws<InvalidOperationException>(() => NativeMainMenuState.PrepareNativeEditorEntryBytes(state, source, background, false, null));
        Assert.Equal(17u, source.Value); Assert.Equal(7, background[0]);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 1);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Phase.Span, uint.MaxValue);
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMainMenuState.PrepareNativeEditorEntryBytes(state, source, Span<byte>.Empty, false, null));
        Assert.Equal(0u, source.Value); Assert.Equal(7, background[0]);
    }
}
