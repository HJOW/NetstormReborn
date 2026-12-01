using Netstorm.Core.Original;
using Netstorm.Net;

// 26개 고정 수신의 실제 표와 Session 대여 복원을 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>고정 본문·metadata와 관찰기 세 종류의 등록 검사다.</summary>
public sealed class NativeGameplayPacketBundleTests
{
    /// <summary>소켓 없이 같은 실제 고정 분배기를 생성한다.</summary>
    private static RawPacketDispatch Dispatch() => new(OriginalEdition.Patch1078, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
    /// <summary>공유 장부와 표면의 같은 현재 GameAux를 생성한다.</summary>
    private static (ClientGameplayGlobals Game, RawSurfaceStorage Storage) Scene() { var game = new ClientGameplayGlobals(); var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, game.Authority, game.GameAux); storage.BindTransmissionDevices(new() { Broadcast = _ => { }, Connected = _ => false, Send = (_, _) => { } }); return (game, storage); }

    /// <summary>고정 26행의 코드·길이·관찰기와 무관한 기존 32h를 보존한다.</summary>
    [Fact]
    public void AllOriginalGameplayRowsUseFixedEntriesAndMetadata()
    {
        var (game, storage) = Scene(); var dispatch = Dispatch(); dispatch.RegisterCanonicalDirect(0x32, 0x12345678, (_, _, _) => { });
        Assert.Throws<ArgumentException>(() => NativeGameplayPacketReceivers.Install(dispatch, game, new RawSurfaceStorage(OriginalEdition.Patch1078, game.Authority, game.GameAux)));
        NativeGameplayPacketReceivers.Install(dispatch, game, storage);
        (uint Type, uint Entry, ushort Length, int Observer)[] expected =
        [
            (0x2c,0x433c30,35,1),(0x2d,0x4327b0,18,1),(0x2e,0x433170,8,1),(0x30,0x489ee0,0xffff,2),
            (0x31,0x44dba0,0xffff,2),(0x33,0x4a71c0,18,1),(0x34,0x4333f0,12,1),(0x35,0x46e940,20,1),
            (0x38,0x45e410,0xffff,0),(0x39,0x45e2b0,0xffff,0),(0x3a,0x46a0c0,0xffff,0),(0x3b,0x466d30,0xffff,0),
            (0x3c,0x466b60,0xffff,0),(0x4a,0x432710,7,1),(0x4b,0x4326e0,6,1),(0x53,0x4436b0,6,1),
            (0x5b,0x4266c0,6,1),(0x62,0x433120,0xffff,2),(0x65,0x432850,13,1),(0x6a,0x44a280,0xffff,0),
            (0x70,0x4cf980,0xffff,2),(0x73,0x45e5d0,0xffff,0),(0x74,0x45e4f0,0xffff,0),(0x7a,0x434080,0xffff,2),
            (0x7e,0x497030,28,1),(0x86,0x426490,20,1),
        ];
        // 각 행의 불변 코드와 송신 관찰기 종류를 따로 검사한다.
        foreach (var (type, entry, length, observer) in expected)
        {
            PacketRegistration row = dispatch.Registration(type); Assert.Equal(entry, dispatch.SnapshotReceiver(type)!.NativeEntry);
            Assert.Equal(1, row.Version); Assert.Equal(0, row.Mismatch); Assert.Equal(length, row.Length);
            Assert.Equal(observer == 1, row.Observer is not null); Assert.Equal(observer == 2, row.PacketObserver is not null);
        }
        Assert.Equal(0x12345678u, dispatch.SnapshotReceiver(0x32)!.NativeEntry);
        Assert.Throws<InvalidOperationException>(() => dispatch.SnapshotReceiver(0x2c)!.Invoke(1, null, new byte[35]));
    }

    /// <summary>현재 metadata를 확인하고 Session 대여 반납 시 이전 표를 복원한다.</summary>
    [Fact]
    public void BindRejectsCorruptMetadataAndRestoresLease()
    {
        var (game, storage) = Scene(); var dispatch = Dispatch(); NativeGameplayPacketReceivers.Install(dispatch, game, storage);
        var original = dispatch.SnapshotReceiver(0x2c);
        using (var lease = dispatch.Registrations.BindSession(game))
        {
            NativeGameplayPacketReceivers.Bind(dispatch, 0x2c); Assert.Same(original, dispatch.SnapshotReceiver(0x2c));
            dispatch.RequireLength(0x2c, 34); Assert.Throws<InvalidOperationException>(() => NativeGameplayPacketReceivers.Bind(dispatch, 0x2c));
            lease.Detach(); Assert.Equal(35, dispatch.Registration(0x2c).Length); Assert.Same(original, dispatch.SnapshotReceiver(0x2c));
        }
        Assert.Throws<ArgumentException>(() => NativeGameplayPacketReceivers.Bind(dispatch, 0x32));
    }
}
