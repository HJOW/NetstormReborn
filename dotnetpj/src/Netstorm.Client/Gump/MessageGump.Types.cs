namespace Netstorm.Client.Gump; // 같은 TextGump의 원문 메시지 검색/기한 필드와 외부 경계 영역이다.

/// <summary>원문+a0의 같은 StyleText를 상속하고 메시지 필드만 더하는 실제 파생 노드다.</summary>
public class MessageGumpNode : TextGumpNode
{
    /// <summary>원문+a4의 현재 메시지 종류다.</summary>
    public int Kind { get; set; }
    /// <summary>원문+a8의 현재 플레이어 검색 키다.</summary>
    public int Player { get; set; }
    /// <summary>원문+ac는 이 생성자가 쓰지 않는 DWORD다.</summary>
    public uint Reserved { get; set; }
    /// <summary>원문+b0의 double 벽시각 기한이며0은 영구다.</summary>
    public double Deadline { get; set; }
    /// <summary>원문+b8의 현재 메시지 매개변수다.</summary>
    public int Parameter { get; set; }
    /// <summary>원문+bc는 이 생성자가 쓰지 않는 DWORD다.</summary>
    public uint Trailing { get; set; }
}

/// <summary>실제 TextGump·현재 이름 주소·번역·스타일/측정을 빌리는 원문 장치다.</summary>
public sealed record MessageGumpHooks
{
    /// <summary>공통 기본/파생과 같은 안정된 실제 노드를 조회한다.</summary>
    public Func<uint, MessageGumpNode?>? Node { get; init; }
    /// <summary>같은 TextGump.Construct(token,0,0,0,0)이다.</summary>
    public Action<uint>? ConstructText { get; init; }
    /// <summary>이름 선택 위치에서 읽는 현재00594fc8이다.</summary>
    public Func<uint>? Challenge { get; init; }
    /// <summary>이름 내용을 쓰지 않는 종류도 실행하는 실제48f480 조회다.</summary>
    public Action<int>? PlayerName { get; init; }
    /// <summary>현재 메타 모드에서만 요구하는 실제42bbb0 이름 조회다.</summary>
    public Action<int>? ChallengePlayerName { get; init; }
    /// <summary>번역/두 번째 이름 조회 뒤까지 보관하는 실제 Player 이름 주소다.</summary>
    public Func<int, ReadOnlyMemory<byte>>? PlayerText { get; init; }
    /// <summary>현재 참가자 기록의 실제 이름 주소이며 미리 복제하지 않는다.</summary>
    public Func<int, ReadOnlyMemory<byte>>? ChallengePlayerText { get; init; }
    /// <summary>같은 현재 언어의 BYTE 문자열 번역이다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>같은 기본 문맥/StyleText 소유 체인을 작성한다.</summary>
    public Action<uint, string>? Style { get; init; }
    /// <summary>원문 CRT stamp/origin에서 계산한 signed 정수 초다.</summary>
    public Func<int>? GameTimeSeconds { get; init; }
    /// <summary>게임 FrameTime과 구별하는 실제 double 벽시각이다.</summary>
    public Func<double>? WallSeconds { get; init; }
    /// <summary>같은 SoundList의 newWarnMessage.wav 재생이다.</summary>
    public Action? WarningSound { get; init; }
    /// <summary>같은 노드를 기존 공통 Idle 표에 등록한다.</summary>
    public Action<uint, bool>? Idle { get; init; }
    /// <summary>같은 TextGump.Fit(token,0,0)의 측정이다.</summary>
    public Action<uint, int, int>? Fit { get; init; }
    /// <summary>종류3의 두 번째 메타 검사 뒤에만 읽는 현재 일반 전투 모드다.</summary>
    public Func<bool>? Battle { get; init; }
}
