using Netstorm.Core.Original;
using System.Text;

// 준비된 Native Session도 같은 실제 객체/프로세스 수신 본체를 보유하게 한다.
namespace Netstorm.Client.Host;

/// <summary>현재 이름·입력·화면·재정·음향과 실제 Gun/비행 생산 장치를 준비 factory에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>파일/패킷 수신이나 월드 적재 없이 같은 Session의 실제 수신 장치를 조립한다.</summary>
    private void BindPreparedNativeObjectPackets(HostSession session)
    {
        var startup = _startup ?? throw new InvalidOperationException("Native 객체 장치의 실제 시작 자료 없음");
        var audio = _missionAudio ?? throw new InvalidOperationException("Native 객체 장치의 실제 음향 없음");
        var names = new RawSquidName(session.Pool, _surfaceGlobals.Storage.Types, new()
        {
            Language = () => ClientSurfaceGlobals.RootLanguageNumber(startup.Configuration.Configuration.Get("currentLanguage") ?? "english"),
            Translate = bytes => Encoding.Latin1.GetBytes(TranslateNativeChatText(ExtendedText.DecodeDisplayText(bytes.Span))),
            Substitute = bytes => ExtendedText.EncodeDisplayText(startup.Configuration.SubstituteLocal(ExtendedText.DecodeDisplayText(bytes.Span))),
            // 신전·워크샾처럼 레벨이 붙는 이름은 현재 가상 레벨을 읽는다. 2026-12-19 2.310: 없어서 AI 사제 이동의 이름 기록에서 종료했다.
            Level = sid => new NativeFortSaveVirtual(_surfaceGlobals).Level(unchecked((uint)sid)),
        });
        session.BindSquidPacketDevices(_surfaceGlobals.Storage, names, new()
        {
            Tell = bytes => ShowNativeConstructionTell(System.Text.Encoding.Latin1.GetString(bytes.Span)),
            Log = WriteNativeDiagnosticLog,
            Command = (code, first, second) => _driver.Input.PushCommand(code, unchecked((int)first), unchecked((int)second)),
            ScreenSize = () => ClientSurfaceGlobals.RootScreenSize(_driver.Screen),
            ConstructionMoney = (player, notice) => ClientConstructionPacketSender.SendMoney(_gameplay, _surfaceGlobals, _connections, player, notice),
            ConstructionFinancial = NativeConstructionFinancial(), VirtualDestroy = session.DestroyWorldObject,
            PlayAtFile = (x, y, name, flags) => audio.PlayEffectAt(x, y, name, flags),
        });
    }
}
