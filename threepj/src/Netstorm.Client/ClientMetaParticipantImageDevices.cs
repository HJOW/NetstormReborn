using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Core.Original;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 현재 세션과 CS에 원본 참가자 이미지를 소유시키는 실제 장치다.
namespace Netstorm.Client;

/// <summary>참가자 이미지 생성 중 현재 Runtime을 유지하고 CS에 변환한다.</summary>
public sealed class ClientMetaParticipantImageDevices
{
    /// <summary>현재 세션과 원문 진단 소유자다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>변환 결과의 실제 CS 소유자다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>현재 게임이 사용하는 TYPE 자산이다.</summary>
    private readonly Func<TypeCatalog> _types;
    /// <summary>현재 게임이 사용하는 SHP 자산이다.</summary>
    private readonly Func<ShapeDatabase> _shapes;
    /// <summary>현재 화면의 녹색 팔레트 번호다.</summary>
    private readonly Func<uint> _green;

    /// <summary>실제 장기 소유자와 현재 자산·화면 조회자를 보관한다.</summary>
    public ClientMetaParticipantImageDevices(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge,
        Func<TypeCatalog> types, Func<ShapeDatabase> shapes, Func<uint> green)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface)); _challenge = challenge ?? throw new ArgumentNullException(nameof(challenge));
        _types = types ?? throw new ArgumentNullException(nameof(types)); _shapes = shapes ?? throw new ArgumentNullException(nameof(shapes));
        _green = green ?? throw new ArgumentNullException(nameof(green));
    }

    /// <summary>현재 Runtime을 대여한 상태에서 독립 bitmap을 만든 뒤 같은 CS의 crop shape로 변환한다.</summary>
    public void Convert(Memory<byte> target, byte[] identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        var game = _surface.Gameplay; var session = game.RequireSession();
        using IDisposable pin = game.PinCurrentRuntime(session);
        TerrainBitmapImage bitmap = session.BuildMetaParticipantImage(identity, _types(), _shapes(), _green);
        _challenge.ConvertImage(target, bitmap, true, (expression, line) => _surface.Storage.AssertDisplay(expression, @".\Image.cpp", line));
    }
}
