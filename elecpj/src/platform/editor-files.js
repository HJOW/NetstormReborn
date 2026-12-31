// Native 편집 파일 부모의 동기 인터페이스를 제한 preload API에 연결한다. renderer에는 Node를 노출하지 않는다.

// 실제 root/현재 경로·읽기·writer를 같은 main workspace에서 빌린다. 생성은 파일을 준비하거나 목록을 열거하지 않는다.
export function createEditorFiles(host) {
    const api = host?.editorFiles; if (!api || typeof api.root !== 'function') throw new Error('실제 편집 파일 호스트 미연결'); const root = api.root(); if (typeof root !== 'string' || !root) throw new Error('실제 편집 파일 사용자 루트 미연결');
    const work = { root, resolvePath: (path) => api.resolve(path), ensureDirectory: (path) => api.ensureDirectory(path), read: (path) => api.read(path), tryRead: (path) => api.tryRead(path), exists: (path) => api.exists(path), existsReadable: (path) => api.existsReadable(path), readOnly: (path) => api.readOnly(path), prepare: (path, bytes) => api.prepareBytes(path, bytes), remove: (path) => api.remove(path),
        writer: () => ({ permissions: (path, mode) => api.permissions(path, mode), write: (path, bytes) => api.writeTemplate(path, bytes) }), writeAtomic: (path, bytes) => api.writeAtomic(path, bytes) }; // Template 저장의 tail 보존과 시나리오 전체 교체를 구별한다.
    return { work, source: { tryRead: (path) => api.catalogRead(path) }, resolve: (path) => api.resolve(path), prepare: (path) => api.prepare(path), deleted: (path) => api.deleted(path), peek: (path) => api.peek(path) }; // source 읽기는 같은 이관 장부를 거치며 완료 삭제를 부활시키지 않는다. peek은 복사 없이 읽기만 한다(2026-12-31 EL-NSMAP-2).
}
