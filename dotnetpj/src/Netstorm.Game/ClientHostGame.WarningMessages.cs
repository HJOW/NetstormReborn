using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // 같은 장기 Client의 메시지 UI/현재 전역·실제 음향 연결 영역이다.

/// <summary>UberGump.cpp의 WarningMessages를 메뉴/미션이 공유하는 실제 트리에 설치한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>Session 교체로 다시 만들지 않는 같은20칸/실제 메시지 UI owner다.</summary>
    private HostWarningMessages? _nativeWarnings;
    /// <summary>준비된 실제 메시지 UI만 빌린다.</summary>
    public HostWarningMessages NativeWarnings => _nativeWarnings ?? throw new InvalidOperationException("실제 메시지 UI 미설치");
    /// <summary>현재 실제 메시지 보드에서 참가자의 상태를 표시하거나 제거한다.</summary>
    public void SetNativeMetaParticipantStatus(int kind, uint participant, bool enabled) =>
        ClientMetaParticipantStatus.Set(() => NativeWarnings, kind, participant, enabled);
    /// <summary>범위 밖48f480은 같은 빈 NUL 주소를 반환한다.</summary>
    private static readonly byte[] EmptyWarningPlayerName = [0];
    /// <summary>현재 Player의 이름 주소만 빌리고 첫 NUL은 생성자의 원문 위치에서 읽는다.</summary>
    private ReadOnlyMemory<byte> NativeWarningPlayerName(int owner)
    {
        if (owner is < 1 or >= 9) return EmptyWarningPlayerName;
        return _gameplay.RequireSession().PlayerRecords.AsMemory(owner * 180 + 12, 32);
    }
    /// <summary>현재 CS의 참가자 진단/active와 같은 실제 이름 주소를 조회한다.</summary>
    /// <remarks>원본 표시 진단이 복귀하면 같은 참가자 조회를 계속한다. 정지 안내의 참가자 0도 이 경로를 거친다.</remarks>
    private ReadOnlyMemory<byte> NativeWarningChallengeName(int owner) => _challenge.ParticipantNameBytes(owner,
        (expression, line) => _surfaceGlobals.Storage.AssertDisplay(expression, @"\Ns\O\Ch.cpp", line));
    /// <summary>현재 언어 번역을 기존 표시 BYTE 인코딩으로 전달한다.</summary>
    private string TranslateNativeWarning(string value)
    {
        var startup = _startup ?? throw new InvalidOperationException("메시지 실제 번역 자료 없음");
        string language = startup.Configuration.Configuration.Get("currentLanguage") ?? "english";
        byte[]? raw = startup.Files.TryReadAllBytes("d/xlat." + language);
        string translated = raw is null ? value : Netstorm.Assets.XlatTable.FromFileBytes(raw).Translate(value);
        return Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(translated));
    }
    /// <summary>같은 공통 Text와 현재 전역/실제 소리만 빌리고 노드를 미리 생성하지 않는다.</summary>
    private void InitializeNativeWarningMessages()
    {
        if (_nativeWarnings is not null) throw new InvalidOperationException("실제 메시지 UI 중복 설치");
        var menu = _mainMenu ?? throw new InvalidOperationException("메시지 실제 메뉴 트리 없음");
        var text = _htmlText ?? throw new InvalidOperationException("메시지 실제 공통 Text 없음");
        _nativeWarnings = new(menu.Tree, text, () => _clock.NowSeconds,
            () => (_missionAudio ?? throw new InvalidOperationException("메시지 실제 장기 음향 없음")).PlayGlobal("newWarnMessage.wav"),
            new() { Challenge = () => _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0,
                Battle = () => _surfaceGlobals.Storage.OwnerMode.Battle,
                PlayerName = owner => { _ = NativeWarningPlayerName(owner); }, ChallengePlayerName = owner => { _ = NativeWarningChallengeName(owner); },
                PlayerText = NativeWarningPlayerName, ChallengePlayerText = NativeWarningChallengeName,
                Translate = TranslateNativeWarning, GameTimeSeconds = () => _gameplay.ReadGameTimeSeconds(WindowsCrtClock.Read) },
            () => _gameplay.World.MissionPost, () => _menuDirty = true);
    }
}
