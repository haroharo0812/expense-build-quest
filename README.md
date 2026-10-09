# ビルドクエスト ～ソースコードが動くまで～

**ソースコードの生成 → ビルド → ビルドされたプログラムの動作** を、低解像度 (384×216) のドット絵アニメーションで解説するゲーム風アプリケーションです。
題材は同じ `Desktop\Calude` にある **[ワークフロー型基幹システム](../expense-accounting-system)** (`expense-accounting-system`)。
起動時にそのフォルダを読み、プロジェクト構成・ファイル数・行数・テーブル数・NuGet パッケージ・ビルド済み DLL の IL を、実物の値として画面に出します。

![タイトル](docs/screenshots/00_title.png)

## 遊び方

| 操作 | 内容 |
| --- | --- |
| Enter / Space / クリック | すすむ・決定 (文字の表示中なら全文を出す) |
| ← / Backspace / 右クリック | 1 コマもどる |
| ↑ ↓ / 数字キー 1〜3 | 選ぶ (メニュー・クイズ) |
| A | 自動再生 ON / OFF |
| Esc | マップ・タイトルへもどる |
| G | 用語ずかん (マップで) |
| M | 音 ON / OFF |
| + / - | 文字の速さ |
| F11 / F12 / F1 | 全画面 / 画面を「ピクチャ\BuildQuest」へ保存 / 操作説明 |

起動はデスクトップの「ビルドクエスト」、または `起動.cmd` (dist が無ければ発行してから起動)。
進み具合は `%APPDATA%\BuildQuest\progress.json` に保存します。

## 8 つのステージ

ワールドマップを進み、各ステージのアニメーションを見たあと 3 問のクイズに答えます。一発正解 150 点・2 回目 50 点で、★ と用語ずかんの解放があります。前のステージをクリアすると次が開きます。

| # | ステージ | 区分 | 中身 (すべて題材の実装に合わせてある) |
| --- | --- | --- | --- |
| 1 | ソースコードの誕生 | ソース生成 | 要件 → AI によるコード生成、エディターで PasswordHasher.cs を打ち込む、7 プロジェクト・405 ファイル・131,332 行、App/Core/SQL Server の 3 層、.csproj と .slnx |
| 2 | 材料あつめ | ビルド | dotnet build の出力、MSBuild の依存グラフとビルド順 (Core が先)、NuGet restore、芋づる式の 24 パッケージ、project.assets.json、増分ビルド |
| 3 | 翻訳工場 | ビルド | 字句解析 (トークン)、構文木、意味解析、CS0029、**実 DLL から逆アセンブルした IL** (コンパイラが補った `ReadOnlySpan<byte>` 変換まで)、DLL・アプリホスト、出力フォルダの 27 ファイル |
| 4 | 出荷とインストール | ビルド | 自己完結の publish、配布一式、install.cmd の 5 手順、テーブル 160・ビュー 4 を 1 マスずつ積む、サービス経由のデモデータ |
| 5 | プログラムの目覚め | 動作 | プロセス生成、hostfxr → hostpolicy → coreclr、CLR のアセンブリ読込、JIT、Program.Main、`SELECT 1` の接続確認、メッセージループ、ShellContext |
| 6 | 門番の試練 | 動作 | ログイン、ソルトとハッシュ、**この PC で実測した PBKDF2 10 万回の時間**、FixedTimeEquals、5 回失敗で 15 分ロック |
| 7 | 申請の旅 | 動作 | 経費精算 40,600 円、Validate、承認ルートマスタの金額帯 (5 万・30 万の境目)、トランザクション、パラメータ化クエリ、承認の回覧 |
| 8 | お金になる | 動作 | 税込 × 10/110 の切捨て、立替精算の仕訳と貸借一致、転記〜決算、全銀協 120 バイト固定長 (ZenginWriter と同じ項目並び)、振込、全行程のふり返り |

タイトルの **「本物のビルドを見る」** では、この PC の `dotnet` で `ExpenseAccounting.Core` を実際にビルドし、出力をドット絵の端末に流します。出力 (bin/obj) は `%TEMP%\BuildQuest\artifacts` に置くため、題材のフォルダには書き込みません。成功したら、できたての DLL の IL を Tab で表示できます。

## 題材との連携

- 題材フォルダの探し方: 環境変数 `BUILDQUEST_SOURCE` → 実行ファイルから上へたどった先の `expense-accounting-system` → `デスクトップ\Calude\expense-accounting-system`。起動引数 `--source <フォルダ>` でも指定できます。
- 読むもの: `ExpenseAccounting.slnx`、各 `.csproj` (出力の種類・対象フレームワーク・参照・パッケージ)、`.cs` のファイル数と行数、`db\*.sql` の CREATE TABLE / VIEW、`PasswordHasher.cs`、`obj\project.assets.json`、App の出力フォルダ、ビルド済み `ExpenseAccounting.Core.dll` の IL (System.Reflection.Metadata で読み、ロードも実行もしない)。
- 見つからない PC では同梱の控え (`SnapshotData.cs`、2026-10-09 時点) で動きます。控えの作り直しは
  `dotnet run --project tests\BuildQuest.Tests -- --dump-snapshot src\BuildQuest.Core\Facts\SnapshotData.cs`。

### 実物ではなく「イメージ」の部分

- x64 機械語 (ステージ 5) は並びの例で、実際の JIT 結果ではありません (画面にも「イメージ」と表示)。
- ロックの残り時間 (ステージ 6) は早送り表示です。
- 全銀ファイルの銀行名・口座・受取人は架空の値です (項目の並びと桁数は ZenginWriter と同じ)。
- 増分ビルドの時刻 (ステージ 2) は説明用の例です。

## 構成

```
expense-build-quest
├ src
│ ├ BuildQuest.Core   UI に依存しない部分 (台本・題材の読み取り・IL 逆アセンブル・小さなレキサー・業務の再現・進み具合・ドット絵データ)
│ └ BuildQuest.App    WinForms。384×216 のキャンバスに描いて整数倍で拡大 (ＭＳ ゴシックをアンチエイリアスなしで描きドット文字に)
│   ├ Engine          キャンバス・会話窓・効果音 (矩形波の WAV をその場で生成)・画面切替
│   ├ Art             ステージの 55 場面のアニメーション (t 秒だけで絵が決まる)
│   └ Scenes          タイトル / マップ / ステージ / クイズ / 結果 / 用語ずかん / 本物のビルド
├ tests/BuildQuest.Tests  外部パッケージなしのテストランナー (82 件)
├ docs/screenshots        全 71 画面 (BuildQuest.exe --shots で自動撮影)
├ dist                    発行済み (git には含めない)
└ 起動.cmd
```

- .NET 10 (net10.0-windows)、外部 NuGet パッケージなし。
- 約 6,600 行 (本体 5,300 行 + テスト 1,200 行)。

## テスト

```
dotnet run --project tests\BuildQuest.Tests
```

82 件。台本の整合 (全台詞が会話窓 3 行に収まる・差し込みが解決される)、題材の読み取り、IL 逆アセンブル、レキサー、承認ルート・消費税・仕訳・全銀 (Shift_JIS で 120 バイト)、採点と保存、全 55 場面を 6 つの時刻で描いて例外が無く会話窓へはみ出さないこと、画面遷移、そして **本物の dotnet build を実行して成功し、できた DLL の IL を読めること** までを確かめます。
`--filter <名前の一部>` で絞り込めます。

## スクリーンショット

| | |
| --- | --- |
| ![マップ](docs/screenshots/01_map.png) | ![エディター](docs/screenshots/s1_04_s1_editor.png) |
| ![依存グラフ](docs/screenshots/s2_02_s2_graph.png) | ![IL](docs/screenshots/s3_07_s3_il2.png) |
| ![テーブル](docs/screenshots/s4_05_s4_db.png) | ![メッセージループ](docs/screenshots/s5_07_s5_loop.png) |
| ![PBKDF2](docs/screenshots/s6_03_s6_pbkdf2.png) | ![承認ルート](docs/screenshots/s7_04_s7_slider.png) |
| ![全銀](docs/screenshots/s8_05_s8_zengin.png) | ![クイズ](docs/screenshots/92_quiz_correct.png) |
