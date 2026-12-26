# NetStorm 11.01 モッド作成チュートリアル

[한국어](tutorial.ko.md) · [English](tutorial.en.md) · [API リファレンス](api.ja.md)

最初に状態を観察し、次にソースをモジュールに分割し、最後に通常のプリースト選択入力を予約します。三つの例は API 0.1.0 を使用し、戦闘・資源・勝利条件を変更しません。JavaScript の関数、オブジェクト、import の基本知識があれば進められます。

## 1. 実行環境を選ぶ

配布物をすべて展開します。cpppj・dotnetpj・elecpj では `Netstorm.exe` を起動します。webpj は配布用サーバーで提供したゲームをブラウザーで開き、開始画面をクリックします。この文書は `index.html` を直接開けます。モッドの実行に Node.js や別の QuickJS インストールは不要です。

| 版 | 実行環境と保存 | ログ | 相違点 |
| --- | --- | --- | --- |
| cpppj | モッドごとの QuickJS-ng、ユーザーの `Mods/` と `Saves/mods.json` | ユーザーの `logs/` | シングルプレイと LAN。編集モードでは実行しない |
| dotnetpj | モッドごとの QuickJS、Windows は同じ保存形式 | 同じ `logs/` | Linux/Mac の対応状況は各配布物の案内を確認 |
| webpj | 隔離 iframe 内の専用 Worker、同一 origin の localStorage | 開発者ツールの Console | マルチプレイとエディターなし。サイトデータを消すとモッドも消える |
| elecpj | webpj と同じ隔離 Worker、ファイル保存 | Console とユーザーログ | LAN とエディターあり。ただし編集中は実行しない。モッドには Node.js API を公開しない |

Windows のユーザールートは `%USERPROFILE%\Saved Games\Netstorm`、elecpj の Linux/Mac は `$HOME/.netstorm` です。ゲームのインストール先を変更しないでください。webpj は同じアドレスとブラウザープロファイルで開きます。ネイティブ版の `NETSTORM_USER_DATA` は開発試験用の隔離ルートであり、通常は設定不要です。

## 2. 例1：開始とゲーム時刻を観察する

1. [01-observer.nsmod.json](examples/01-observer.nsmod.json) をローカルに保存し、[main.js](source/01-observer/main.js) を読みます。
2. メインメニューの **Options → Manage Mods → Import File** で JSON を選びます。
3. `tutorial.observer` の詳細で **Enable** を選びます。インポート直後は無効です。
4. Early Missions の二番目の訓練を新しく開始し、人が通常入力でブリーフィングを閉じます。管理画面も閉じ、約4ゲーム秒待ちます。
5. ログの `tutorial-01` を探します。`start` にミッションと参加者、`tick` にゲーム時刻があります。一時停止中はゲーム時刻が進みません。

```javascript
// 미션 시작과 게임 시간만 관찰하는 등록 함수다.
export default function registerMod(ns) {
    // 최초 경고로 네이티브 로그 파일을 열고 현재 미션 사본을 기록한다.
    ns.on('sessionStart', () => ns.log('warn', 'tutorial-01 ' + JSON.stringify({event: 'start', state: ns.getState(), players: ns.getPlayers()})));
    // 게임 시계 사건은 벽시계 타이머를 대신한다.
    ns.on('tick', event => ns.log('info', 'tutorial-01 ' + JSON.stringify({event: 'tick', gameSeconds: event.gameSeconds})));
}
```

実際の状態は `sessionStart` 後に参照します。戻り値のコピーを変更してもゲームは変わりません。`warn` はモッドを停止する命令ではありません。ネイティブ版の INFO は警告・エラーまでメモリーに保持されることがあるため、最初に警告を一度出します。止めるときはメインメニューの管理画面で Disable を選び、新しいミッションに入ります。コードのコメントはプロジェクトの規則により韓国語です。

## 3. 例2：ソースを分割する

1. 例1を無効にして [02-modules.nsmod.json](examples/02-modules.nsmod.json) をインポートし、有効にします。
2. [main.js](source/02-modules/main.js) と [lib/report.js](source/02-modules/lib/report.js) を比べます。`import { report } from './lib/report.js'` はパッケージ内の関数を読み込みます。
3. 同じ訓練を新しく開始し、ブリーフィングを閉じて4ゲーム秒待ちます。`tutorial-02` の tick に選択状態のコピーと `sample` が出ます。
4. 例えば `ns.getState().paused` を report の出力に追加します。外部のコードを取得する処理は追加しません。

乱数は `ns.randomInt(100)` を使います。モッド専用なので戦闘の乱数を消費しません。`Math.random`、`Date`、タイマーは使えません。同じ ID・初期 seed・呼び出し順なら同じ標本列になります。ID を変えると別の乱数列になります。

## 4. 例3：入力の予約と結果を分ける

1. 前の例を無効にして [03-selection.nsmod.json](examples/03-selection.nsmod.json) を有効にし、[main.js](source/03-selection/main.js) を開きます。
2. 同じ訓練を新しく開始してブリーフィングを閉じます。例は tick で `ns.commands.selectPriest()` を一度予約します。
3. `tutorial-03` の `request` → `result` → `selection` を確認します。画面でもプリーストが選択されます。生産や移動は要求しません。
4. `result.status` が `queued` でも、実際の効果は後の `ns.getSelection()` で確認します。`selection.typeId` は TYPE 資料番号であり、個体の ID ではありません。

`pending` は結果待ち中の重複入力を防ぎます。`inputBlocked` のときだけ次の tick で再試行し、別の拒否は記録して要求を止めます。一時停止・ブリーフィング・チャット中は入力できないことがあります。モッドではブリーフィングを閉じられないため、通常入力を使ってください。`sessionEnd` では新しい命令を要求しません。

## 5. 自分のパッケージを作る

パッケージは UTF-8 の JSON 一つです。最上位キーは `format`、`formatVersion`、`manifest`、`modules` です。manifest の ID を自分の名前に変え、`version` を `1.0.0` から更新します。`apiVersion` は `0.1.0` のままです。entry の default export は同期関数でなければなりません。`modules` の値はディスク上のパスではなく JavaScript ソース文字列です。

編集後はリポジトリーのルートで次を実行すると、既存パッケージを更新できます。開発者向けの例です。

```python
import json
from pathlib import Path
package = Path('moddev/examples/02-modules.nsmod.json')
value = json.loads(package.read_text(encoding='utf-8'))
value['modules']['lib/report.js'] = Path('moddev/source/02-modules/lib/report.js').read_text(encoding='utf-8')
package.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
```

ソース環境では `node tools/validate_mod_package.mjs moddev/examples/02-modules.nsmod.json` で静的検査をします。終了0は構文検査の成功であり、guest は実行しません。インポートと新しいミッションでの動作も確認します。同じ ID の再インポートは置換確認が必要で、その後は再び有効にします。現在のミッションのコードは変わりません。

## 6. LAN と問題の調べ方

cpppj・dotnetpj・elecpj の LAN 参加者は、有効な ID・バージョン・正規化した内容・信頼ランタイムを一致させます。同じパッケージを各自が取り込み、新しい戦闘を開始します。webpj に LAN はありません。既存 ID の復帰は開始時のパッケージを維持します。新しい ID の途中参加は非対応です。

| 症状 | 確認すること |
| --- | --- |
| インストールしたがログがない | Enable、新しいミッション、ブリーフィング・管理画面の閉鎖、warn 後のログファイル |
| インポートできない | UTF-8 JSON、正確なバージョン、相対 `.js` パス、同期関数、静的な相対 import |
| inputBlocked | 通常入力でモーダルを閉じて再開。キューの受理と操作成功を別々に確認 |
| モッドが無効になった | 最後のエラーの code/message を確認。ループ・例外・制限超過を直して置換、有効化、新ミッション |
| LAN の不一致 | 有効リストとソース全文を確認。ファイル名が同じでもコメントが違えば内容も異なる |

次は [API リファレンス](api.ja.md) と [公開契約](reference/contract.json) を参照してください。全ユニット検索、SP・ダメージの直接変更、ファイル・ネットワーク・OS へのアクセス、専用 UI API はありません。
