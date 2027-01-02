# DataProcesses 初期仕様案

**文書種別:** OSSプロジェクト初期仕様（Discussion Draft）  
**作成者:** Manus AI  
**対象:** DataProcesses v0.1 MVP

## 1. 結論

ご提案の方向性は妥当です。特に、**フロー編集画面とダッシュボードを分離し、ノードをプラグインで追加できる構成**は、テスト信号からフィルター、FFT、表示、外部連携までを段階的に育てる製品に適しています。

リポジトリ名は **`DataProcesses`** で開始して問題ありません。OSSとして公開する場合は **Public repository** とし、ライセンス、コントリビューション手順、プラグインSDKを早い段階から明示します。ただし、英語としては「処理群」という広い意味になるため、製品の説明文には **“Visual data-processing and signal-analysis flow editor”** のような副題を付けることを推奨します。

MVPでは、処理エンジンとGUIをC#で実装し、Windowsを第一対象とします。ただし、将来のmacOS対応を考慮して、UIは **Avalonia UI** を第一候補とします。Avaloniaは共通のコアプロジェクトをWindows、macOS、Linux向けデスクトップで共有できる構成を公式に案内しています。[1]

> **推奨方針:** 「Windows専用として速く作る」のではなく、**Windowsを最初の配布対象にしながら、コード構造は最初からクロスプラットフォームにする**。

## 2. プロジェクトの目的

DataProcessesは、計測データや時系列データを、視覚的なノード接続によって生成、変換、解析、可視化、外部出力できるデスクトップアプリケーションです。利用者はプログラムを書かなくても基本処理を構成でき、開発者は独自ノードを追加できます。

最初の用途はテスト信号処理ですが、将来的には生体信号、センサーデータ、ファイル入力、デバイス入力、ネットワーク入出力、Python解析などへ拡張できる設計とします。

| 項目 | 初期方針 |
|---|---|
| リポジトリ | `DataProcesses` |
| 公開形態 | GitHub Public repository |
| ライセンス候補 | Apache-2.0を第一候補、MITを第二候補 |
| 第一対象OS | Windows 10/11 |
| 将来対象OS | macOS、必要に応じてLinux |
| コア言語 | C# / .NET |
| GUI候補 | Avalonia UI |
| 初期UI言語 | 日本語・英語 |
| 拡張方式 | .NETプラグイン、および将来のプロセス間連携SDK |
| 保存形式 | JSONベースのバージョン付きプロジェクト形式 |

## 3. 用語整理

現在「設定画面」と呼んでいる画面は、一般的な設定ダイアログと混同しやすいため、製品内では **フローエディター（Flow Editor）** と呼ぶことを推奨します。アプリ全体の環境設定は別途 **アプリ設定（Preferences）** とします。

| 用語 | 定義 |
|---|---|
| プロジェクト | 複数のフロー、ダッシュボード、プラグイン参照、実行設定をまとめる保存単位 |
| フロー | ノードと接続線で表現されるデータ処理定義 |
| ノード | 入力、処理、解析、表示、出力のいずれかを担当する拡張可能なブロック |
| ポート | ノード間でデータを受け渡す型付き入出力点 |
| ダッシュボード | 実行中データを表示・操作する画面 |
| ウィジェット | グラフ、数値、状態、操作ボタンなど、ダッシュボード上の部品 |
| Python出力ノード | データを外部Pythonプロセスへ渡すノード |
| Pythonコード出力 | フローをPythonコードとして生成する将来機能。Python出力ノードとは別機能 |

## 4. 画面構成

アプリケーションは、**プロジェクト管理、フロー編集、ダッシュボード、実行監視、アプリ設定**の五領域で構成します。一つのプロジェクトに複数のフローと複数のダッシュボードを保持できるようにします。

| 画面 | 主な役割 | MVP |
|---|---|---|
| ホーム／プロジェクト選択 | 新規作成、最近使ったプロジェクト、ファイルを開く | 必須 |
| フローエディター | ノード配置、接続、プロパティ編集、検証、実行 | 必須 |
| ダッシュボードエディター | ウィジェット配置、サイズ変更、データ割り当て | 必須 |
| ダッシュボード表示 | 実行データの監視、開始・停止、簡易操作 | 必須 |
| 実行ログ／診断 | エラー、警告、ノード状態、処理時間の確認 | 必須 |
| プラグイン管理 | インストール済みプラグインの確認、有効化 | MVPでは読み込みのみ |
| アプリ設定 | 言語、テーマ、既定保存先、ログ設定 | 必須 |

### 4.1 フローエディターのレイアウト

画面左側にノードパレット、中央に無限キャンバス、右側に選択ノードのプロパティ、下部にログと検証結果を配置します。上部には保存、Undo/Redo、検証、実行、停止、ズーム操作を置きます。

ノードはノードパレットからキャンバスへドラッグ＆ドロップして配置します。パレット項目を選択しただけの状態でキャンバスをクリックしても、新しいノードは作成しません。キャンバス上の既存ノードはドラッグで移動します。

ノードパレットは、原則として各Blockの`NodeType`でグループ化します。順序は`DEBUG`、`INPUT`、`OUTPUT`、`Communication`、`Basic Process`、`Image Analysis`、`Biological Analysis`です。`INPUT`には`Basic Input`（Trigger、TestSignal）、`Audio Input`（MicIn）、`Visual Input`（CameraIn、UVCameraIn）、`File Input`（CsvIn、MovieIn）を順に表示します。`OUTPUT`には`Dashboard`（TextOut、ChartOut、ImageOut）、`Audio Output`（AudioOut）、`FileOutput`（TextFileOut、CsvOut、ImageFileOut、MovieFileOut）、`Other`（PythonOut）を順に表示します。その他の入力・出力Blockも元のカテゴリーに表示します。`Communication`には`Serial`（SerialIn、SerialOut）、`BLE`（BleIn、BleNotify、BleOut）、`MQTT`（MqttBroker、MqttIn、MqttOut）の順に配置します。HeatmapOutputは`Basic Process`の`Signal Analysis`に表示します。`Image Analysis`にはサブグループを設けず、Image2FaceCount、FpsMeasurementを順に表示します。`Biological Analysis`にもサブグループを設けず、Image2Breath、Wave2Breath、Image2HeartRate、Wave2HeartRateを順に表示します。これらの分類は表示のみの変更で、ノード契約と既存Flowは変更しません。既存Flowの旧標準名だけを新名称に移行し、type ID、ポート、設定、接続とカスタム名を保持します。

パレットにデータ系統・スキーマによる絞り込みは設けず、各Blockの入力・出力ポート表示で対応データを確認します。パレット項目とキャンバス上のBlockには情報ボタンを置き、Blockの説明と各入力・出力ポートのデータ系統、詳細スキーマ、用途を表示します。接続先の入力ポートが許容するスキーマに応じて、柔軟な出力ポートのスキーマを選択します。Fast StreamのTS、FS、Vectorなどの型安全性と接続検証は維持します。

パレットの簡潔表示では、ノード名を上段、入出力の概要を下段に表示します。名前が長い場合は折り返します。情報表示にはノード種別名を明記します。

BleInは一つのBlockとして表示し、受信側の入力スキーマに合わせてTS、FS、またはNumeric Vectorの通知処理を選択します。Flow自体をデータ系統別に分類・表示することはしません。

複数フローはタブまたはプロジェクトツリーで切り替えます。MVPでは、利用者が同時に編集できるのは一つのアクティブフローとし、複数フローの並列実行は将来機能にします。

### 4.2 ダッシュボードの構造

ダッシュボードは複数作成でき、各ダッシュボードにグリッド形式でウィジェットを配置します。表示ウィジェットはフローノードの出力ポートを参照します。これにより、処理ロジックと表示レイアウトを分離できます。

MVPでは時系列グラフを実装し、将来は数値表示、FFTスペクトル、X-Yグラフ、ゲージ、テーブル、イベントログ、開始・停止ボタンを追加します。ウィジェットの表示内容は文字列に固定せず、`contentKind`と構造化された表示データを持つ形で保存します。

## 5. MVPノードと初期実装状況

Node-REDは、パレットへノードを追加することを主要な拡張方法とし、各ノードを明確で単純な目的に限定する設計指針を示しています。[2] DataProcessesもこの考え方を採用し、巨大な万能ノードではなく、小さな責務のノードを接続します。

現在のpre-alpha実装では、次の表に示す Block 群を`BuiltInNodePlugin`へ登録し、各Blockのポート契約と基本動作をテストしています。表中の「今後のMVP拡張」は製品仕様として維持する目標であり、現時点で実装済みであることを意味しません。

| ノード | NodeType | 入力 | 出力 | 現在のpre-alpha実装 | 今後のMVP拡張 |
|---|---|---|---|---|---|
| Test Signal | `INPUT` | Payload（内部契約名: JSON Message）（任意） | `FastStreamFrame`、Payload（内部契約名: JSON Message） | 開始時に、設定された有効状態をPayloadで出力し、有効な場合は1 kHz・256サンプルの正弦波または矩形波フレームを1件出力する。Payload入力で`isEnabled`、`waveType`、`frequency`、`amplitude`を更新でき、既定では入力PayloadをそのままPayload出力へ通過させる。 | ホワイトノイズ、チャンネル数・ブロック長の設定、連続生成。 |
| Test Signal (FS) | `INPUT` | なし | `FastStreamFrame` | 設定された正弦波または矩形波を256サンプル生成し、`SampleRateHertz`に整数サンプルレート（既定44.1 kHz）を設定する。Peak強度と周波数もInspectorで設定できる。 | 複数波形、複数チャンネル、連続生成。 |
| MicIn | `INPUT` | なし | `FastStreamFrame` | Windows既定録音デバイスから4096サンプルを収録し、設定HzとStereoまたはLeft/Right選択に応じたチャンネルで出力する。Monoデバイスは1チャンネルで出力する。 | デバイス選択、ホットスワップ、複数デバイス同期。 |
| Wave2Audio | `OUTPUT` | FSの`FastStreamFrame` | なし | Windows既定再生デバイスへ固定レート音声を出力する。DashboardのMuteは再生のみを一時停止し、録音は継続する。DashboardのRecordボタンでWAV録音を開始/停止し、保存フォルダとprefixはInspectorで設定する。詳細は[Wave2Audio](wave2audio.md)。 | 出力デバイス選択、複数出力、録音形式設定。 |
| MqttIn | `INPUT` | なし | JSON Message (`JsonMessage`) | MQTT brokerを購読し、UTF-8 JSON payloadを`JsonMessage`として出力する。受信topicを`topic`に、JSON本文を`payload`に設定し、実行中は切断後に再接続する。 | WebSocket transport、client証明書、secret store連携。 |
| MqttOut | `OUTPUT` | JSON Message (`JsonMessage`) | なし | `payload`のみをUTF-8 JSONでMQTT publishする。Inspector topicが空なら入力messageのtopicを使用し、QoSとretainを選択できる。 | WebSocket transport、client証明書、secret store連携。 |
| MqttBroker | `INPUT` | なし | JSON Message (`JsonMessage`) | 認証なしのテスト用ブローカーを起動し、受信内容をDebug向けに出力する。既定でネットワーク接続可、ローカル限定も選択できる。詳細は[MqttBroker](mqtt-broker.md)。 | 認証、TLS。 |
| SerialOut | `OUTPUT` | TS、FS、Vector、Matrix、JSON Message | なし | 同じポートのSerialInと接続を共有し、TS/FSをCSV、Vector/MatrixとJSON MessageをJSON行で送信する。詳細は[SerialOut](serial-output.md)。 | 画像。 |
| BleNotify | `INPUT` | JSON Message（任意） | TS、FSまたはVector | PayloadのStart/StopでBLE通知の受信を制御する。詳細は[BleNotify](ble-notify.md)。 | Windows以外でのBLE接続。 |
| BleOut | `OUTPUT` | TS、FS、Vector、Matrix、JSON Message | なし | BLE UART形式の書き込み特性へUTF-8行を送信する。詳細は[BleOut](ble-out.md)。 | Windows以外でのBLE接続、UART形式以外の特性。 |
| ChartOutput | `OUTPUT` | TSまたはFSの`FastStreamFrame` | なし | 最大16系列をDashboardへ描画する。TSとFSは混在不可。 | 表示時間幅、Inspectorでの系列選択、任意のDashboard系列選択。 |
| Low-pass Filter | `Basic Process` | `FastStreamFrame` | `FastStreamFrame` | チャンネルごとに状態を保持する一次平滑化（固定係数0.25）を適用する。 | カットオフ・次数設定、High-passを含む追加フィルター。 |
| WaveFrequencyFilter | `Basic Process` | TSまたはFSの`FastStreamFrame` | 入力と同じ形式 | 旧FilterTSとFilterFSを統合し、LPF、HPF、バンドパス、バンド阻止、ノッチを選択できる。詳細は[波形フィルター](wave-filters.md)。 | 係数設計方式の選択。 |
| WaveMovingAverage | `Basic Process` | TSまたはFSの`FastStreamFrame` | 入力と同じ形式 | サンプル数または時間幅の窓で移動平均する。詳細は[波形フィルター](wave-filters.md)。 | より多様な平滑化方式。 |
| FFT | `Basic Process` | Wave、FS、1次元または2次元数値 | Vector、SpectrumまたはMatrix | Waveの点数と時刻処理を選択でき、旧FFT、FFT_TS、FFT_FSを統合する。FSはフレーム単位で正確なサンプルレートを保持する。詳細は[FFT](fft.md)。 | 窓関数、オーバーラップ、アンチエイリアスフィルター。 |
| Wavelet | `Basic Process` | Wave、FS、1次元または2次元数値 | VectorまたはMatrix | Haar離散ウェーブレット変換を行う。FSはフレーム単位で先頭チャンネルを変換する。詳細は[Wavelet](wavelet.md)。 | 逆変換、サンプルレートなどの係数メタデータ。 |
| Image2FaceCount | `Image Analysis` | `ImageFrame` | TS | 肌色の顔らしい領域数を画像ごとに出力する。詳細は[Image2FaceCount](image2facecount.md)。 | 精度は未検証であり、実際の顔数を保証しない。 |
| FpsMeasurement | `Image Analysis` | `ImageFrame` | TS | 画像フレームの到着レート（直近1秒平均のFPS。1秒以内に前の画像がない場合は前の画像との間隔から計算）を画像ごとに出力する。詳細は[FpsMeasurement](fps-measurement.md)。 | 最初の1フレームでは出力しない。Dashboardの再描画レートではない。 |
| Image2Breath | `Basic Process` | `ImageFrame` | JSON MessageまたはTS | 画像中央のCg色変化から実験的に呼吸を推定し、5秒ごとの呼吸数または画像ごとの帯域制限波形を選択できる。詳細は[Image2Breath](image2breath.md)。 | 推定精度は未検証であり医療診断には使用しない。 |
| Wave2Breath | `Basic Process` | TS | JSON MessageまたはTS | 呼吸に関連する波形から実験的に呼吸数を推定し、5秒ごとのJSONまたはStream出力を選択できる。詳細は[Wave2Breath](wave2breath.md)。 | 推定精度は未検証であり医療診断には使用しない。 |
| Wave2HeartRate / Image2HeartRate | `Basic Process` | TS / Image | JSON MessageまたはTS | 心拍数を実験的に推定し、5秒ごとのJSONまたはStreamを選択できる。ImageはPOS脈波も選択可能。詳細は[心拍数](heart-rate.md)。 | 精度は未検証であり医療診断には使用しない。 |
| TextOutput | `Debug` | TS、FS、Vector、任意のPayload | なし | 数値フレームの現在値をDashboardに上書き表示する（InspectorのDebugモードでは受信フレームのログ）。開始・停止、フレーム数と時間の上限を設定できる。旧StreamOutput系を統合する。 | Dashboardは表示用のデータ量と更新頻度を制限する。 |
| TextFileOutput | `Output` | TS、FS、Vector、任意のPayload | なし | 数値フレームをUTF-8テキストへ追記または新規保存し、開始・停止、フレーム数と時間の上限を設定できる。 | 新規モードは既存ファイルを上書きする。 |
| HeatmapOutput | `Output` | `NumericVectorFrame` | `ImageFrame` | ベクトルの時間変化をDashboardにヒートマップ表示し、入力ごとにRGB24画像を出力する。 | 画像出力の履歴は1回のFlowRunner実行に限定される。長時間・高レート実行時は出力画像の蓄積に注意。 |
| ImageDisplay | `OUTPUT` | ImageFrame | なし | 2次元画像の最新フレームをDashboardにプレビュー表示する。別ウィンドウは開かない。 | 画像プレビュー、ヒートマップ、ROI表示。 |
| Image File Output | `Output` | ImageFrame、任意のPayload（内部契約名: JSON Message） | なし | OpenCV `imwrite`で画像を連番保存するか、明示設定により単一ファイルへ上書き保存する。パスと書き込みモードはInspectorまたはPayloadで設定する。 | 対応画像形式はOpenCVビルドに依存する。 |
| Movie File Output | `Output` | ImageFrame、任意のPayload（内部契約名: JSON Message） | なし | OpenCV `VideoWriter`で動画を記録する。InspectorでFlow開始時の自動開始を選択でき、PayloadのStart/Stopでも制御できる。 | コーデック／コンテナ対応はOpenCVビルドに依存し、録画中のフレーム寸法変更は不可。 |
| Python Output | `OUTPUT` | `FastStreamFrame`またはPayload（内部契約名: JSON Message） | Payload（内部契約名: JSON Message）による状態 | 入力系統を検証し、受信記録と`deferred`状態メッセージを出力する。Pythonプロセスは起動しない。 | 実行環境、スクリプト、タイムアウト、送信方式、Pythonワーカーとの実通信。 |
| CSV Output | `Output` | `FastStreamFrame` | なし | Fast Stream入力をCSVファイルへ追記/新規保存する。 | ローテーション、時刻形式、複数バインディング制御。 |

BleInputFSはBLE GATT通知をFast Streamへ変換する入力Blockです。InspectorでCSV（`millis,data1,...`）／ヘッダーなしバイナリ、サンプリング周波数、チャンネル数、数値型（Int16／Int32／Float32／Float64）、バイト順序と接続先を設定できます。CSVはデバイス相対時刻を保持し、時刻の不連続でフレームを分割します。バイナリはサンプルごとのチャンネル順で受信し、設定周波数から時刻を算出します。詳細は[BleInputFS](../src/DataProcesses.Nodes.BuiltIn/Blocks/BleInputFS/README.md)を参照してください。既存BlockおよびAdd-in公開契約の変更はありません。

## 6. ブロック間データモデル

ブロック間通信は、**高速ストリーム（Fast Stream）**と**Payload（内部契約名: JSON Message）**の二系統に分けます。この分離により、連続サンプルを効率よく処理する経路と、設定、イベント、コマンド、結果などを柔軟に扱う経路を明確にできます。本仕様では、利用者向け表記をPayload、契約ファミリー名をJSON Message、コード上の型名を`JsonMessage`として使い分けます。

| 系統 | 主用途 | 内部表現 | 代表例 |
|---|---|---|---|
| Fast Stream | 高頻度の連続数値データ | 型付きバイナリ／メモリ上の数値配列 | 波形、センサー値、FFT入力 |
| Payload（内部契約名: JSON Message） | 低頻度のイベント、制御、可変構造データ | UTF-8 JSON payload | 開始通知、検出イベント、設定変更、解析結果 |

一つのBlockは、複数のFast Stream入力、複数のPayload入力、複数のFast Stream出力、複数のPayload出力を持てます。接続は出力ポートから入力ポートへ向かい、一つの出力ポートから複数の下流Blockへ分岐できます。

2026-08-08時点の実装では、`PortDataKind`（`FastStream` / `JsonMessage`）に加えて、詳細互換性として`PortDataSchema`を導入しています。`TimeSeries1D`、`FixedRateTimeSeries1D`、`Spectrum1D`、`NumericVector1D`、`NumericMatrix2D`、`Image2D`、`JsonEnvelope`を用いて接続互換性を判定します。`Unspecified`は後方互換・移行用途として許可します。

時系列は次の2種類を区別します（ADR 0005）。両者は相互に接続できず、変換には明示的なBlockが必要です。

| 略称 | スキーマ | 意味 | 代表例 |
|---|---|---|---|
| TS | `TimeSeries1D` | Time Series。送信元タイムスタンプまたは公称サンプル周期で時刻付けされる時系列。`SampleRateHertz`は任意。 | Arduino等の`millis,data`シリアル/BLE入力、SerialIn、WaveFrequencyFilter |
| FS | `FixedRateTimeSeries1D` | Fast Speed Time Series。整数Hzの固定サンプルレートを持つ高速時系列。全フレームで`SampleRateHertz`必須。 | 44.1 kHz音声、Mic Input (FS)、WaveFrequencyFilter |

Block名の接尾辞`TS`/`FS`は、主に扱う時系列スキーマを表します。

### 6.1 Fast Stream

高速データをブロック間で毎回CSV文字列へ変換すると、文字列生成、数値変換、区切り文字解析の負荷が発生します。そのため、**CSVはファイル保存、コピー、外部連携などの境界形式**として使用し、アプリ内部では数値配列のまま受け渡します。

規則的なサンプリングでは、全サンプルに時刻を付けず、フレーム先頭時刻とサンプル間隔から各サンプル時刻を計算します。これにより、`millis,data`を各行で渡すよりデータ量を抑えられます。

```text
FastStreamFrame
  StartTimeUnixNanoseconds: long
  SamplePeriodNanoseconds: long
  SampleRateHertz: int?  // optional exact positive integer rate
  ChannelNames: IReadOnlyList<string>
  Samples: IReadOnlyList<ReadOnlyMemory<double>>  // channel-major
  SequenceNumber: long
```

現在公開している`FastStreamFrame`は、音声に限らず、規則的にサンプリングされたセンサー値や波形などの数値データを扱う汎用契約です。`StartTimeUnixNanoseconds`は先頭サンプルの基準時刻、`SamplePeriodNanoseconds`は既存データとの互換用の公称間隔です。固定の整数サンプルレートが分かる入力は、任意項目`SampleRateHertz`にもその値を設定します。設定時はこれを正確なレートとして優先し、サンプル番号`n`の時刻は`StartTimeUnixNanoseconds + floor(n * 1,000,000,000 / SampleRateHertz)`で求めます。たとえば44.1 kHzは`SampleRateHertz: 44100`で表せます。従来のST入力は`millis,data`由来の時刻周期を使い続けられ、`SampleRateHertz`を省略できます。サンプルレートが変わる場合はフレームを区切り、それぞれのレートを設定します。実際の時刻精度は入力デバイスとOSタイマーに依存します。

加えて、1D/2D拡張として以下の契約を導入しています。

```text
NumericVectorFrame
  Name: string
  Values: ReadOnlyMemory<double>
  SequenceNumber: long
  Timestamp: DateTimeOffset?

NumericMatrixFrame
  Name: string
  RowCount: int
  ColumnCount: int
  ValuesRowMajor: ReadOnlyMemory<double>
  SequenceNumber: long
  Timestamp: DateTimeOffset?

ImageFrame
  Name: string
  Width: int
  Height: int
  PixelFormat: Gray8 | Rgb24 | Rgba32
  PixelsInterleaved: ReadOnlyMemory<byte>  // H x W x C
  SequenceNumber: long
  Timestamp: DateTimeOffset?
```

カラー画像は`H x W x C`（interleaved）を1つのデータとして扱います。R/G/Bを別データとして分離する方式は標準契約には採用しません。

`SchemaVersion`、`StreamId`、単位、品質フラグ、メタデータ、不規則サンプリング用の時刻オフセットは、将来の互換性を損なわない形で追加する拡張候補です。現在の最小契約へ暗黙にフィールドを追加するのではなく、必要時にデータ契約と保存形式を明示的に版管理します。

### 6.2 CSV表現

単一チャンネルのCSV入出力は、ご提案の `millis,data` で開始できます。ただし、`millis`が何を基準にするかを固定します。

```csv
millis,data
0,0.0000
1,0.1253
2,0.2487
```

この形式では、`millis`を**フレームまたは記録開始からの相対ミリ秒**とします。絶対時刻が必要なファイルでは、メタデータに開始UTC時刻を記録するか、列名を `timestamp_unix_ms` として意味を明示します。

| 用途 | 推奨CSV形式 |
|---|---|
| 単一チャンネル・相対時刻 | `millis,data` |
| 単一チャンネル・絶対時刻 | `timestamp_unix_ms,data` |
| 複数チャンネル・共通時刻 | `millis,ch1,ch2,...` |
| 不規則時刻または1 ms未満 | `time_ns,data` または十分な桁の秒表現 |

`millis,data`は分かりやすく、1000 Hz以下の表示・保存には使いやすい形式です。ただし、1000 Hzを超えるサンプリングでは複数サンプルが同じミリ秒値になり得るため、内部表現や高精度CSVではナノ秒またはマイクロ秒単位を使用します。

### 6.3 Payload（JSON Message）

JSON系統は、Node-REDに近い `payload` 中心のメッセージモデルとします。ただし、追跡と互換性のために最小限の共通エンベロープを定義します。

```json
{
  "topic": "event/detected",
  "payload": {
    "type": "peak",
    "value": 0.82,
    "channel": "ch1"
  },
  "timestamp": "2026-07-12T12:34:56.789Z",
  "correlationId": "optional-request-id"
}
```

現在公開している`JsonMessage`は、`topic`、任意のJSON値を持つ`payload`、`timestamp`、任意の`correlationId`から成ります。`payload`はJSONのobject、array、string、number、boolean、nullを許可します。将来、保存・相互運用・メッセージ識別に必要になった時点で、`schemaVersion`、`messageId`、`metadata`などを明示的に追加します。秘密情報や巨大なバイナリデータをJSONへ直接埋め込むことは避けます。

### 6.4 ポートの識別

ポートは**色だけに依存せず、形状とラベルを併用**します。色覚特性、モノクロ表示、テーマ変更でも区別できるようにするためです。

| ポート種別 | 推奨色 | 推奨形状 | 短縮表示 |
|---|---|---|---|
| Fast Stream | 青系 | 円 | `S` |
| Payload（内部契約名: JSON Message） | オレンジ系 | ひし形 | `J` |
| 将来の制御専用ポート | 紫系 | 三角形 | `C` |

入力ポートはブロック左側、出力ポートは右側に配置します。マウスオーバー時には、ポート名、データ系統、詳細スキーマ、単位をツールチップ表示します。接続線もポート種別と同じ色・線種を使用し、Fast Streamは青い実線、Payloadはオレンジの破線とします。色だけに依存しないよう、ラベルと線種も必ず併用します。

Blockの情報ボタンはキーボードからも操作でき、説明と入出力ポートの詳細を確認できます。

接続時には系統と詳細スキーマを検査し、Fast StreamとPayloadの直接接続は拒否します。詳細スキーマは、双方が`Unspecified`以外を宣言している場合に完全一致が必要です。両者を変換する場合は、`Stream to Payload`や`Payload to Stream`など、変換内容が明示された専用ブロックを使用します。

キャンバスに置かれたBlockは、共通設定として名前、説明、有効、Dashboard表示、Dashboardサイズを持ちます。有効が`false`の場合、そのBlockは実行されず、データも出力しません。Dashboard表示が有効な場合、最初のDashboardへBlock用ウィジェットを自動追加します。追加位置は既存ウィジェットと重ならない空きグリッドを選択します。Block定義はDashboard表示の初期値とサイズをコードで指定できます。Dashboardウィジェットはタイトルと表示種別付きコンテンツを表示し、元のBlockが無効な場合はタイトルをグレーで表示します。コンテンツはテキスト、時系列グラフ、X-Yグラフ、その他の将来形式を扱えるよう、表示種別と構造化データを分けます。Block固有設定は各Blockの仕様で定義します。Block定義はタイトル、サブタイトル、アイコンを持てます。タイトルとサブタイトルはノードライブラリで表示し、キャンバス上では配置済みBlockの名前のみを表示します。名前が未定義の場合はBlockタイトルを表示します。BlockアイコンはBlockフォルダの`icon.png`を使用し、64 x 64 pxを推奨します。

### 6.5 Spectrumデータ

FFTの結果は高速数値データですが、時間波形とは軸の意味が異なります。MVPではFast Stream系統の派生スキーマとして扱います。

```text
SpectrumFrame
  SourceStartTimeUnixNanoseconds: long
  SourceSamplePeriodNanoseconds: long
  SourceSampleRateHertz: int?  // optional exact source rate
  FrequencyResolutionHertz: double
  ChannelNames: IReadOnlyList<string>
  Magnitudes: IReadOnlyList<ReadOnlyMemory<double>>  // channel-major, one-sided
  SequenceNumber: long
```

現在公開している`SpectrumFrame`は、入力フレームの時刻・サンプル周期・シーケンス番号を引き継ぎ、DCをbin 0とする片側振幅スペクトルをチャンネル主順で保持します。各binの間隔は`FrequencyResolutionHertz`です。`SpectrumFrame`も`PortDataKind.FastStream`として扱いますが、時間波形と詳細スキーマが異なります。ポート外観はFast Streamと同じ青系・円形とし、ツールチップとポートラベルで `TimeSeries` と `Spectrum` を区別します。TimeSeries入力へSpectrumを直接つなぐなど、詳細スキーマが異なる接続は拒否します。

## 7. 実行モデル

MVPのフローは **有向非巡回グラフ（DAG）** とし、循環接続は禁止します。実行前に、未接続の必須ポート、型不一致、循環、無効な設定、存在しないプラグインを検証します。

各ノードは入力フレームを非同期に受け取り、出力フレームを発行します。処理が表示より速い場合にメモリが増え続けないよう、接続キューには上限を設けます。キュー超過時の既定動作は、解析系ではエラー、表示系では古いフレームの破棄とし、方針を接続単位で将来設定可能にします。

Dashboard表示は入力サンプリングやフロー実行とは独立した上限FPSで更新します。Dashboardビューのツールバーで`1, 5, 10, 15, 30, 60 FPS`から選び、既定値は`10 FPS`です。Dashboardへのウィジェット反映はこの周期より頻繁には行わず、周期内に届いたデータは最新状態を表示します。Fast Streamの診断表示は設定FPSに合わせて値を間引きます。この設定は取得レートやノード処理レートを変更しません。

| 実行状態 | 意味 |
|---|---|
| Stopped | 未実行または停止済み |
| Validating | フロー検証中 |
| Starting | ノード初期化中 |
| Running | 実行中 |
| Stopping | 停止処理中 |
| Faulted | 回復不能なエラーで停止 |

## 8. アドイン仕様（将来方針）

利用者向けの用語として、外部から追加される拡張は**アドイン（Add-in）**と呼びます。現在のコード上の`INodePlugin`などの識別子は、既存契約の安定性を優先して当面維持します。詳細な方針と保留事項は[ADR 0003](decisions/0003-future-external-add-ins.md)を参照してください。

将来、外部開発者は公開SDKのインターフェースを実装した.NETアセンブリとしてBlockを提供できるようにします。.NETには`AssemblyLoadContext`と`AssemblyDependencyResolver`を利用して依存関係を分けて読み込む公式例があります。[3] 同時に、Microsoftの資料は信頼できないコードを同一プロセスへ安全に読み込むことはできないと注意しています。[3]

したがって、将来のアドインは二段階の実行モデルを検討します。ただし、MVPおよび現在のプレアルファ段階では、外部アドインの検出・読み込み・配布機構は実装しません。標準Blockは本体リポジトリの`DataProcesses.Nodes.BuiltIn`で管理します。

| 種別 | 実行場所 | 想定用途 | 導入状態 |
|---|---|---|---|
| Managed Add-in | アプリと同一.NETプロセス | 信頼済みC# Block、高速処理 | 将来検討 |
| Worker Add-in | 別プロセス | Python、他言語、障害分離が必要なBlock | 将来検討 |

現在の公開契約は、概念的に次の要素を含みます。

```csharp
public interface INodeDefinition
{
    string TypeId { get; }
    Version ApiVersion { get; }
    NodeMetadata Metadata { get; }
    IReadOnlyList<PortDefinition> Inputs { get; }
    IReadOnlyList<PortDefinition> Outputs { get; }
    INodeRuntime CreateRuntime(NodeConfiguration configuration);
}

public interface INodeRuntime : IAsyncDisposable
{
    Task StartAsync(NodeContext context, CancellationToken cancellationToken);
    Task OnInputAsync(string portId, IDataFrame frame, CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
}
```

将来のアドインでは、マニフェスト（例: `addin.json`）にID、名称、バージョン、対応SDKバージョン、エントリアセンブリ、提供Block一覧、作者、ライセンスを記録することを検討します。正式なスキーマ、配布形式、信頼判断、読み込み方式、互換性ポリシーは未決定です。Block型IDは衝突を避けるため、`org.example.package.block-name`のような逆ドメイン形式を推奨します。

## 9. Python連携

「Pythonへの出力ボード」は、仕様上、次の二つに分離したほうが明確です。

| 機能 | 説明 | 推奨時期 |
|---|---|---|
| Python Outputノード | v0.1では受信検証と状態出力（deferred）まで提供し、v0.2でPythonワーカープロセス実行・実通信を追加する | v0.1〜v0.2 |
| Python Code Export | フロー全体または一部をPythonコード／Notebookへ変換する | v1.0以降 |

v0.1（現pre-alpha）ではPython Outputは受信検証と状態出力（`deferred`）までを対象とし、Pythonプロセスは起動しません。v0.2でPythonコードをアプリ本体へ埋め込まず、**別プロセスとして実行**します。初期プロトコルはJSON Linesによる標準入出力とし、メッセージにはスキーマバージョン、フローID、ノードID、フレーム種別を含めます。大容量データで性能不足が判明した段階で、MessagePack、名前付きパイプ、共有メモリなどへ拡張します。

Python側の例外、終了コード、標準エラー、タイムアウトをノード状態としてGUIへ表示します。Python実行を許可する前には、対象スクリプトと実行環境を利用者に明示します。

## 10. 多言語対応

「マルチ言語」は二つの意味があるため、別々に扱います。

| 観点 | MVP方針 |
|---|---|
| UIの多言語化 | 日本語と英語に対応。文字列をコードへ直接記述せず、リソースファイル化する |
| ノード実装言語 | コアと公式ノードはC#。Pythonなどは別プロセスプロトコルで将来対応する |

プロジェクトファイルには表示言語に依存しないIDを保存し、ノード名や説明は言語リソースから表示します。プラグインも言語別リソースを任意で同梱できる仕様にします。

## 11. 保存形式

一つのプロジェクトは、開発中はディレクトリ形式、配布時は必要に応じて単一アーカイブ形式へ移行できるようにします。

```text
MyProject/
  project.json
  flows/
    acquisition.flow.json
    analysis.flow.json
  dashboards/
    monitor.dashboard.json
  scripts/
    output.py
  assets/
```

すべてのJSON文書に `schemaVersion` を持たせます。ファイルにはノードの位置、設定値、ポート接続、ダッシュボード配置、プラグイン要求バージョンを保存します。実行中の一時データや秘密情報は、原則としてプロジェクトファイルへ保存しません。

## 12. 推奨ソリューション構成

```text
DataProcesses.sln
  src/
    DataProcesses.App                 # Avaloniaアプリの起動点
    DataProcesses.UI                  # Views、ViewModels、エディター
    DataProcesses.Core                # データ型、フロー定義、検証
    DataProcesses.Engine              # スケジューラー、実行、キュー
    DataProcesses.Plugin.Abstractions # 公開プラグイン契約
    DataProcesses.Plugin.Loader       # 検出、読み込み、互換性確認
    DataProcesses.Nodes.Core          # Test Signal、Filter、FFT
    DataProcesses.Dashboard           # DashboardとWidget基盤
    DataProcesses.PythonBridge        # 別プロセス連携
  tests/
    DataProcesses.Core.Tests
    DataProcesses.Engine.Tests
    DataProcesses.Nodes.Tests
    DataProcesses.IntegrationTests
  samples/
    SimpleSignalFlow/
    PluginTemplate/
  docs/
    architecture/
    plugin-development/
```

UIと処理エンジンを分離し、エンジンはGUIなしでテストできるようにします。この分離は、将来のCLI実行、ヘッドレス収集、リモート実行にも有効です。

## 13. MVP受け入れ基準（pre-alpha整合版）

`MVP-08` はADR 0003（外部Add-in読み込みを将来機能とする方針）に合わせて再定義しています。

| ID | 受け入れ基準 | pre-alpha実装状況 |
|---|---|---|
| MVP-01 | Windowsでアプリを起動し、新規プロジェクトを作成・保存・再読込できる | 実装済み |
| MVP-02 | `BuiltInNodePlugin` に登録された標準Block（Test Signal、Low-pass Filter、FFT、Stream Output、Payload Output、Python Output、CSV Input、CSV Output、Trigger、Numeric Vector Output、ImageDisplay）をキャンバスへ配置できる | 実装済み |
| MVP-03 | Fast StreamとPayloadを色・ラベル・線種で識別でき、型不一致、詳細スキーマ不一致、循環接続を拒否できる | 実装済み |
| MVP-04 | `Test Signal → Low-pass Filter → Stream Output` を開始・停止できる | 実装済み |
| MVP-05 | `Test Signal → FFT` の出力を診断Block（Stream Output / Numeric Vector Output）で確認できる | 実装済み |
| MVP-06 | 複数フローと複数ダッシュボードを一つのプロジェクトへ保存できる | 実装済み |
| MVP-07 | ノードエラーがアプリ全体のクラッシュではなく、ノード状態とログに反映される | 実装済み |
| MVP-08 | 外部Add-inの検出・動的読み込みは行わず、標準Blockを明示登録で提供できる（外部Add-inは将来機能） | 実装済み |
| MVP-09 | UIを日本語と英語で切り替えられる | 未実装 |
| MVP-10 | コア処理、保存互換性、主要Blockに自動テストがある | 実装済み |

## 14. リリース段階

| 段階 | 内容 |
|---|---|
| v0.1 Foundation | プロジェクト保存、フローGUI、実行エンジン、標準Block（BuiltInNodePlugin登録群）、時系列表示、ログ、Python Outputのdeferred状態出力 |
| v0.2 Extensibility | プラグインSDK安定化、Python Worker実行、プラグインテンプレート、プラグイン管理 |
| v0.3 Dashboard | 複数ウィジェット、FFT表示、レイアウト編集、操作系ウィジェット |
| v0.4 Cross-platform | macOSビルド、パッケージング、OS差異の整理 |
| v1.0 Stable | 保存形式とプラグインAPIの互換性方針、文書化、サンプル、署名済みリリース |

## 15. OSS運営方針

リポジトリ公開時には、`README.md`、`LICENSE`、`CONTRIBUTING.md`、`CODE_OF_CONDUCT.md`、`SECURITY.md`、Issue／Pull Requestテンプレートを用意します。ライセンスは、企業利用とプラグイン開発を促進しつつ特許条項も明示できる **Apache-2.0** を第一候補とします。ただし、より短く単純な条件を優先する場合はMITも適切です。最終決定は、採用予定の依存ライブラリのライセンス確認後に行います。

API安定性は、アプリ本体とプラグインSDKで分けます。v0.x期間中はアプリ内部APIを変更可能とし、公開SDKには互換性レベルと廃止予定を明記します。

## 16. 現時点で決定してよい事項

| 項目 | 推奨決定 |
|---|---|
| リポジトリ名 | `DataProcesses` |
| 公開設定 | Public |
| コア言語 | C# |
| UI | Avalonia UI |
| 初期OS | Windows |
| 将来OS | macOS |
| プロジェクト構造 | 1プロジェクトに複数フロー・複数ダッシュボード |
| 初期ノード | Test Signal、Filter、FFT、Stream Output |
| 拡張方式 | C#プラグイン＋将来の別プロセスWorker |
| UI言語 | 日本語・英語を初期から設計対象にする |
| フロー制約 | MVPはDAG、循環禁止 |
| ブロック間通信 | Fast StreamとPayload（内部契約名: JSON Message）の二系統 |
| 高速データ内部形式 | 型付き数値配列。CSVは保存・外部連携境界で使用 |
| ポート識別 | 色＋形状＋短縮ラベル＋線種を併用 |

## 17. 次に決めるべき事項

実装開始前に、次の五点だけは合意が必要です。

1. Python Outputをv0.1へ含めるか、v0.2へ送るか。
2. Filterの初期方式をButterworth IIRに固定するか、FIRも含めるか。
3. FFT表示ウィジェットをv0.1に含めるか。FFTノードだけでは結果確認がしにくいため、簡易スペクトル表示はv0.1へ含めることを推奨します。
4. プロジェクト保存をディレクトリ形式にするか、単一ファイル形式にするか。開発初期はGit差分を確認しやすいディレクトリ＋JSON形式を推奨します。
5. OSSライセンスをApache-2.0にするかMITにするか。

以上を前提とすれば、要件は十分に一貫しており、v0.1の設計・実装へ進めます。

## References

[1]: https://docs.avaloniaui.net/docs/app-development/cross-platform-solution-setup "Avalonia Docs — Setting up a cross-platform solution"
[2]: https://nodered.org/docs/creating-nodes/ "Node-RED Documentation — Creating Nodes"
[3]: https://learn.microsoft.com/en-us/dotnet/core/tutorials/creating-app-with-plugin-support "Microsoft Learn — Create a .NET application with plugins"
