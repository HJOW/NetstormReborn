using Netstorm.Core.Original;

// 파일과 수신 이미지가 같은 실제 노드·버퍼·이름표를 소비하는 연결 장치다.
namespace Netstorm.Client.Host;

/// <summary>동일 Image의 raw reader에 현재 입력 할당과 실제 목록을 연결한다.</summary>
public sealed partial class CampaignTemplateStorage
{
    /// <summary>파일 및 수신 병합의 실제 노드 생성 수명을 공유한다.</summary>
    private sealed partial class Image
    {
        /// <summary>한 번의 raw 이미지 읽기가 소유하는 현재 새 노드와 생성 횟수다.</summary>
        private sealed class ImageReadCounts
        {
            /// <summary>현재 버퍼 할당 대상인 실제 새 노드 토큰이다.</summary>
            internal uint Allocating;
            /// <summary>이 호출에서 생성한 노드 개수다.</summary>
            internal uint Created;
        }

        /// <summary>현재 입력과 기존 실제 목록을 빌리며 원문 제거 전까지 기존 canonical 버퍼를 보존한다.</summary>
        private DataManagerImageHooks ImageReadDevices(Func<byte[]> source, ImageReadCounts counts)
        {
            return new DataManagerImageHooks()
            {
                Names = () => _sectionNames.Names(),
                Assertion = _ => throw new InvalidOperationException("Template 실제 파일 이미지의 원본 진단"),
                Streams = new DataManagerResizeHooks
                {
                    Selection = new DataManagerSelectionHooks { Stream = candidate => Node(candidate).Bytes },
                    List = ListEffects(),
                    // 기존 canonical 버퍼는 원문 제거 전까지 덮어쓰지 않는다
                    AllocateStream = size =>
                    {
                        if (size != 60 || counts.Created >= FortTemplate.SectionCount)
                        {
                            throw new InvalidOperationException("Template 파일 이미지의 새 노드 계약 위반");
                        }
                        ++counts.Created;
                        counts.Allocating = AllocateStream();
                        return counts.Allocating;
                    },
                    // 입력과 새 임시 할당 및 기존 노드 모두 현재 실제 버퍼를 빌린다
                    Memory = new MemStreamHooks
                    {
                        Buffer = pointer => pointer == FileInputToken
                            ? source()
                            : NodeBuffer(pointer, "Template 파일 이미지의 실제 버퍼 토큰 범위"),
                        Allocate = size =>
                        {
                            RawSectionBuffer buffer = Buffer(counts.Allocating);
                            if (buffer.Count != 0)
                            {
                                throw new InvalidOperationException("Template 파일 이미지의 새 버퍼 중복 할당");
                            }
                            buffer.Resize(checked((int)size));
                            return BufferToken(counts.Allocating);
                        },
                        Assertion = _ => throw new InvalidOperationException("Template 파일 이미지의 실제 MemStream 진단"),
                    },
                },
            };
        }

        /// <summary>서명 뒤 재조회된 현재 manager에 수신 MarkStream을 병합하며 예외 이전의 부분 노드·커서도 공개한다.</summary>
        internal void ReadImageSource(Span<byte> cursor, byte[] input)
        {
            RequireNoAccess(); SyncStreams();
            var hooks = ImageReadDevices(() => input, new ImageReadCounts());
            try
            {
                RawDataManagerImage.ReadImage(Manager, cursor, hooks); BindFileStreams();
            }
            catch
            {
                BindFileStreams(); throw;
            }
        }
    }
}
