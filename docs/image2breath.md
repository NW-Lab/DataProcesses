# Image2Breath

Image2Breath（旧BreathImage）は、画像中央の色変化から呼吸情報を実験的に推定します。**医療診断には使用できません。** カメラ、照明、体動、肌色、フレーム時刻などの影響を受け、呼吸を正しく捉えられる保証はありません。

## Inspectorの出力選択

| 選択 | 使用ポート | 内容 |
| --- | --- | --- |
| 5秒ごとの呼吸数（JSON） | Breath JSON | `topic`は`dataprocesses.image2breath.rate`、`payload.breathRateBpm`は回/分。推定不能時は`null`。 |
| 5秒ごとの呼吸数（Stream 1D） | Breath Stream | `breath-rate-brpm`チャンネル、単位は回/分。推定不能時は`NaN`。 |
| 呼吸波形（Stream 1D） | Breath Stream | 画像ごとのフィルター済みCg値を`breath-waveform-cg`チャンネルで出力。値は相対的な色変化であり、呼吸量などの物理単位ではありません。 |

選択中のポートのみ接続してください。選択と異なる出力が接続されている場合は検証エラーになります。入力は`image-in`のImage2Dです。RGB24またはRGBA32から画像中央領域の平均`Cg = G - (R+B)/2`を計算します。Gray8は受け付けますがCgが常に0のため、呼吸の色変化を検出できません。

呼吸数は既存の線形トレンド除去・Hann窓・周波数ピーク推定を使用します。最初の画像から5秒以上経過した最初の画像で出力し、その後も前回出力から5秒以上経過した画像で出力します。必要な履歴や周波数分解能が不足した場合、または有効なピークがない場合は推定不能を通知します。画像が途切れれば出力も止まり、一定間隔の補間や欠損期間の出力は行いません。

波形はCgの1次ハイパスと1次ローパスを直列に適用します。カットオフは呼吸数の下限・上限設定をHzに換算した値（既定0.1〜0.5 Hz）です。初回出力は0で、起動直後や再開後は過渡応答があります。タイムスタンプが逆行・重複した場合や、`windowSeconds`を超える間隔が空いた場合は履歴とフィルターをリセットします。画像に時刻がない場合は`defaultFrameRateHertz`を使います。

## 詳細設定と互換性

既存設定の`regionScale`（既定0.55）、`minimumSampleCount`（90）、`windowSeconds`（20秒）、`minimumBreathRateBpm`（6）、`maximumBreathRateBpm`（30）、`defaultFrameRateHertz`（30 Hz）は維持されます。出力選択は`outputMode`に`rate-json`、`rate-stream`、`waveform`を保存し、未指定は`rate-stream`です。

旧BreathImageの型IDとStreamポートIDは変更していないため既存Flowを読み込めます。既定名`BreathImage`は読み込み時に`Image2Breath`へ更新され、別のカスタム名は保持されます。旧ノードは画像ごとに呼吸数を出力していましたが、統合後は5秒ごとの出力に変わります。既存の接続先で更新頻度を確認してください。
