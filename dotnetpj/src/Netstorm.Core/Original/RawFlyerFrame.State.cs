// 공통 비행 Frame이 각 원문 소비 위치에서 읽는 장기 전역과 실제 외부 호출이다.
namespace Netstorm.Core.Original;

/// <summary>RawFlyerFrame.h의 현재 전역 참조이며 Session 준비로 값을 초기화하지 않는다.</summary>
public sealed class FlyerFrameGlobals
{
    /// <summary>현재 서버 권한이다.</summary>
    public required Func<bool> Server { get; init; }
    /// <summary>현재 삭제 권한이며 서버와 구별한다.</summary>
    public required Func<bool> Boss { get; init; }
    /// <summary>현재 진단 DWORD의 비영 뷰다.</summary>
    public RawCheckingFlag Checking { get; init; } = new();
    /// <summary>현재 단일 게임 시각이다.</summary>
    public required Func<double> Now { get; init; }
    /// <summary>현재 게임 프레임 번호다.</summary>
    public required Func<uint> Frame { get; init; }
    /// <summary>현재 훨리기그 TYPE73의 같은 주소다.</summary>
    public required UIntBox SunType { get; init; }
    /// <summary>현재 더스트 데빌 TYPE138의 같은 주소다.</summary>
    public required UIntBox WindType { get; init; }
    /// <summary>현재 맨 오 워 TYPE144의 같은 주소다.</summary>
    public required UIntBox RainType { get; init; }
    /// <summary>현재 훨리베이스 프로세스32의 같은 주소다.</summary>
    public required UIntBox SunAviaryProcess { get; init; }
    /// <summary>현재 소리 프로세스47의 실제 장부와 같은 주소다.</summary>
    public required UIntBox SoundProcess { get; init; }
    /// <summary>전역 참조를 유지하고 checking 뷰만 값 구조체처럼 복사한다.</summary>
    internal FlyerFrameGlobals Copy() => new() { Server = Server, Boss = Boss, Checking = new(Checking), Now = Now, Frame = Frame, SunType = SunType, WindType = WindType, RainType = RainType, SunAviaryProcess = SunAviaryProcess, SoundProcess = SoundProcess };
}

/// <summary>같은 TYPE 번호의 원문44 사거리와70 발사 소리다.</summary>
public readonly record struct FlyerFrameType(
    // 칸 단위의 실제 float 사거리다.
    float Range,
    // 실제 firingSound 이름표 토큰이다.
    uint Sound);

/// <summary>RawFlyerFrame.cpp가 선택한 위치에서만 요구하는 큰 하위·가상 호출이다.</summary>
public sealed class FlyerFrameHooks
{
    /// <summary>원문 Flyer.cpp의 진단 줄 번호다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>현재 Baseprocess의 실제 강건성 검사다.</summary>
    public Func<FlyerProcessFields, bool>? Robust { get; set; }
    /// <summary>004ac140의 현재 SID와 live 진단이다.</summary>
    public Func<ushort, bool, bool>? SidRobust { get; set; }
    /// <summary>현재 부모의 가상10 삭제다.</summary>
    public Action<ushort, uint>? Destroy { get; set; }
    /// <summary>현재 outer14의 실제 비행 종료다.</summary>
    public Action<FlyerProcessFields>? Finish { get; set; }
    /// <summary>다른 비행 종류의 outer8 프레임 선택이다.</summary>
    public Func<FlyerProcessFields, int>? OtherFrame { get; set; }
    /// <summary>현재 부모의cc 또는 홈d0 위치 보정이다.</summary>
    public Func<ushort, bool, (float X, float Y)>? Offset { get; set; }
    /// <summary>현재 표적·부모의 실제 포위 위치다.</summary>
    public Func<ushort, ushort, (float X, float Y)>? Scatter { get; set; }
    /// <summary>현재 부모의 실제004d5000 시각 갱신이다.</summary>
    public Action<ushort>? RefreshTime { get; set; }
    /// <summary>현재 부모·표적의 실제004d4f00 피격이다.</summary>
    public Action<ushort, ushort>? Hit { get; set; }
    /// <summary>현재 부모의 첫 소리 프로세스 제거다.</summary>
    public Action<ushort, uint>? RemoveSound { get; set; }
    /// <summary>현재 가상48 공간 해제다.</summary>
    public Action<ushort, uint>? Unpop { get; set; }
    /// <summary>현재 가상90 위치 등록이다.</summary>
    public Action<ushort, float, float, uint>? Pop { get; set; }
    /// <summary>현재 가상4c 재등록이다.</summary>
    public Action<ushort, uint>? Repop { get; set; }
    /// <summary>정수 칸 변경 뒤의 가상d4다.</summary>
    public Action<ushort>? MovedCell { get; set; }
    /// <summary>같은 현재 종속 체인의 진단이다.</summary>
    public Func<ushort, bool>? CheckForms { get; set; }
    /// <summary>현재 발사 문맥의 실제 표적 자격이다.</summary>
    public Func<ushort, ushort, bool>? MayTarget { get; set; }
    /// <summary>표적에 이미 가까운 플라이어 수다.</summary>
    public Func<ushort, ushort, int>? CloserCount { get; set; }
    /// <summary>현재 표적당 자리1/3이다.</summary>
    public Func<ushort, int>? Capacity { get; set; }
    /// <summary>실제 outer10의 표적 검색이다.</summary>
    public Action<FlyerProcessFields>? FindTarget { get; set; }
    /// <summary>비행 유닛의 사거리 배율이다. null이면 종류별 값 그대로다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    public Func<int, double>? Scale { get; set; }
    /// <summary>현재 표적에 같은 Form 의존을 추가한다.</summary>
    public Action<ushort, ushort>? AddDepend { get; set; }
    /// <summary>현재 Form에서 표적 의존을 제거한다.</summary>
    public Action<ushort, ushort>? RemoveDepend { get; set; }
    /// <summary>같은 Host의 실제 Form 갱신이다.</summary>
    public Action<FlyerProcessFields>? RefreshForm { get; set; }
    /// <summary>현재 outerc의 실제 귀환 지연이다.</summary>
    public Func<FlyerProcessFields, double>? ReturnDelay { get; set; }
    /// <summary>실제 비행 명령2/3이다.</summary>
    public Action<ushort, uint>? Command { get; set; }
    /// <summary>홈의 첫 현재32 프로세스가 가진 같은 이미지다.</summary>
    public Func<ushort, uint, SunAviaryProcessFields>? SunProcess { get; set; }
    /// <summary>같은 훨리베이스의 실제 Form 갱신이다.</summary>
    public Action<SunAviaryProcessFields>? RefreshSun { get; set; }
    /// <summary>살아 있는 홈의 가상34 통지다.</summary>
    public Action<ushort, uint, uint>? HomeNotice { get; set; }
    /// <summary>현재 프레임 글자의 실제 개수다.</summary>
    public Func<ushort, int>? RunCount { get; set; }
    /// <summary>맨 오 워의 실제 무기 생성이다.</summary>
    public Action<ushort, ushort, uint>? Launch { get; set; }
    /// <summary>실제004a9c30의 한 번 재생이다.</summary>
    public Action<float, float, uint>? Sound { get; set; }
    /// <summary>정확한 훨리기그 전용표의 초기화다.</summary>
    public Action<FlyerProcessFields>? SunInitialize { get; set; }
    /// <summary>정확한 훨리기그 전용표의 통지다.</summary>
    public Action<FlyerProcessFields, uint, uint, uint>? SunNotify { get; set; }
    /// <summary>원문 함수 슬롯을 값 복사하며 실제 효과는 실행하지 않는다.</summary>
    internal FlyerFrameHooks Copy() => (FlyerFrameHooks)MemberwiseClone();
}
