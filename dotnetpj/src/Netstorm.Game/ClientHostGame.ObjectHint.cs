using System.Buffers.Binary;
using Netstorm.Client.Display;

// 같은 장기 객체·카메라와 UI 트리를 객체 안내에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 객체에 붙이는 원문 4초 안내의 실제 Game 소유자다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>공통 문자·Form보다 먼저 반납하는 객체 안내 소유자다.</summary>
    private HostObjectHintGump? _nativeObjectHints;

    /// <summary>이미 설치한 같은 안내 소유자를 조회한다.</summary>
    public HostObjectHintGump NativeObjectHints => _nativeObjectHints ?? throw new InvalidOperationException("객체 안내의 실제 UI owner 미설치");

    /// <summary>실제 문자 트리와 객체 Form이 준비된 뒤 벽시계·참조를 연결한다.</summary>
    private void InitializeNativeObjectHints()
    {
        if (_nativeObjectHints is not null) throw new InvalidOperationException("객체 안내의 실제 UI owner 중복 설치");
        var text = _htmlText ?? throw new InvalidOperationException("객체 안내의 실제 문자 owner 미설치");
        var menus = _htmlMenus ?? throw new InvalidOperationException("객체 안내의 실제 메뉴 owner 미설치");
        _nativeObjectHints = new(text, _surfaceGlobals.WallSeconds, menus.Widgets.Reference, () => _menuDirty = true);
    }

    /// <summary>실제 장기 객체 좌표와 현재 카메라를 투영하여 같은 UI에 안내를 생성한다.</summary>
    /// <param name="objectId">현재 풀의 객체 번호다. 0도 원문처럼 읽는다.</param>
    /// <param name="translated">이미 번역된 표시 문구다.</param>
    private void ShowNativeObjectNote(uint objectId, string translated)
    {
        var pool = _surfaceGlobals.Storage.Pool;
        if (objectId > ushort.MaxValue || objectId >= pool.Capacity) throw new ArgumentOutOfRangeException(nameof(objectId), "객체 안내의 실제 SID 물리 범위");
        ReadOnlySpan<byte> raw = pool.Slot((int)objectId);
        float x = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[0x0e..]));
        float y = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[0x12..]));
        var point = RawCameraView.Project(_gameplay.Camera.Snapshot, x, y);
        _ = NativeObjectHints.Show(objectId, point, translated);
    }
}
