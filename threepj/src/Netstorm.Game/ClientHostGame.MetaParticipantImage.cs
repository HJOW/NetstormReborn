using Netstorm.Assets;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 메타 참가자 이미지가 실제 Game 자산과 현재 화면을 조회한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Game의 참가자 이미지 변환 진입점이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>동일 게임 자산의 최초 TYPE 기록이다.</summary>
    private TypeCatalog? _nativeMetaImageTypes;
    /// <summary>동일 게임 자산의 SHP 해독기다.</summary>
    private ShapeDatabase? _nativeMetaImageShapes;

    /// <summary>현재 세션의 참가자 섬을 같은 CS가 소유하는 그림으로 변환한다.</summary>
    private void ConvertNativeMetaParticipantImage(Memory<byte> target, byte[] identity)
    {
        var devices = new ClientMetaParticipantImageDevices(_surfaceGlobals, _challenge,
            () => _nativeMetaImageTypes ??= new TypeCatalog((_startup ?? throw new InvalidOperationException("참가자 이미지의 실제 시작 자산 미설치")).Files),
            () => _nativeMetaImageShapes ??= new ShapeDatabase(AssetTables.ShapeImage),
            () => _driver.Screen.Colors().Basic[2]);
        devices.Convert(target, identity);
    }
}
