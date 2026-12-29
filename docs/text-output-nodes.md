# TextOutput / TextFileOutput

TextOutputは数値フレームをDashboardに表示します。TextFileOutputは数値フレームを
UTF-8テキストファイルに保存します。いずれもTS、固定レートFS、Vectorを受け取る
デバッグ用ノードです。ノード間のFast StreamをCSVやJSONに変換しません。

## ポート

| ポート | 方向 | 内容 |
|---|---|---|
| Data | 入力 | `TimeSeries1D`、`FixedRateTimeSeries1D`、`NumericVector1D` |
| Payload | 入力、任意 | 開始・停止と設定用のJSON Message |

形式が固定された接続元では形式が自動決定されます。BLE Inputなど接続元も複数形式に
対応する場合は、TextOutput側のInspectorでTS・FS・Vectorを選択してください。
接続元の柔軟な出力を複数箇所に接続する場合、同じ形式を選択する必要があります。

## InspectorとPayload

| 設定 / Payloadフィールド | 既定 | 意味 |
|---|---|---|
| `startOnFlowStart` | `true` | Flow開始時に出力を開始。変更は次回のFlow開始時に適用。 |
| `maxFrames` | `0` | 最大出力フレーム数。0は無制限。 |
| `durationSeconds` | `0` | 開始からの経過秒数。0は無制限。 |
| `command` | なし | `Start`または`Stop`。 |
| `filePath` | 空 | TextFileOutputの保存先。データを書き込む前に必要。 |
| `writeMode` | `Append` | TextFileOutputの`Append`（追記）または`New`（新規）。 |

回数は受信フレーム単位で、Vectorの各要素は別々に数えません。回数と時間を両方
指定した場合、先に達した上限で出力を停止します。`Start`のたびに回数と時間を
リセットします。時間はフレームのタイムスタンプではなく、開始からの実経過時間です。
上限到達後にデータが届いても出力しません。

```json
{"command":"Start","maxFrames":10,"durationSeconds":5}
```

```json
{"command":"Stop"}
```

Inspectorの設定はFlowに保存されます。Payloadによる変更は実行中の設定であり、
次回のFlow開始時にはInspectorの値に戻ります。TextFileOutputの`filePath`と
`writeMode`は出力を停止してから変更してください。

## 表示とファイル

Dashboardは通常の更新FPSに従い、処理されたフレームをまとめて表示します。
表示待ちのバッファは最大64フレームかつ131072値で、上限を超えた場合は古い
フレームを省略し、その数を表示します。表示用データは時系列の各チャンネル
最大512サンプル、Vector最大1024値に制限され、Dashboard側でも表示値が
間引かれます。表示用データが制限を超えた場合は値の省略を表示します。
表示ログは最大500行です。

ファイルには表示用の間引きを行わず、受信した全値を記録します。各フレームに
時刻・シーケンスなどのヘッダーを付け、Vectorは要素を1行ずつ、時系列は
チャンネル名に続けて値を1行ずつ書きます。数値はカルチャに依存しない形式です。
これはデバッグ用のテキストであり、CSV互換形式ではありません。
時間上限はフレームの書き込み前に確認し、受理したフレームは全値を書きます。
Flowのキャンセルや書き込みエラーが発生した場合、ファイル末尾のフレームが
途中までになることがあります。

**Newは既存ファイルを上書きします。** 各`Start`後の最初のフレームを書き込むときに
ファイルを作り直し、以降のフレームを追記します。最初のフレームが届かなければ
既存ファイルは変更しません。Appendは既存ファイルに追記し、なければ作成します。
同じファイルへ複数ノードから同時書き込みする用途は想定していません。

## 既存Flow

旧StreamOutputTSの型IDと入力ポートは維持します。旧StreamOutputFSと
StreamOutputVectorはプロジェクト読込時にTextOutputへ移行し、入力接続と
記録済みスキーマを維持します。移行後に保存すると新しい型IDが使われます。
