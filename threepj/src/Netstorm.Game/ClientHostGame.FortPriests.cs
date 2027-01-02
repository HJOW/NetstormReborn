using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 현재 Game의 번역/원문 서식을 같은 Fort 사제 후반에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>원문 Fort 사제 준비와 global.priests 표시 문자열의 실제 Game 입구다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 준비 Session의 실제 사제 본체를 실행하며 Editor/post를 빈 성공으로 대신하지 않는다.</summary>
    public void PrepareNativeExistingFortPriests(HostSession session)
    {
        RequireNativeEditorFileSession(session);
        session.PrepareExistingFortPriests(_surfaceGlobals, count =>
        {
            var startup = _startup ?? throw new InvalidOperationException("Fort 사제 수 실제 Config 없음");
            string pattern = TranslateNativeChatText("%d Priest%s");
            string text = PlayerMenuText.Format(pattern, [unchecked((int)count), count == 1 ? "" : "s"]);
            startup.Configuration.Set("global.priests", ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(text)));
        }, RefreshNativeProduction, (level, text) => WriteNativeDiagnosticLog(unchecked((int)level), text));
    }
}
