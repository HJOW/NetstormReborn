// 독립 프로세스의 연결 토큰 번호와 실제 연결 관계를 구분해 비교한다.
import {parseCppConnectionRegistry} from './cpp-connection-registry.mjs';

// 모든 차이를 세고 일부 예시와 미해결 buffer를 호출자에게 반환한다.
export function compareCppConnectionRegistry(leftText,rightText) {
    const left=parseCppConnectionRegistry(leftText),right=parseCppConnectionRegistry(rightText),examples=[];
    const width=left[5].length===right[5].length?left[5].length:13,counted=width>=14; // 두 쪽이 같은 판 2 이상이면 지연 큐 대기 수(열13)를, 판 3이면 대기 항목 내용(열14)도 비교한다.
    let differences=0;
    // 차이를 숨기지 않고 총계와 앞의 32개 사례를 기록한다.
    function difference(path,a,b) { differences+=1;if(examples.length<32) examples.push({path,left:a,right:b}); }
    // 토큰 숫자 대신 NULL 및 표 안의 별칭 관계를 전부 비교한다.
    function compareTokens(name,a,b) {
        // 두 연결 토큰 목록을 돌며 NULL 여부와 별칭 관계를 비교한다.
        for(let i=0;i<a.length;i+=1) {
            if((a[i]==='0')!==(b[i]==='0')) difference(`${name}[${i}].null`,a[i],b[i]);
            // 앞선 항목들과 같은 토큰인지의 관계가 양쪽에서 일치하는지 확인한다.
            for(let j=0;j<i;j+=1) {
                if((a[i]===a[j])!==(b[i]===b[j])) difference(`${name}[${i},${j}].alias`,[a[i],a[j]],[b[i],b[j]]);
            }
        }
    }
    const leftNodes=[...left[1].slice(1),...left[3].slice(1),left[4][2]],rightNodes=[...right[1].slice(1),...right[3].slice(1),right[4][2]];
    const leftBuffers=left[2].slice(1),rightBuffers=right[2].slice(1);
    compareTokens('connection-or-buffer',[...leftNodes,...leftBuffers],[...rightNodes,...rightBuffers]); // 같은 발급기의 교차 별칭도 보존한다.
    if(left[4][1]!==right[4][1]) difference('pendingCount',left[4][1],right[4][1]);
    for(let i=5;i<60;i+=1) { // 토큰 자체를 제외한 노드 생존 상태와 물리 내용을 비교한다.
        // 노드의 토큰 열을 뺀 상태와 물리 열을 하나씩 비교한다.
        for(let j=4;j<width;j+=1) if(left[i][j]!==right[i][j]) difference(`node[${i-5}][${j}]`,left[i][j],right[i][j]);
    }
    const unresolved=[]; // 현재 공개 API로 buffer 소유 바이트는 관측하지 못한다.
    // NULL이 아닌 버퍼는 내용을 관측할 수 없으므로 미확인 항목으로 남긴다.
    for(let i=0;i<22;i+=1) if(leftBuffers[i]!=='0'||rightBuffers[i]!=='0') unresolved.push({kind:'buffer-content',slot:i,left:leftBuffers[i],right:rightBuffers[i]});
    for(let i=5;i<60;i+=1) if(left[i][4]==='1'||right[i][4]==='1') unresolved.push({kind:'unregistered-connection',slot:i-5,left:left[i][3],right:right[i][3]}); // 수명 물리를 더 이상 조회할 수 없는 현재 토큰이다.
    for(let i=5;i<60;i+=1) if((left[i][11]==='1'||right[i][11]==='1')&&(width<15&&(!counted||left[i][13]!=='0'||right[i][13]!=='0'))) unresolved.push({kind:'delay-queue-content',slot:i-5,left:left[i][3],right:right[i][3]}); // 대기 수가 0이 아니거나 판 1이면 실제 큐 바이트는 이 관측 범위에 없다.
    return {differences,examples,unresolved,connectionTokens:leftNodes.map((token,index)=>({left:token,right:rightNodes[index]})),bufferTokens:leftBuffers.map((token,index)=>({left:token,right:rightBuffers[index]}))};
}
