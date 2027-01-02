using Netstorm.Core.Original;
using static Netstorm.Core.Original.RawStorageBytes;

// 수신 Fort의 원문 진단·지역 MarkStream·현재 manager 병합을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>원문 Template 수신 부모의 세 진단 종류다. 반환하면 다음 원문 효과를 계속한다.</summary>
public enum TemplateImageAssertion
{
    /// <summary>현재 헤더의 manager가 0이다.</summary>
    MissingManager,
    /// <summary>현재 전투 모드가 꺼져 있다.</summary>
    NotInBattle,
    /// <summary>실제 가상 서명 검사가 false를 반환했다.</summary>
    InvalidImage,
}

/// <summary>파일 읽기와 구별되는 수신 이미지 검증·현재 헤더 Changed의 실제 장치다.</summary>
public sealed class TemplateImageLoadHooks
{
    /// <summary>tm/inBattleMode/valid 진단이다.</summary>
    public Action<TemplateImageAssertion>? Assertion { get; init; }
    /// <summary>서명 시점에 읽는 현재 signed TYPE 개수다.</summary>
    public Func<int>? TypeCount { get; init; }
    /// <summary>numTypes&lt;256 진단이다.</summary>
    public Action? TooManyTypes { get; init; }
    /// <summary>잘못된 서명에서 같은 manager 이름의 실제 작업 파일 삭제 요청이다.</summary>
    public Action<string>? RejectFile { get; init; }
    /// <summary>같은 고정 헤더의 실제 Player Template State Changed다.</summary>
    public Action? Changed { get; init; }
}

/// <summary>원문004bfc60의 서명 this와 진단 뒤 현재 manager의 구별을 유지한다.</summary>
public sealed partial class CampaignTemplateStorage
{
    /// <summary>수신 바이트를 지역 MarkStream에 복사한 뒤 서명·현재 manager 병합·Changed를 순서대로 실행한다.</summary>
    public void ReadImage(uint slot, ReadOnlySpan<byte> input, Func<bool> inBattle, TemplateImageLoadHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        Span<byte> header = Header(slot);
        if (Read(header, 0) == 0) NeedFile(hooks.Assertion)(TemplateImageAssertion.MissingManager);
        if (!inBattle()) NeedFile(hooks.Assertion)(TemplateImageAssertion.NotInBattle);
        byte[] source = new byte[20]; Put(source, 16, uint.MaxValue);
        byte[] allocation = [];
        // 호스트 포인터를 자르지 않고 이 동기 호출의 지역 할당만 식별한다.
        const uint sourceToken = 0x30000u;
        var memory = new MemStreamHooks
        {
            Buffer = token => token == sourceToken ? allocation : throw new ArgumentOutOfRangeException(nameof(token), "Template 수신 버퍼 토큰 불일치"),
            Allocate = size => { allocation = new byte[checked((int)size)]; return sourceToken; },
            Release = token =>
            {
                if (token != sourceToken) throw new InvalidOperationException("Template 수신 버퍼 잘못된 반납");
                allocation = [];
            },
            Assertion = _ => throw new InvalidOperationException("Template 수신 MarkStream 원문 진단"),
        };
        try
        {
            RawMemStream.Allocate(source, (uint)input.Length, memory);
            RawMemStream.Write(source, input, (uint)input.Length, memory); Put(source, 4, 0);
            Image signatureImage = Owned(Read(header, 0));
            var signature = new TemplateFileSignatureHooks
            {
                Buffer = memory.Buffer, TypeCount = hooks.TypeCount, TooManyTypes = hooks.TooManyTypes,
                FileName = () => RawTemplateLoad.FileName(signatureImage.Manager),
                RejectFile = name => NeedFile(hooks.RejectFile)(TemplateFileNames.FromManager(name)),
            };
            if (!RawDataManagerImage.ReadTemplateFileSignature(signatureImage.Manager, source, signature))
                NeedFile(hooks.Assertion)(TemplateImageAssertion.InvalidImage);
            Current(slot).ReadImageSource(source, allocation);
            NeedFile(hooks.Changed)();
            RawDataManagerLifetime.DestroyMemStream(source, memory.Release);
        }
        finally
        {
            // C++ 지역 vector의 예외 수명처럼 지역 할당만 놓으며 manager의 부분 효과는 되돌리지 않는다.
            allocation = [];
        }
    }
}
