using System.Buffers.Binary;

// 원본427070 요청·42aa50 메뉴·444bc0 서버 수신의 현재 재조회 순서를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>요청/수신이 효과 뒤 다시 읽는 같은 Cast/Drop 전역이다.</summary>
public sealed class CarrierDropState
{
    /// <summary>현재 요청 헤더이며 선언 길이를 그대로 쓴다.</summary>
    public FormPacketHeader Request { get; set; } = new(0x50, 1, 9);
    /// <summary>현재 주문 활성화 헤더다.</summary>
    public FormPacketHeader Activation { get; set; } = new(0x5c, 1, 6);
    /// <summary>현재 전체DWORD 로컬 소유자다.</summary>
    public uint LocalOwner { get; set; } = 1;
    /// <summary>현재 서버 권한DWORD다.</summary>
    public uint Server { get; set; } = 1;
    /// <summary>현재 강한 진단DWORD의 장기 뷰다.</summary>
    public RawCheckingFlag Checking { get => _checking; set => _checking = new(value); }
    /// <summary>원문 진단뷰를 값 복사하고 같은 장기 DWORD 소유자를 빌린다.</summary>
    private RawCheckingFlag _checking = new();
    /// <summary>원문 signed 비교에 쓰는 현재 TYPE 개수DWORD다.</summary>
    public uint NumTypes { get; set; } = 188;
    /// <summary>실제 내용물 Form 타입의 현재DWORD다.</summary>
    public uint ContentType { get; set; } = 6;
    /// <summary>요청 접두가 통지하는 현재 프로세스 타입이다.</summary>
    public uint NotifyProcessType { get; set; } = 51;
    /// <summary>수신 뒤 실제 입력 큐에 넣는 명령이다.</summary>
    public uint QueueCommand { get; set; } = 0x030000b2;
    /// <summary>실제 선택 메뉴 명령의 현재DWORD다.</summary>
    public uint SelectCommand { get; set; } = 0x03000073;
    /// <summary>실제 시전 메뉴 명령의 현재DWORD다.</summary>
    public uint CastCommand { get; set; } = 0x0300011a;
    /// <summary>실제 내려놓기 메뉴 명령의 현재DWORD다.</summary>
    public uint DropCommand { get; set; } = 0x03000076;
    /// <summary>실제 집기 메뉴 명령의 현재DWORD다.</summary>
    public uint PickupCommand { get; set; } = 0x03000075;
    /// <summary>40e800이 엄격한 양쪽 경계로 비교하는 현재 지도 한계다.</summary>
    public int MapLimit { get; set; } = 256;
}

/// <summary>계산과 구별하며 선택된 위치에서만 요구하는 실제 외부 효과다.</summary>
public sealed class CarrierDropHooks
{
    /// <summary>현재 지면 정지·마비 상태를 확인한다.</summary>
    public Func<int, bool>? Immobile { get; set; }
    /// <summary>현재 TYPE별 복호화 비용 단위를 읽는다.</summary>
    public Func<uint, int>? Cost { get; set; }
    /// <summary>현재 로컬 비용을 승인한다.</summary>
    public Func<float, bool>? Afford { get; set; }
    /// <summary>현재 소유자의 실제 SP를 증감한다.</summary>
    public Action<uint, float>? Subtract { get; set; }
    /// <summary>현재 세계 좌표를 실제 카메라로 투영한다.</summary>
    public Func<(float X, float Y), (int X, int Y)>? Project { get; set; }
    /// <summary>비용·화면 위치·마지막0의 실제 팝업을 연다.</summary>
    public Action<int, (int X, int Y), uint>? Popup { get; set; }
    /// <summary>실제493 공유 정기를 지정 지연으로 예약한다.</summary>
    public Action<int, float>? Regular { get; set; }
    /// <summary>next를 보존하며 현재 실제 부착 프로세스를 순서대로 방문한다.</summary>
    public Action<int, Action<int>>? Attached { get; set; }
    /// <summary>현재 프로세스의 실제 가상+1c를 통지한다.</summary>
    public Action<int, uint, uint, uint>? Notify { get; set; }
    /// <summary>실제 선택/해제·강제/활성화 인수를 전달한다.</summary>
    public Action<uint, uint, uint>? Select { get; set; }
    /// <summary>실제 서버 요청의9BYTE를 전송한다.</summary>
    public Action<int, ReadOnlyMemory<byte>>? Send { get; set; }
    /// <summary>실제 집기 요청을 수행한다.</summary>
    public Action<int>? Pickup { get; set; }
    /// <summary>다른 메뉴 명령을 실제 공통 부모에 전달한다.</summary>
    public Func<int, uint, int, uint>? BaseMenu { get; set; }
    /// <summary>서버/TYPE 범위의 원문 진단이며 정상 복귀가 가능하다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>현재 종류의 실제 내려놓기/시전 좌표를 계산한다.</summary>
    public Func<int, uint, (float X, float Y)>? DropPoint { get; set; }
    /// <summary>현재 명령/종류/0을 실제 입력 큐에 넣는다.</summary>
    public Action<uint, uint, uint>? Queue { get; set; }
    /// <summary>다른 소유자의 시전 요청 거부를 통지한다.</summary>
    public Action<uint, uint>? BadOwner { get; set; }
    /// <summary>현재 소유자의 SP를 다시 읽는다.</summary>
    public Func<uint, float>? Money { get; set; }
    /// <summary>부족 비용을 통지한 뒤 원문 생성 분기는 계속한다.</summary>
    public Action<uint, uint, (float X, float Y), uint, uint>? Refund { get; set; }
    /// <summary>현재 부모 종류의 실제 이동 프로세스 타입이다.</summary>
    public Func<uint, uint>? Movement { get; set; }
    /// <summary>부모·타입·0·1의 실제 이동 Form 제거다.</summary>
    public Action<int, uint, uint, uint>? RemoveMovement { get; set; }
    /// <summary>기존 API명의 detach이며 실제 부모+48 Unpop이다.</summary>
    public Action<int, uint>? Detach { get; set; }
    /// <summary>기존 API명의 unpop이며 실제 부모+4c 원좌표 Repop이다.</summary>
    public Action<int, uint>? Unpop { get; set; }
    /// <summary>실제 내용물+10의 flags0 삭제다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>실제4af530의 종류/flags0 생성이다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>생성된 주문의 현재 가상+74 소유자 지정이다.</summary>
    public Action<int, uint>? Owner { get; set; }
    /// <summary>실제4ac220의 QA WORD 기록이다.</summary>
    public Action<int, uint>? Argument { get; set; }
    /// <summary>새 주문의 실제 좌표/flags0 가상 Pop이다.</summary>
    public Action<int, (float X, float Y), uint>? Pop { get; set; }
    /// <summary>9/0의 실제 로컬 활성화 수신이다.</summary>
    public Action<uint, uint, ReadOnlyMemory<byte>>? Activate { get; set; }
    /// <summary>로컬 활성화 뒤의 실제 배포다.</summary>
    public Action<ReadOnlyMemory<byte>>? Broadcast { get; set; }
    /// <summary>종류/좌표/소유자/QA/0/1/0.0/0의 실제 일반 배치다.</summary>
    public Func<uint, (float X, float Y), uint, uint, uint, uint, double, uint, bool>? Place { get; set; }
    /// <summary>이동 여부 대신 현재 Player 끝DWORD의 실제 standing을 읽는다.</summary>
    public Func<int, bool>? Standing { get; set; }
    /// <summary>현재 부모·1초·-1의 실제 회피를 수행한다.</summary>
    public Action<int, float, int>? Escape { get; set; }
    /// <summary>원문 함수 묶음을 값 복사하고 함수가 빌리는 현재 상태는 공유한다.</summary>
    internal CarrierDropHooks Copy() => (CarrierDropHooks)MemberwiseClone();
}

/// <summary>같은 PATCH 풀·188TYPE·현재 내용물 finder와 상태를 빌리는 Cast/Drop 본체다.</summary>
public sealed class RawCarrierDrop
{
    /// <summary>현재 부모와 내용물의50BYTE 물리를 공유한다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>효과 뒤 다시 읽는 현재 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>원문 최초/다음 내용물을 조회하는 같은 현재 finder 상태다.</summary>
    private readonly ContainedFinderState _contained;
    /// <summary>외부 효과 뒤 현재 값을 다시 읽는 공유 상태다.</summary>
    private readonly CarrierDropState _state;
    /// <summary>선택된 실제 외부 효과만 요구한다.</summary>
    private readonly CarrierDropHooks _hooks;
    /// <summary>같은 장기 참조를 결합하며 원문 게임값을 조회/초기화하지 않는다.</summary>
    public RawCarrierDrop(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, ContainedFinderState contained, CarrierDropState state, CarrierDropHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(contained); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("Cast/Drop 판본/TYPE 오류");
        Pool = pool; _types = types; _contained = contained; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>선택한 실제 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Cast/Drop 실제 하위 미연결");
    /// <summary>현재 물리 슬롯의 BYTE/WORD/DWORD를 지정 폭으로 읽는다.</summary>
    private uint Read(int sid, int offset, int width = 4) => width == 1 ? Pool.Slot(sid)[offset] : width == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(sid)[offset..]) : BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)[offset..]);
    /// <summary>물리 표 밖 현재 TYPE를 거부한 뒤 genus를 읽는다.</summary>
    private uint Flags(uint type) => type < _types.Count ? _types[(int)type].Flags2 : throw new ArgumentOutOfRangeException(nameof(type), "Cast/Drop 현재 TYPE 물리 범위");
    /// <summary>내용물 종류는 부모 BYTE 타입과 구별되는+18 WORD다.</summary>
    private uint Kind(int form) => Read(form, 18, 2);
    /// <summary>효과 뒤 다시 읽은 현재 내용물 종류의 genus다.</summary>
    private uint KindGenus(int form) => Flags(Kind(form));
    /// <summary>원문처럼 free 여부를 추가 검사하지 않고 내용물+22를 쓴다.</summary>
    private void Mark(int form, byte value) => Pool.RawSlot(form)[22] = value;
    /// <summary>헤더bit7만 지우고 선언 길이는4 미만이어도 원문 값 그대로 쓴다.</summary>
    private static void Header(Span<byte> packet, FormPacketHeader header) { packet[0] = (byte)(header.Protocol & 0x7f); packet[1] = header.Message; BinaryPrimitives.WriteUInt16LittleEndian(packet[2..], header.Length); }
    /// <summary>선택0이면 첫 비주문을 찾으며 주문 전용 비용/정지 관문을 일반 내려놓기에 추가하지 않는다.</summary>
    public void Request(int parent, int content = 0)
    {
        if (content == 0)
        {
            var finder = new RawContainedFinder(Pool, _contained); content = finder.Begin(parent);
            // 현재 주문 항목을 건너뛰고 첫 비주문을 고른다.
            while (content != 0 && (KindGenus(content) & 0x100) != 0) content = finder.Next();
            if (content == 0) return;
        }
        if ((KindGenus(content) & 0x100) != 0)
        {
            if ((Read(parent, 40, 1) & 0x20) != 0 || Need(_hooks.Immobile)(parent)) return;
            if (!Need(_hooks.Afford)(Need(_hooks.Cost)(Kind(content)))) return;
            int cost = Need(_hooks.Cost)(Kind(content)); Need(_hooks.Subtract)(_state.LocalOwner, unchecked((int)(0u - (uint)cost)));
            var point = Need(_hooks.Project)((BitConverter.UInt32BitsToSingle(Read(parent, 14)), BitConverter.UInt32BitsToSingle(Read(parent, 18))));
            Need(_hooks.Popup)(cost, point, 0); Need(_hooks.Regular)(parent, .1f);
            Need(_hooks.Attached)(parent, process => { if (Read(process, 10, 1) == _state.NotifyProcessType) Need(_hooks.Notify)(process, 3, 0, 0); }); Need(_hooks.Select)(0, 0, 1);
        }
        if ((KindGenus(content) & 0x8000) != 0) Mark(content, 1);
        byte[] packet = new byte[9]; Header(packet, _state.Request); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), unchecked((ushort)parent)); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), unchecked((ushort)content)); packet[8] = Read(content, 22, 1) != 0 ? (byte)1 : (byte)0; Need(_hooks.Send)(9, packet);
    }
    /// <summary>메뉴 검색에서 플래그 항목을 찾아도 실제 요청에는 최초 보관한 SID를 전달한다.</summary>
    public uint Command(int parent, uint code, int listParent)
    {
        if (Read(parent, 34, 1) == _state.LocalOwner)
        {
            uint command = code & 0x03ffffff;
            if (command == _state.SelectCommand) { Need(_hooks.Select)((uint)parent, 0, 1); return 1; }
            if (command == _state.CastCommand)
            {
                var finder = new RawContainedFinder(Pool, _contained); int current = finder.Begin(listParent), initial = current;
                // 검색 결과와 실제 요청의 최초 항목이 다른 원문 순서를 유지한다.
                while (current != 0 && (Read(current, 20, 1) & 1) == 0) current = finder.Next();
                Request(parent, initial); return 1;
            }
            if (command == _state.DropCommand) { Request(parent); return 1; }
            if (command == _state.PickupCommand) { Need(_hooks.Pickup)(parent); return 1; }
        }
        return Need(_hooks.BaseMenu)(parent, code, listParent);
    }
    /// <summary>현재 요청을 검사하고 비용 부족 통지 뒤에도 주문 생성 분기를 계속한다.</summary>
    public void Receive(uint sender, ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 9) throw new ArgumentException("Cast/Drop 요청 패킷 길이 부족", nameof(packet));
        if (_state.Server == 0) Need(_hooks.Assertion)(0x4cf);
        int parent = BinaryPrimitives.ReadUInt16LittleEndian(packet[4..]); if ((Read(parent, 11, 1) & 3) != 0) return;
        int content = BinaryPrimitives.ReadUInt16LittleEndian(packet[6..]); if (content == 0) return;
        if ((Read(content, 11, 1) & 7) != 0 || Read(content, 10, 1) != _state.ContentType) return;
        uint kind = Kind(content); if (_state.Checking && (kind == 0 || unchecked((int)kind) >= unchecked((int)_state.NumTypes))) Need(_hooks.Assertion)(0x4e8);
        if (kind == 0 || unchecked((int)kind) >= unchecked((int)_state.NumTypes)) return;
        var point = Need(_hooks.DropPoint)(parent, kind); float limit = _state.MapLimit;
        if (!(0 < point.X && point.X < limit && 0 < point.Y && point.Y < limit)) return;
        point = ((float)(int)point.X, (float)(int)point.Y); Need(_hooks.Queue)(_state.QueueCommand, kind, 0);
        if ((Flags(kind) & 0x100) != 0)
        {
            uint owner = Read(parent, 34, 1); if (sender != owner) { Need(_hooks.BadOwner)(kind, sender); return; }
            int cost = Need(_hooks.Cost)(kind); if (owner == _state.LocalOwner) cost = 0;
            if (Need(_hooks.Money)(owner) < (double)cost) Need(_hooks.Refund)(kind, Read(parent, 34, 1), (-10000, -10000), 0, 0);
            uint movement = Need(_hooks.Movement)(Read(parent, 10, 1)); Need(_hooks.RemoveMovement)(parent, movement, 0, 1); Need(_hooks.Regular)(parent, .1f);
            Need(_hooks.Detach)(parent, 0); Need(_hooks.Unpop)(parent, 0); int born = Need(_hooks.Create)(kind, 0); if (born == 0) throw new OutOfMemoryException();
            Need(_hooks.Owner)(born, Read(parent, 34, 1)); Need(_hooks.Argument)(born, BinaryPrimitives.ReadUInt16LittleEndian(packet[4..])); Need(_hooks.Pop)(born, point, 0);
            byte[] activation = new byte[6]; Header(activation, _state.Activation); BinaryPrimitives.WriteUInt16LittleEndian(activation.AsSpan(4), unchecked((ushort)born)); Need(_hooks.Activate)(9, 0, activation); Need(_hooks.Broadcast)(activation); return;
        }
        if (Need(_hooks.Place)(kind, point, Read(parent, 34, 1), Read(content, 12, 2), 0, 1, 0, 0))
        {
            Mark(content, packet[8] != 0 ? (byte)1 : (byte)0); Need(_hooks.Destroy)(content, 0);
            if ((Flags(Read(parent, 10, 1)) & 0x20000) == 0 && !Need(_hooks.Standing)(parent)) Need(_hooks.Escape)(parent, 1, -1);
        }
    }
}
