using System.Text;
using Netstorm.Core.Original;

// 실제 Game의 같은 등록 서비스/시계/난수와 현재 신규 Fort 자료를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>새 Fort와 기존 Subscriber 읽기가 공유할 장기 실제 Game 장치다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>기존 장기 DWORD를 함께 빌리는 실제 난수 뷰다. 새 상태를 주입하지 않는다.</summary>
    private readonly ClientRandomGlobals _nativeRandom;
    /// <summary>진단과 후속 Session이 같은 실제 난수 owner를 조회한다. 조회로 전진/재시드하지 않는다.</summary>
    public ClientRandomGlobals NativeRandom => _nativeRandom;
    /// <summary>현재 실제 Config와 같은 ID 최초시드 DWORD/CRT·time32/CRT clock/진단을 연결한다. 생성 자체는 아무 값도 소비하지 않는다.</summary>
    public FortSubscriberLoadHooks BuildNativeFortSubscriberRegistration() => ClientFortSubscriberRegistration.Build(
        (_startup ?? throw new InvalidOperationException("Subscriber 등록의 실제 Config 없음")).Configuration,
        _nativeRandom.SubscriberIdInitialized, _nativeRandom.Crt, () => _clock.UnixSeconds, WindowsCrtClock.Read,
        WriteNativeDiagnosticLog, line => ErrorLog.RecordAssertion("Subscriber 원문 진단", @"\Ns\O\Template.cpp", (uint)line));

    /// <summary>같은 현재 Session에 신규 자료를 실행한다. 기존/신규 파일 선택과 World/checkpoint는 이 입구에서 대신 실행하지 않는다.</summary>
    public void CreateNativeEditorFortData(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(session.Game, _gameRandom) || !ReferenceEquals(session.Crt, _nativeRandom.Crt)
            || !ReferenceEquals(session.TerrainCrt, _nativeRandom.CrtState) || !ReferenceEquals(session.Kernel, _kernel))
            throw new ArgumentException("신규 Fort의 같은 실제 Game/Session/CRT 필요", nameof(session));
        var startup = _startup ?? throw new InvalidOperationException("신규 Fort의 실제 Config 없음");
        session.CreateEditorFortData(CreateNativeFortSnapshot(), _spGlobals, _stateResources.FortCoreSeed,
            BuildNativeFortSubscriberRegistration(), TranslateNativeChatText,
            (key, value) => startup.Configuration.Set(key, ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(value))), RefreshNativeWindowTitle);
    }
}
