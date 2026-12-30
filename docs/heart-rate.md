# Wave2HeartRate / Image2HeartRate

心拍数の実験的な推定ノードです。**精度は検証されておらず、医療診断には使用できません。**

| ノード | 入力 | 解析 |
|---|---|---|
| Wave2HeartRate（旧HeartRateTS） | 時刻付きStream 1D（TS） | 先頭チャンネルの山の間隔から心拍数を推定。300～2,000 msの間隔を使用。 |
| Image2HeartRate（旧HeartRateImage） | Image | 画像中央のRGB色変化をPOS法で投影し、指定帯域の卓越周波数から心拍数を推定。 |

Inspectorで、5秒ごとの心拍数をJSON MessageまたはStream 1Dで選択します。JSONのtopicはそれぞれ `dataprocesses.wave2heartrate.rate`、`dataprocesses.image2heartrate.rate`、payloadは `heartRateBpm` です。推定不能な値はJSONでは `null`、Streamでは `NaN` です。入力がない間は出力しません。

Image2HeartRateは画像ごとのPOS脈波Streamも選べます。心拍数の最小・最大設定を使った一次のハイパス・ローパスで帯域制限した相対信号で、履歴窓の平均や分散に応じて値が変わります。履歴が不足する間は `NaN` です。RGB/RGBA画像が必要で、グレースケールから色変化は得られません。

## 互換性

従来の型IDと `heart-rate` 出力ポートは変更していません。旧スペルの型IDも移行します。保存済みFlowには「従来の心拍数Stream」を適用し、Waveは入力サンプルごと、Imageは入力画像ごとの出力を維持します。新規配置は5秒ごとのStreamが既定です。Inspectorでいつでも切り替えられます。元の独自ノード名やImageの設定は保持します。

5秒出力は入力時刻を基準とし、逆行・重複や長い途切れで履歴をリセットします。Waveは直近2秒に新しいピークがない場合、古い心拍数を無効にします。新しいBlock定義のバージョンは0.2.0、組み込みAdd-inは0.8.0です。Add-in APIとプロジェクト形式は変更していません。
