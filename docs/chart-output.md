# ChartOutput

ChartOutputはTSまたは固定レートFSの数値をDashboardの折れ線グラフに表示します。
Vectorは別のHeatmapOutputを使います。ノード間ではCSV文字列ではなくFast Streamの
数値フレームを転送します。

## 接続

- CsvInputでは各列の出力をChartOutputの`Series 1`から別々に接続します。
  最大16系列です。`millis,value`フレームは時刻ではなく`value`を描画します。
- FSは`Series 1`に1つ接続し、そのフレーム内の最大16チャンネルを表示します。
  各フレームに正のサンプルレートが必要です。
- 1つのChartOutputにTSとFSを混在させることはできません。各入力の接続元は1つです。
  複数チャンネルのTSフレームは、接続した入力番号から連続する系列を使用するため、
  他の入力と系列が重なる場合はエラーになります。
- BLEなど複数形式に対応する接続元を`Series 1`に接続するときはInspectorでTSまたはFSを
  選択します。固定形式の接続元は自動判別します。

## 表示

Inspectorのチェックボックスで接続済みまたは受信済みの系列を選択します。
「Dashboardでも系列を選択可能にする」を有効にすると、Dashboardにも同じ選択肢が現れます。
系列の色見本はチェックボックスの横に表示します。設定はFlowに保存されます。
Dashboard表示の有効・無効は共通のDashboard設定で変更できます。

表示時間幅の既定値は5000ミリ秒です。既存の`timeAlignmentMode`設定も保持します。
履歴は系列ごとに最大4096点、1フレームから最大512点に間引きます。描画更新は
DashboardのFPS設定に従いますが、履歴の収集はその更新頻度とは独立しています。
非有限数や不正なタイミングのフレームはエラーになります。

## 既存Flow

StreamChartTSの型IDと`stream-1`〜`stream-4`接続はそのまま使えます。
StreamChartFSは読込時にChartOutputへ移行し、旧`input`への接続を`stream-1`に変換します。
旧設定を保持し、StreamChartTSのカスタム系列名も表示します。次回保存時に統合後の型IDを記録します。
