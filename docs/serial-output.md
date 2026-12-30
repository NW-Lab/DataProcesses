# SerialOut

SerialOutはシリアル機器にUTF-8の改行区切りで送信します。Inspectorでポートとボーレートを指定します。同じポートを指定したSerialIn／SerialOutは接続を共有し、複数SerialInに受信行を配信します。ボーレートが異なる場合はエラーです。

| 入力 | 送信形式 |
|---|---|
| TS、FS | サンプルごとにCSV行。Inspectorで先頭サンプル基準の相対ミリ秒を付けるか、時刻なしにするか選択 |
| Vector、Matrix | それぞれ`[1,2]`、`[[1,2],[3,4]]`のJSON配列 |
| JSON Message | `topic`、`payload`、`timestamp`、任意の`correlationId`を含むJSON行 |

複数形式を出力できる接続元ではInspectorで受信形式を選択します。画像は接続できません。数値はカルチャに依存しない形式で、非有限値はエラーです。ポートの書き込みエラーはFlowに通知されます。

詳細は[Blockリファレンス](../src/DataProcesses.Nodes.BuiltIn/Blocks/SerialOut/README.md)を参照してください。
