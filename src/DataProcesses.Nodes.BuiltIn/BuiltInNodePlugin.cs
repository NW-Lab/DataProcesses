using DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.BleNotify;
using DataProcesses.Nodes.BuiltIn.Blocks.BleOut;
using DataProcesses.Nodes.BuiltIn.Blocks.AudioOutFS;
using DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.CdTimeResolvedMethodTS;
using DataProcesses.Nodes.BuiltIn.Blocks.FastFourierTransform;
using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;
using DataProcesses.Nodes.BuiltIn.Blocks.FftFS;
using DataProcesses.Nodes.BuiltIn.Blocks.FilterTS;
using DataProcesses.Nodes.BuiltIn.Blocks.FilterFS;
using DataProcesses.Nodes.BuiltIn.Blocks.WaveFrequencyFilter;
using DataProcesses.Nodes.BuiltIn.Blocks.WaveMovingAverage;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateImage;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;
using DataProcesses.Nodes.BuiltIn.Blocks.FpsMeasurement;
using DataProcesses.Nodes.BuiltIn.Blocks.HumansImage;
using DataProcesses.Nodes.BuiltIn.Blocks.HeatmapOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MovingAverage;
using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.MicInputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttIn;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttOut;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttBroker;
using DataProcesses.Nodes.BuiltIn.Blocks.UVCameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.PayloadOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.PythonOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.CsvInput;
using DataProcesses.Nodes.BuiltIn.Blocks.CsvOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputVector;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialOut;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartTS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartFS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartVector;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputVector;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalTS;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalFS;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalImg;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalVec;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.Trigger;
using DataProcesses.Plugin.Abstractions;
using DataProcesses.Nodes.BuiltIn.SerialConnections;

namespace DataProcesses.Nodes.BuiltIn;

/// <summary>
/// Exposes the set of Blocks distributed with the application.
/// </summary>
public sealed class BuiltInNodePlugin : INodePlugin
{
    private readonly IReadOnlyCollection<INodeFactory> factories;

    public BuiltInNodePlugin()
    {
        var connections = new SerialConnectionPool();
        factories =
        [
        new CsvInputNodeFactory(),
        new SerialInputNodeFactory(connections),
        new SerialOutNodeFactory(connections),
        new BleInputNodeFactory(),
        new BleNotifyNodeFactory(),
        new BleOutNodeFactory(),
        new CameraInputImageNodeFactory(),
        new MovieInputImageNodeFactory(),
        new UVCameraInputImageNodeFactory(),
        new MicInputFSNodeFactory(),
        new AudioOutFSNodeFactory(),
            new MqttInNodeFactory(),
            new MqttOutNodeFactory(),
            new MqttBrokerNodeFactory(),
        new TestSignalOutputNodeFactory(),
        new TriggerNodeFactory(),
        new WaveFrequencyFilterNodeFactory(),
        new WaveMovingAverageNodeFactory(),
        new FftTSNodeFactory(),
        new WaveletNodeFactory(),
        new CdTimeResolvedMethodTSNodeFactory(),
        new HeartRateTSNodeFactory(),
        new HeartRateImageNodeFactory(),
        new HumansImageNodeFactory(),
        new FpsMeasurementNodeFactory(),
        new Image2BreathNodeFactory(),
        new Wave2BreathNodeFactory(),
        new TextOutputNodeFactory(),
        new TextFileOutputNodeFactory(),
        new HeatmapOutputNodeFactory(),
        new ChartOutputNodeFactory(),
        new ImageOutputNodeFactory(),
        new ImageFileOutputNodeFactory(),
        new MovieFileOutputNodeFactory(),
        new PythonOutputNodeFactory(),
        new PayloadOutputNodeFactory(),
        new CsvOutputNodeFactory(),
        ];
    }

    /// <summary>
    /// Maps retired built-in type IDs found in saved Flows to their current type IDs.
    /// </summary>
    public static IReadOnlyDictionary<string, string> LegacyTypeIdAliases { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [HeartRateTSBlock.LegacyTypeId] = HeartRateTSBlock.TypeId,
            [HeartRateImageBlock.LegacyTypeId] = HeartRateImageBlock.TypeId,
            [BleInputBlock.LegacyTimeSeriesTypeId] = BleInputBlock.TypeId,
            [BleInputBlock.LegacyFixedRateTypeId] = BleInputBlock.TypeId,
            [BleInputBlock.LegacyVectorTypeId] = BleInputBlock.TypeId,
            [StreamOutputFSBlock.TypeId] = TextOutputBlock.TypeId,
            [StreamOutputVectorBlock.TypeId] = TextOutputBlock.TypeId,
            [StreamChartFSBlock.TypeId] = ChartOutputBlock.TypeId,
            [SerialInputBlock.LegacyVectorTypeId] = SerialInputBlock.TypeId,
            [TestSignalOutputBlock.LegacyFixedRateTypeId] = TestSignalOutputBlock.TypeId,
            [TestSignalOutputBlock.LegacyVectorTypeId] = TestSignalOutputBlock.TypeId,
            [TestSignalOutputBlock.LegacyImageTypeId] = TestSignalOutputBlock.TypeId,
            [FftTSBlock.LegacySpectrumTypeId] = FftTSBlock.TypeId,
            [FftFSBlock.TypeId] = FftTSBlock.TypeId,
            [WaveFrequencyFilterBlock.LegacyFixedRateTypeId] = WaveFrequencyFilterBlock.TypeId,
        };

    public string Id => "dataprocesses.built-in";

    public string Version => "0.8.0";

    public IReadOnlyCollection<INodeFactory> NodeFactories => factories;
}
