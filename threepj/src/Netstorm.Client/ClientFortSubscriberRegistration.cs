using System.Runtime.CompilerServices;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// Config·공유 CRT·실제 시각을 Subscriber 등록 부모에 연결한다.
namespace Netstorm.Client;

/// <summary>원문 CampaignClientServices/RawCampaignNewFort의 실제 등록 서비스 조립이다.</summary>
public static class ClientFortSubscriberRegistration
{
    /// <summary>현재 ReadInt와 전체 설정식 해석기, 같은 최초 시드 DWORD/CRT를 빌린다. 조립은 아무 값도 소비하지 않는다.</summary>
    public static FortSubscriberLoadHooks Build(ConfigInterface config, UIntBox initialized, CrtRandom crt,
        Func<int> time32, Func<uint> clock, Action<int, string> log, Action<FortSubscriberLoadAssertion>? assertion = null)
    {
        ArgumentNullException.ThrowIfNull(config); ArgumentNullException.ThrowIfNull(initialized); ArgumentNullException.ThrowIfNull(crt);
        ArgumentNullException.ThrowIfNull(time32); ArgumentNullException.ThrowIfNull(clock); ArgumentNullException.ThrowIfNull(log);
        return new()
        {
            Assertion = assertion,
            ReadRegistered = (string key, ref uint current) => config.ReadInt(key, ref Unsafe.As<uint, int>(ref current)),
            Configure = expression => ScriptCommand.ApplyScriptConfig(expression, config),
            Generate = () => RawSubscriberIdGenerate.GenerateSubscriberId(initialized,
                RawSubscriberIdGenerate.BindSubscriberIdCrtRandom(crt, new() { Time32 = time32, Clock = clock, Expired = log })),
        };
    }
}
