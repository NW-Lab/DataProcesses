# BleNotify

BleNotifyはBleInと別のBLE通知受信ノードです。Inspectorでデバイス、サービス、通知キャラクタリスティック、データ形式の設定を行い、接続先でTS、FSまたはVectorを選択します。データの形式と設定は[BleIn](ble-in.md)と同じです。

既定ではFlow開始時に受信を開始します。Inspectorで自動開始を無効にできます。Payload入力にJSON Messageを送り、`{"command":"Stop"}`で通知を解除し、`{"command":"Start"}`で再接続・再開します。繰り返しのStart／Stopは安全です。再開時はデコードと時刻の状態を初期化します。Flow停止時に受信も終了します。実際のBLE接続は現在Windowsで利用できます。

詳細は[Blockリファレンス](../src/DataProcesses.Nodes.BuiltIn/Blocks/BleNotify/README.md)を参照してください。
