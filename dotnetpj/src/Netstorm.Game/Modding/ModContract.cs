// 공통 모드 API v0.1.0의 이름과 한도다. shared/modding/v0/contract.json과 집중 시험으로 대조한다.
namespace Netstorm.Client.Host.Modding;

/// <summary>모드에 공개하는 이름·오류 코드·자원 한도다. 게임 내부 형식은 드러내지 않는다(cpppj <c>platform/ModContract.h</c>).</summary>
/// <remarks>2026-12-25 MOD-1-CP(2.454)에서 추가했다. 순서도 기준 구현과 같아야 한다.</remarks>
public static class ModContract
{
    /// <summary>패키지와 실행기가 정확히 맞아야 하는 API 버전이다.</summary>
    public const string ApiVersion = "0.1.0";
    /// <summary>모드가 받는 최상위 이름이다.</summary>
    public static readonly IReadOnlyList<string> RootNames = ["apiVersion", "modId", "on", "off", "getState", "getPlayers", "getSelection", "randomInt", "log", "commands"];
    /// <summary>원래 입력으로 번역하는 공개 명령 이름이다.</summary>
    public static readonly IReadOnlyList<string> CommandNames = ["click", "pressKey", "selectPriest", "nextUnit", "produceBridge", "repeatProduction", "rotatePiece"];
    /// <summary>공개 사건 종류다. 발행 순서는 시작→결과→tick→종료다.</summary>
    public static readonly IReadOnlyList<string> EventNames = ["sessionStart", "tick", "sessionEnd", "commandResult"];
    /// <summary>pressKey가 받는 문자와 방향 키 이름이다.</summary>
    public static readonly IReadOnlyList<string> KeyNames = ["p", "r", "n", "h", "q", "w", "a", "s", "z", "x", "e", "d", "c", "ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown"];
    /// <summary>JS와 호스트가 함께 쓰는 오류 코드다.</summary>
    public static readonly IReadOnlyList<string> ErrorCodes = ["invalidArgument", "unsupportedVersion", "invalidPackage", "moduleNotFound", "permissionDenied", "quotaExceeded", "noSession", "staleSession", "inputBlocked", "queueFull", "scriptError", "timeLimit", "disposed"];
    /// <summary>설치할 수 있는 모드 수의 상한이다.</summary>
    public const int MaxInstalledMods = 8;
    /// <summary>정규화 패키지의 UTF-8 바이트 상한이다.</summary>
    public const int MaxPackageBytes = 1048576;
    /// <summary>모듈 원문 하나의 UTF-8 바이트 상한이다.</summary>
    public const int MaxModuleBytes = 262144;
    /// <summary>패키지 안 모듈 수의 상한이다.</summary>
    public const int MaxModules = 32;
    /// <summary>모드 한 인스턴스의 구독 수 상한이다.</summary>
    public const int MaxHandlers = 32;
    /// <summary>한 사건이 만들 수 있는 명령 수다.</summary>
    public const int MaxCommandsPerEvent = 8;
    /// <summary>한 결과 사건에 담는 요청 결과 수다.</summary>
    public const int MaxCommandResultsPerEvent = 16;
    /// <summary>한 등록/사건의 로그 수 상한이다.</summary>
    public const int MaxLogsPerEvent = 8;
    /// <summary>로그 본문의 UTF-16 코드 단위 상한이다.</summary>
    public const int MaxLogCharacters = 1024;
    /// <summary>사건/출력 JSON의 UTF-8 바이트 상한이다.</summary>
    public const int MaxMessageBytes = 65536;
    /// <summary>등록 또는 사건 한 번의 시간 한도(밀리초)다.</summary>
    public const uint TimeLimitMilliseconds = 1000;
    /// <summary>모드별 엔진 힙 한도다.</summary>
    public const int QuickJsMemoryBytes = 16777216;
    /// <summary>모드별 JS 스택 한도다.</summary>
    public const int QuickJsStackBytes = 262144;
    /// <summary>tick의 게임 시각 간격(초)이다.</summary>
    public const uint TickGameSeconds = 1;
}
