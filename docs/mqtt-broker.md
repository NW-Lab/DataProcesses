# MqttBroker

MqttBrokerはFlowの実行中に起動するテスト用MQTTブローカーです。既定のTCPポートは1883で、Arduinoなどネットワーク上の機器から接続できます。Inspectorの「このPCからの接続のみに制限」でローカル接続だけに切り替えられます。

**認証とTLSはありません。信頼できるネットワークでのみ使用し、インターネットに公開しないでください。** 接続・通信エラーやポート競合はFlowに通知されます。Flow停止時にブローカーを終了します。

受信メッセージはMQTTクライアントに中継されるとともに、デバッグ用JSON Messageとして出力されます。`topic`は受信したMQTT topic、`payload`は`clientId`、`content`、`encoding`、`qos`、`retain`を含みます。UTF-8は文字列、それ以外のバイト列はBase64で表現します。Payload Outputに接続するとDashboardで確認できます。

詳細は[Blockリファレンス](../src/DataProcesses.Nodes.BuiltIn/Blocks/MqttBroker/README.md)を参照してください。
