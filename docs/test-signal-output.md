# TestSignal

合成データを生成するノードです。Inspectorの「出力形式」でTS、FS、Vector、Imageを選択します。各形式のInspector設定は切り替えても保持されます。接続先が選択した型に対応している必要があります。

| 形式 | Signal出力 | 主な設定 |
| --- | --- | --- |
| TS | 時系列 | 波形、周波数、振幅、サンプル間隔、有効状態 |
| FS | 固定レート時系列 | 正弦波または矩形波、周波数、ピーク強度、サンプルレート |
| Vector | 数値ベクトル | 波形、周波数、振幅、長さ、サンプル間隔、有効状態 |
| Image | 画像 | numberまたはcircle、monoまたはcolor、周波数、幅、高さ、有効状態 |

## ポート

- **Payload In (JSON Message)**: TSは`waveType`、`frequency`、`amplitude`、`samplePeriodMillis`、`isEnabled`、`payloadThrough`を受け付け、生成に反映します。Vectorは同項目と`length`を受け付けます。Imageは`type`、`kind`、`frequency`、`width`、`height`、`isEnabled`、`payloadThrough`を受け付けます。VectorとImageではPayload値は状態通知に使われますが、生成にはInspectorの設定を使用します。FSはPayload入力に対応せず、受信するとエラーになります。
- **Signal (Fast Stream)**: 選択した型のデータを出力します。FSのサンプルレートはHzで、1フレーム256サンプルです。Vector長は1〜1024、Imageの幅と高さはそれぞれ1〜1024です。
- **Payload Out (JSON Message)**: TS、Vector、Imageの状態を通知し、設定に応じて受信Payloadを通過させます。FSは出力しません。

既存のTestSignal TS、FS、Vector、Imageを含むFlowは読み込み時に統合ノードへ移行されます。既存の設定と接続を保持し、FS・Vector・Imageの出力スキーマを旧形式に合わせます。形式を切り替えた後は接続先との互換性を確認してください。

旧標準名 `TestSignal Output` は `TestSignal` に移行され、カスタム名は維持されます。型ID、ポートID、設定は変わりません。
