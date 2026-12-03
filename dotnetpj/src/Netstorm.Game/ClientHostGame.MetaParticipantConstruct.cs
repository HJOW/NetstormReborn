using Netstorm.Core.Original;

// 현재 Game의 참가자 생성에 같은 장기 전역과 UI를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>0x20 참가자 생성의 실제 Game 진입점이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 참가자 기록에 원본 순서로 실제 표시·이미지·상태를 생성한다.</summary>
    public void ConstructNativeMetaParticipant(Memory<byte> record, ReadOnlyMemory<byte> packet)
    {
        // 선택된 시점의 같은 설정을 빌리며 임시 길드 조회자를 만든다.
        ClientMetaParticipantGuild Guild() => new((_startup ?? throw new InvalidOperationException("참가자 생성의 실제 설정 미설치")).Configuration);
        var hooks = new ClientMetaParticipantConstructHooks
        {
            GameAux = _gameplay.GameAux, Subscriber = _subscriberGlobals.MySubscriber,
            GuildChanged = subscriber => Guild().Changed(subscriber), Guild = (subscriber, destination) => Guild().Read(subscriber, destination),
            RefreshCore = () => ClientMetaParticipantAdd.RefreshCore(_challenge, _gameplay.Player.BattleOwner, _gameplay.World.MissionPost, _gameplay.Player.PlayerKnown, _gameplay.CoreData),
            Status = SetNativeMetaParticipantStatus, Image = ConvertNativeMetaParticipantImage, ParticipantType = () => _challenge.ParticipantType,
            Name = new()
            {
                Translate = TranslateNativeChatText,
                Weight = core => ClientMetaCoreWeight.Weight(core.Span, () => _surfaceGlobals.Storage.Types.Count, index => (_surfaceGlobals.Storage.Types[index].TechBitIndex, _surfaceGlobals.Storage.Types[index].Level)),
            },
            Enter = EnterNativeMetaParticipant, Intro = StartNativeMetaIntroCamera,
            NoIntro = () => (_startup ?? throw new InvalidOperationException("참가자 생성의 실제 설정 미설치")).Configuration.GetInt("noShowChalIntro") != 0,
            Tell = section => (_menuInput ?? throw new InvalidOperationException("참가자 생성의 현재 Tell UI 미설치")).ShowTell(section),
            Monitor = MonitorNativeMetaParticipantName,
        };
        new ClientMetaParticipantConstructDevices(_surfaceGlobals, NativeParticipantDevices(), NativeMetaSceneLabels(),
            () => (_mainMenu ?? throw new InvalidOperationException("참가자 생성의 현재 Gump 장치 미설치")).Tree).Bind(hooks);
        ClientMetaParticipantConstruct.Construct(record, packet, hooks);
    }
}
