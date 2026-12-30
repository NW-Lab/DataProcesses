# BleOut

BleOutはBLEデバイスの書き込み可能なGATT特性にUTF-8の行を送ります。Inspectorでデバイス、サービスUUID、書き込み特性UUIDを指定します。既定のUUIDはNordic UARTのサービスとRX特性です。

- **Data入力**: TS/FSは1サンプル1行のCSV、Vector/MatrixはJSON配列です。TS/FSは最初のサンプルからの相対ミリ秒を付けるか、時刻列を省略できます。可変形式の送信元にはInspectorの入力形式を選択してください。
- **JSON Message入力**: `topic`、`payload`、`timestamp`、任意の`correlationId`を含むエンベロープ全体をJSON行として送ります。

データは最大20バイトずつ順番に書き込まれるため、受信側にはバイト列を結合し、改行で行を組み立てる処理が必要です。書き込み失敗やキャンセルでは行の一部だけが届く場合があります。自動再送はしません。1回のGATT書き込みが1つのバイナリ命令を意味する機器には使用できません。

BLE接続は現在Windowsのみ対応です。BleInやBleNotifyと同じデバイスを選択できますが、同時使用は機器とWindowsのBLEスタックに依存します。
