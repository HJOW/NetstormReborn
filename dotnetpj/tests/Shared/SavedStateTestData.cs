using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;

// 실제 공통 writer의 파일을 Core/Client 실제 읽기 검사에서 같은 명시 입력으로 공유한다.
namespace Netstorm.Tests;

/// <summary>원문 writer 형식의 실제 복구 파일과 독립적인 알려진 Player/꼬리 값을 공급한다.</summary>
public static class SavedStateTestData
{
    /// <summary>owner1·참가자2명·양수 저장시각과 서로 다른8기록을 같은 공통 writer로 직렬화한다.</summary>
    public static byte[] Build(string fort = "Restored", int saved = 400)
    {
        byte[] players = new byte[9 * 180], current = new byte[256]; Encoding.UTF8.GetBytes(fort).CopyTo(current, 0);
        // 각 기록의 이름/주소/flags/Core를 서로 구별하고 마지막 미작성 padding은 별도로 검증한다.
        for (int owner = 1; owner <= 8; owner++)
        {
            int row = owner * 180; BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(row + 0x2c, 4), (uint)(100 + owner));
            Encoding.Latin1.GetBytes("Player" + owner + '\0').CopyTo(players, row + 0x0c); Encoding.Latin1.GetBytes("Addr" + owner + '\0').CopyTo(players, row + 0x30);
            BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(row + 0x50, 4), owner <= 2 ? 0x41u : 0u);
            BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(row + 0x58, 4), (uint)(owner * 10));
            // Core의 정확10BYTE만 초기화하며 뒤2BYTE는 입력의0을 유지한다.
            for (int index = 0; index < 10; index++) players[row + 0x6c + index] = (byte)(owner + index);
        }
        using var output = new MemoryStream();
        RawSavedState.WriteSavedState(new()
        {
            MissionPost = () => false, PlayerKnown = () => true, Checking = () => false, LocalOwner = () => 1, MySubscriber = () => 101,
            Handle = () => "Previous\0"u8.ToArray(), Players = () => players, SetRestoreOwner = _ => { }, SetRestoreSubscriber = _ => { }, PreviousHandle = new byte[64],
            Tail = [() => 0x12345678, () => 0x81234567, () => 0x90abcdef], LoginEnd = () => 0,
        }, new()
        {
            CurrentFort = () => current, Diagnose = () => { }, Open = (_, _) => { }, Write = (bytes, offset) => output.Write(bytes), Close = () => { },
            WallSeconds = () => saved, LocalSp = () => 2500,
        });
        return output.ToArray();
    }
}
