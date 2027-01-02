using Netstorm.Client.Player;

// Native 펜스가 같은 실제 Player 동맹과 기존 장기 생성/수명/정기를 빌리게 한다.
namespace Netstorm.Client;

/// <summary>ClientMain.cpp/RawSurfaceFence.cpp의 최초 장치를 Host 생성 전에 준비한다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>실제 현재 동맹은 소비 위치에서만 읽고 게임값·프레임·프로세스를 초기화하지 않는다.</summary>
    private void BindNativeFenceDevices()
    {
        var records = new WeakReference<ClientPlayerRecords>(Gameplay.PlayerRecords);
        Storage.BindFenceAlliances((row, column) =>
        {
            if (!records.TryGetTarget(out var current)) throw new InvalidOperationException("장기 펜스의 실제 Player 반납 뒤 동맹 선택");
            if (row >= 9 || column >= 9) throw new ArgumentOutOfRangeException(nameof(row), "장기 펜스의 현재 동맹 행/열 범위");
            return current.Alliances[row * 9 + column];
        });
        // 아크 스파이어도 같은 실제 Player 고정 동맹 표를 빌린다. (2026-12-17 2.222)
        Storage.BindArcSpireAlliances(Gameplay.PlayerRecords.Alliances);
        Storage.BindFenceRebuildActualCreations();
        Storage.BindFenceLifetimeActuals();
        Storage.BindFenceRegularDevices(new() { Damageable = Storage.ResourceDamageableRegular });
    }
}
