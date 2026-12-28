# OasisDobutsuShogi

自己対局・比較研究・記事公開の全体案内は [ボットロット運用ガイド](../BotLot/README.md) を参照してください。

どうぶつしょうぎの練習対局・ローカルリーグ用の外部アプリです。MonoGame (WindowsDX) で盤と動物キャラクター駒を描画し、[きふわらべどうぶつしょうぎブナ](https://github.com/muzudho/KifuwarabeDobutsuShogiBeech) と標準入出力で対局します。ゲームオアシス本体への競技別コード追加は不要です。

変更の経緯と検証結果は [開発日誌](docs/Dev/Log/README.md) に記録しています。

## ビルドと練習対局

ビルド済みの配布物は [Releases](https://github.com/muzudho/OasisDobutsuShogi/releases) から ZIP を取得して展開してください。Windows x64、.NET 10 Desktop Runtime、DirectX に対応した環境が必要です。OasisDobutsuShogi.exe を起動すると、同梱のブナと対局できます。ランタイムは同梱していません。

Windows、.NET 10 SDK、PowerShell 7 を使用します。三つのリポジトリーを同じ親フォルダーに配置してください。ゲームオアシスの共通ライブラリーは [KifuwarabeGo2026](https://github.com/muzudho/KifuwarabeGo2026) v5.3.0 で検証しました。

```powershell
git clone https://github.com/muzudho/KifuwarabeGo2026.git
git clone https://github.com/muzudho/KifuwarabeDobutsuShogiBeech.git
git clone https://github.com/muzudho/OasisDobutsuShogi.git
cd OasisDobutsuShogi
./Build.ps1
./Test-Match.ps1
./artifacts/package/OasisDobutsuShogi.exe
```

手番の駒をクリックし、緑のマスを選ぶと指せます。盤下の持ち駒を選んで打つこともできます。後手を選んだら「新しい対局」を押します。盤の向きは先手が下で固定です。終局すると %LOCALAPPDATA%/OasisDobutsuShogi/LocalMatch/Records/ の対局別フォルダーに record.json を保存します。

## 盤とキャラクター

ブナ材をイメージした明るい木目と、ライオン・きりん・ぞう・ひよこ・にわとりのイラスト駒を表示します。駒の周りの点が進める方向です。後手の駒は180度回転します。選択中は金色、移動先は緑色です。PDFから抽出した作者提供のキャラクターを右上に表示します。画像の出典は assets/README.md を参照してください。

Windows Forms は対局設定と棋譜一覧を担当し、盤は子ウィンドウの MonoGame GraphicsDevice と SpriteBatch で描画します。Windows の DirectX 対応環境が必要です。

## ゲームオアシスへの登録

ボットロットの既存運用資料と、どうぶつしょうぎで不足している点は [運用資料の調査結果](docs/BotLotOperationsSurvey.md) を参照してください。

ロビーをすべて閉じ、完成した配布フォルダーで次のコマンドを一度実行します。登録後はフォルダーを移動しないでください。

```powershell
Start-Process ./OasisDobutsuShogi.exe -ArgumentList '--register-package' -Wait -PassThru
```

- 終了コード0で登録成功。ロビーに「どうぶつしょうぎローカルマッチ」、エンジン一覧にブナ、対局者一覧に「ブナ 標準」「ブナ ランダム」を追加します。既存エンジン・対局者設定の変更前にバックアップを作ります。
- 同じ思考エンジンを使い、RandomOnly のオン／オフで指し方を変えます。ローカルリーグでは競技 DobutsuShogi を選び、この2名をエントリーします。ロビー起動時は確認済みプロトコルのエントリーを読み込みます。
- ロビーでアプリだけを登録する場合は［ローカルアプリ登録］で local-app.json を指定できます。練習対局には同梱のブナを使用できます。
- GAMEOASIS_DATA_DIRECTORY を指定すると登録先を変更できます。Test-Match.ps1 は artifacts 配下に専用の登録先を作り、重複登録防止、プロトコル検査、先後交換したリーグ対局、進捗と棋譜を検証します。

## 起動契約

ゲームオアシスの GameOasis.Shared を利用し、ローカルアプリ定義は local-app.json で宣言します。通常の将棋とは独立した Dobutsu-GTP v1 で、コマンドはブナの README を参照してください。

| 引数 | 動作 |
|---|---|
| --game-oasis-launch 要求JSON | 登録された相手を使って練習対局 |
| --game-oasis-check-engine-protocol 要求JSON | エンジンの対応確認 |
| --game-oasis-league-match 要求JSON | 先後のエンジンを起動し、手ごとに合法性を検査、進捗と結果を返す |
| --report-record-folders | 棋譜フォルダーをロビーに通知 |
| --engine パス | 指定した対応エンジンで練習 |

棋譜の座標は左上 A1、右下 C4。ルールの実装は隣のブナの Position.cs をビルド時に共有します。棋譜に対局者名、エントリーID、思考設定、エンジンのハッシュ、手順と決着理由を保存します。

MIT License。接続・登録・起動処理は [OasisReversi](https://github.com/muzudho/OasisReversi) の実装をもとにしています。

同梱ライブラリーのライセンスは [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)、キャラクター画像の出典は [assets/README.md](assets/README.md) を参照してください。
