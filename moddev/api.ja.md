# NetStorm 11.01 モッド API リファレンス

[한국어](api.ko.md) · [English](api.en.md) · [チュートリアル](tutorial.ja.md)

API **0.1.0**、パッケージ形式 **1**。ゲーム版 11.01 とは別の番号です。この文書は公開された名前・引数・戻り値・制限を説明します。実行順の学習はチュートリアルを参照してください。

<a id="support"></a>
## 対応する版

| 版 | 実装と保存 | 実行対象 |
| --- | --- | --- |
| cpppj | モッドごとの QuickJS-ng 0.18.0、メモリー16 MiB・スタック256 KiB | シングルプレイ、構成が一致する LAN、既存 ID の復帰 |
| dotnetpj | 同じ QuickJS と制限、Windows は同じ保存形式 | シングルプレイ、LAN、既存 ID の復帰。ほかの OS の状態は配布案内を確認 |
| webpj | 不透明 origin の iframe 内専用 Worker、localStorage | シングルプレイ。QuickJS と同じ強制メモリー・スタック上限はない |
| elecpj | webpj と同じ隔離実行、ファイル保存。Node.js API は非公開 | シングルプレイ、LAN、既存 ID の復帰 |

編集モード、新しい ID の戦闘途中参加、全ユニット検索、内部 SID・ポインター、SP・ダメージ・技術の直接変更、専用 UI、ファイル・ネットワーク・OS API は対象外です。実機の複数 PC や全シナリオ自然クリアの検証を保証する文書ではありません。

<a id="package"></a>
## パッケージと manifest

UTF-8 JSON の最上位キーは `format`、`formatVersion`、`manifest`、`modules` だけです。format は `netstorm-mod-package`、formatVersion は `1`。不明なキー、重複 JSON キー、不正な UTF-8、単独 surrogate は拒否します。完全な例は [例1](examples/01-observer.nsmod.json)、機械用の規則は [manifest スキーマ](reference/manifest.schema.json) です。

| manifest フィールド | 規則 |
| --- | --- |
| id | 小文字英字で開始。小文字英数字の区間を `.` または `-` で接続、最大64 UTF16単位。例 `myteam.bridge-helper`。空区間と `_` は不可 |
| name | 表示名、1～80 UTF16単位 |
| version | 正確な非負十進数 `X.Y.Z`。0 自体を除き先頭0不可、最大32単位。範囲指定や prerelease 不可 |
| apiVersion | 正確に `0.1.0` |
| entry | 実在するパッケージ内 `.js` パス、最大128単位 |
| description | 任意、最大1,024単位 |

`modules` は相対パスから JavaScript ソースへの辞書です。entry の default export は同期関数で、引数として `netstorm` オブジェクトを受け取ります。トップレベルのコードはセッション開始時のロードで評価され、インポート検査時には実行しません。

ファイル名の各区間は ASCII 英数字・`_`・`-`、区切りは `/`、拡張子は `.js` です。絶対パス、逆スラッシュ、`.`・`..` 区間、URL・query・hash、Windows 予約名、大小文字だけ違うファイルは不可です。静的な相対 import/export は、正規化した結果がパッケージ内なら `../` を使えます。循環参照は ES モジュール規則に従います。bare/NPM import、外部 URL、動的 import、import.meta、import 属性、async/await は不可です。

<a id="validation"></a>
## 検査とインポート

ソース環境で `node tools/validate_mod_package.mjs moddev/examples/01-observer.nsmod.json` を実行します。実装の検査器と Acorn 8.19.0 で静的検査し、終了0、ID・バージョン・モジュール数・正規化 UTF8 SHA256 を出力します。guest は実行しません。任意の第二引数は新しい正規化出力先で、既存ファイルは上書きしません。

通常の利用は Options → Manage Mods → Import File です。インポート・置換の直後は無効なので Enable し、新しいミッションを開始します。フォルダーだけをコピーしてもインストール済みにはなりません。現在のセッションは開始時の原文を維持します。LAN の内容ハッシュは検査器の正規化文字列であり、見やすく整形した JSON 全体のハッシュではありません。モジュール文字列内の空白・コメントは内容に含みます。

<a id="api"></a>
## 公開オブジェクトと参照

登録関数の引数名は自由です。オブジェクトと `commands` は凍結されます。戻り値はゲームと独立した新しいコピーです。登録中はセッションなしの値、`sessionStart` 以降は実際の状態になります。登録と同期コールバックの中で呼び出してください。

| 名前 | 引数・戻り値 |
| --- | --- |
| apiVersion, modId | 読み取り専用文字列 |
| on(name, handler) | 同期関数を購読し、正の整数の購読番号を返す。登録順に呼ぶ |
| off(subscription) | 自分の購読を削除できれば true、既になければ false。事件中の変更は次の事件から適用 |
| getState() | `{sessionId,mission,gameSeconds,localOwner,paused,logicalSize:{width,height},mapRect:{left,top,right,bottom}}`。セッションなしは sessionId/mission/localOwner=null、gameSeconds=0 |
| getPlayers() | owner 順の `{owner,stormPower,allies}` 配列。owner1～8、自己を除いた同盟番号順。実際のログイン・AI参加者のみ。セッションなしは `[]` |
| getSelection() | 代表選択の `{typeId,owner,health}`、または null。TYPE 番号、owner0～8、整数 HP。個体 ID ではない |
| randomInt(limit) | 整数1～4,294,967,295。0以上 limit 未満の整数。モッド専用乱数のみ消費 |
| log(level,text) | info/warn/error と文字列。モッド ID と事件番号をプラットフォームのログに記録。チャット送信ではない |
| commands | 次節の7メソッド。現在の要求事件内の正の整数コマンド番号を返す |

境界で渡せる値は有限数・文字列・boolean・null・配列・通常のオブジェクトです。NaN、Infinity、BigInt、関数、アクセサー、循環参照は不可です。通常の文字列長は UTF16単位、ファイルとメッセージのサイズは UTF8バイトです。`session-1` のような番号は内部 SID ではありません。

<a id="commands"></a>
## 入力命令

| netstorm.commands | 動作 |
| --- | --- |
| click(x,y,button='left',modifiers={}) | 論理画面内の整数座標。button は left/right、modifiers は `{shift:boolean,control:boolean}`。押す・離すを一括予約 |
| pressKey(key,modifiers={}) | 許可キーを押して離す。OS入力や自動リピートではない |
| selectPriest() | `pressKey('p')` |
| nextUnit(add=false) | `pressKey('n',{shift:add})` |
| produceBridge(slot) | 整数0～5 → q/w/a/s/z/x。デッキの現在のピースを取得する入力であり、配置成功ではない |
| repeatProduction() | `pressKey('d')` |
| rotatePiece() | `pressKey('c')`。元の回転方向オプションに従う |

許可キーは `p r n h q w a s z x e d c ArrowLeft ArrowRight ArrowUp ArrowDown`。大小文字を区別します。座標はモニターや FSR 出力ではなく `logicalSize` です。`mapRect` で地図部分を確認します。

命令は次の通常入力段階の直前に同じキューへ入ります。`queued` は受理であり、生産・建設・移動成功ではありません。SP、技術、地形、選択の判定は元の処理が担当します。一時停止・ブリーフィング・モーダル・チャット・未完了ログイン中は `inputBlocked`。キュー満杯、セッションや画面の変更も再確認します。人の入力より前へ割り込ませません。

<a id="events"></a>
## 事件と寿命

全事件は `name,sequence` を持ちます。sequence はモッド・ミッションごとに1から一つずつ増えます。

| 事件 | 追加フィールド |
| --- | --- |
| sessionStart | `{sessionId,mission,gameSeconds}`。実際の準備完了後に一度 |
| tick | `{sessionId,gameSeconds}`。開始後1ゲーム秒から。遅れても境界ごとに最大一度、次の期限は現在+1 |
| commandResult | `{sessionId,results:[{eventSequence,commandId,status,code}]}`。要求順、status は queued/rejected、queued の code は null |
| sessionEnd | `{sessionId,mission,gameSeconds,reason}`。reason は leave/restart/replace/destroy。最後のコピーで一度、新命令は拒否 |

同じ境界では開始 → 前の命令結果 → tick → 終了の順。その中では ASCII モッドID → コールバック登録順です。同じ境界の状態は全モッドで同じです。結果事件から作る新しい結果は次の境界まで延期します。結果は境界ごと一度・最大16件、tick も一度です。新ミッションで購読・VM・乱数を初期化し、終了後の要求・遅着メッセージは破棄します。gameSeconds は公開境界間で後戻りせず、OS の時刻ではありません。

<a id="determinism"></a>
## 決定論と隔離

時間は事件の gameSeconds と標本の差を使います。Date、performance、タイマー、Math.random、crypto、ファイル・ネットワーク・OS、eval・Function・Wasm 追加コンパイル、非同期 handler・Promise・thenable は不可です。API 外のグローバルが偶然存在しても互換機能ではありません。

randomInt は最初のセッション seed の十進文字列+LF+modId を UTF8 FNV-1a32 でハッシュし、xorshift32（13/17/5、状態0の代替0x6d2b79f5）を進めて `% limit` を返します。ゲームや他のモッドの乱数を消費しません。`Math.sin/cos/atan2/pow` は固定 `stdlib-fdlibm-js-v0` バンドルを共有します。他の超越関数のエンジン間 binary64 一致は保証しません。CPU ごとの資源超過判定まで同一になる保証もありません。

<a id="limits-errors"></a>
## 制限とエラー

| 対象 | 上限 |
| --- | --- |
| インストール | 8モッド |
| パッケージ / モジュール / モジュール数 | 1,048,576 B / 262,144 B / 32 |
| 購読 | モッドごと32 |
| 命令 / 結果 / ログ | 事件ごと8命令・8ログ、結果事件16件 |
| ログ文字列 / 境界メッセージ | 1,024 UTF16単位 / 65,536 UTF8バイト |
| 登録・事件の実行時間 | 1,000 ms |
| cpppj・dotnetpj のメモリー / スタック | モッドごと16,777,216 B / 262,144 B。webpj・elecpj に同じ強制バイト制限はない |
| tick | 1ゲーム秒、境界ごと一度まで |
| LAN 構成 | 4,096 B、最大8有効モッド |

公開エラーコードは `invalidArgument`, `unsupportedVersion`, `invalidPackage`, `moduleNotFound`, `permissionDenied`, `quotaExceeded`, `noSession`, `staleSession`, `inputBlocked`, `queueFull`, `scriptError`, `timeLimit`, `disposed`。同期 API は ModError の code/message、入力結果は commandResult で確認します。パッケージの拒否はインストール前に表示します。

未処理例外、時間・メモリー・スタック超過はそのモッドだけを停止し、他のモッドとゲームは継続します。失敗事件の未反映要求・ログは破棄します。現在のインストール原文が失敗したものと同じなら次回設定も無効化します。既に置換・削除した別のパッケージを古いエラーで変更しません。Enable しても現在の停止した実行は復活せず、新ミッションで再試行します。保存失敗は別に記録し、壊れた設定を自動上書きしません。

<a id="installation-lan"></a>
## 保存・更新・LAN

Windows の cpppj・dotnetpj・elecpj は `%USERPROFILE%\Saved Games\Netstorm\` 内の `Mods/<id>/`、`Saves/mods.json`、`logs/` を使用します。elecpj の Linux/Mac は `$HOME/.netstorm`。NETSTORM_USER_DATA は試験用ルートです。webpj は localStorage の `netstorm.mods.v0`。Reset All の最終確認はインストールモッド・設定・進行を消去します。ネイティブ版は終了し CustomMaps/logs を保護、webpj はゲームを破棄して再ロードします。

LAN は有効リストを ASCII ID順に比べます。ID・version・正規化パッケージ SHA256・信頼 API/固定数学のバイトが一致する必要があります。`modListMismatch` → `modVersionMismatch` → `modContentMismatch` → `modRuntimeMismatch` の順で開始前に拒否します。ファイル名やゲーム版番号だけで一致を判断しません。

戦闘開始時に原文・設定・seed を固定します。管理画面での変更は次のミッション用です。既存 ID の復帰も最初の原文と seed、その参加者の実行エラー停止を維持します。次回 Enable で復帰中のエラーを消しません。モッドの入力は各参加者のローカル入力で、元のネットワークが結果を伝えます。webpj は LAN 対象外です。

<a id="references"></a>
## 同梱資料

[公開契約](reference/contract.json) · [manifest スキーマ](reference/manifest.schema.json) · [LAN 契約](reference/lan-contract.json) · [チュートリアル](tutorial.ja.md)

外部ライブラリーを同梱する場合は、そのライセンスと告知も配布します。ゲーム本体の告知は追加コードの配布義務を代わりに満たしません。
