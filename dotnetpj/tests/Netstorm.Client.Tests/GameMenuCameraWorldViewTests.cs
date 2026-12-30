using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 메뉴 즉시 카메라의 실제 월드 뷰 전파를 검사한다.

/// <summary>고향 보기로 움직인 같은 카메라가 실제 표면에 게시되는지 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class GameMenuCameraWorldViewTests
{
    /// <summary>실제 제품 세션에서 카메라 이동과 표시 뷰가 같은 현재 좌표를 갖는다.</summary>
    [Fact]
    public void HomeCommandPublishesCurrentSurfaceView()
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession session = prepared.Battle;
            var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            int type = Enumerable.Range(0, Math.Min(256, surface.Storage.Types.Count)).First(i => (surface.Storage.Types[i].Flags2 & 0x30000) == 0);
            // 카메라 홈 명령 시험에서 객체를 직접 써넣는 SID 번호다.
            const int sid = 1; Span<byte> raw = session.Pool.PhysicalMemory.Span.Slice(sid * RawSidPool.Stride, RawSidPool.Stride);
            raw[10] = (byte)type; raw[11] = 0; BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 120f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 110f);
            session.MissionPlayer.PlayerKnown = 1; session.MissionPlayer.BattleOwner = 1;
            BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(180 + 0x7c, 4), sid);
            int beforeX = session.Gameplay.Camera.RendererView.Pixels[0], beforeY = session.Gameplay.Camera.RendererView.Pixels[1];
            Assert.True(prepared.Game.DispatchNativeGameMenuView(new InputEvent(0x020000ae, 0, 0)));
            var view = surface.Storage.CurrentDisplayView(); var camera = session.Gameplay.Camera.RendererView;
            Assert.True(beforeX != camera.Pixels[0] || beforeY != camera.Pixels[1]);
            Assert.Equal(camera.Pixels[0], view.CameraX); Assert.Equal(camera.Pixels[1], view.CameraY);
        }
    }
}
