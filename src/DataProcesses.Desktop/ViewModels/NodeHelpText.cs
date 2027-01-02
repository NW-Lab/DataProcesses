using System.Globalization;
using System.Resources;
using System.Text;

using DataProcesses.Desktop.Resources;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.BleNotify;
using DataProcesses.Nodes.BuiltIn.Blocks.BleOut;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialOut;
using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.CsvInput;
using DataProcesses.Nodes.BuiltIn.Blocks.CsvOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.PythonOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MicInputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttIn;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttOut;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttBroker;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.UVCameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.AudioOutFS;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.FpsMeasurement;
using DataProcesses.Nodes.BuiltIn.Blocks.HumansImage;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateImage;
using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;
using DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.WaveFrequencyFilter;
using DataProcesses.Nodes.BuiltIn.Blocks.WaveMovingAverage;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.HeatmapOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.ViewModels;

internal static class NodeHelpText
{
    private static readonly ResourceManager Strings = new(
        "DataProcesses.Desktop.Resources.NodeHelpStrings",
        typeof(NodeHelpText).Assembly);

    public static string Create(NodeDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var text = new StringBuilder();
        var description = definition.TypeId switch
        {
            TestSignalOutputBlock.TypeId when IsUnifiedTestSignal(definition) => Get("TestSignalOutputDescription"),
            Image2BreathBlock.TypeId => Get("Image2BreathDescription"),
            HumansImageBlock.TypeId => Image2FaceCountStrings.Description,
            FpsMeasurementBlock.TypeId => FpsMeasurementStrings.Description,
            AudioOutFSBlock.TypeId => Wave2AudioStrings.Description,
            HeartRateTSBlock.TypeId => Get("HeartWaveDescription"),
            HeartRateImageBlock.TypeId => Get("HeartImageDescription"),
            FftTSBlock.TypeId => Get("FftDescription"),
            WaveletBlock.TypeId => Get("WaveletDescription"),
            Wave2BreathBlock.TypeId => Get("Wave2BreathDescription"),
            WaveFrequencyFilterBlock.TypeId when definition.Ports[0].SupportedDataSchemas is { Count: > 0 } => WaveFilterStrings.FrequencyHelp,
            WaveMovingAverageBlock.TypeId when definition.Ports[0].SupportedDataSchemas is { Count: > 0 } => WaveFilterStrings.AverageHelp,
            SerialInputBlock.TypeId when definition.Ports[0].SupportedDataSchemas is { Count: > 0 } => Get("SerialInputDescription"),
            BleInputBlock.TypeId => Get("BleInDescription"),
            BleNotifyBlock.TypeId => Get("BleNotifyDescription"),
            BleOutBlock.TypeId => Get("BleOutDescription"),
            SerialOutBlock.TypeId => Get("SerialOutDescription"),
            ChartOutputBlock.TypeId when definition.Ports.Count == ChartOutputBlock.MaximumSeries => Get("ChartOutputDescription"),
            CameraInputImageBlock.TypeId => Get("CameraDescription"),
            CsvInputBlock.TypeId => Get("CsvInputDescription"),
            CsvOutputBlock.TypeId => Get("CsvOutputDescription"),
            PythonOutputBlock.TypeId => Get("PythonOutputDescription"),
            MicInputFSBlock.TypeId => Get("Mic2WaveDescription"),
            MqttInBlock.TypeId => Get("MqttInDescription"),
            MqttOutBlock.TypeId => Get("MqttOutDescription"),
            MqttBrokerBlock.TypeId => Get("MqttBrokerDescription"),
            MovieInputImageBlock.TypeId => Get("MovieFile2ImageDescription"),
            UVCameraInputImageBlock.TypeId => Get("UVCamera2ImageDescription"),
            ImageOutputBlock.TypeId => Get("ImageOutputDescription"),
            HeatmapOutputBlock.TypeId => Get("HeatmapOutputDescription"),
            ImageFileOutputBlock.TypeId => Get("ImageFileOutputDescription"),
            MovieFileOutputBlock.TypeId => Get("MovieFileOutputDescription"),
            TextOutputBlock.TypeId => Get("TextOutputDescription"),
            TextFileOutputBlock.TypeId => Get("TextFileOutputDescription"),
            _ => string.IsNullOrWhiteSpace(definition.Description)
                ? definition.Subtitle
                : definition.Description,
        };
        var title = string.IsNullOrWhiteSpace(definition.Title) ? definition.DisplayName : definition.Title;
        text.Append(Get("NodeName")).Append(": ").AppendLine(title);
        text.Append(Get("Description")).Append(": ")
            .AppendLine(string.IsNullOrWhiteSpace(description)
                ? $"{definition.DisplayName} ({definition.Category})."
                : description);

        AppendPorts(text, definition, PortDirection.Input, Get("Inputs"), Get("NoInputs"));
        AppendPorts(text, definition, PortDirection.Output, Get("Outputs"), Get("NoOutputs"));
        return text.ToString().TrimEnd();
    }

    public static string CreateAccessibleName(string title)
    {
        return string.Format(
            CultureInfo.CurrentUICulture,
            Get("InformationAccessibleName"),
            title);
    }

    private static void AppendPorts(
        StringBuilder text,
        NodeDefinition definition,
        PortDirection direction,
        string heading,
        string emptyText)
    {
        text.AppendLine().Append(heading).AppendLine(":");
        if (definition.TypeId == CsvInputBlock.TypeId
            && direction == PortDirection.Output
            && definition.Ports.SequenceEqual(CsvInputBlock.Definition.Ports))
        {
            var firstPort = definition.Ports[0];
            var lastPort = definition.Ports[^1];
            text.Append("- ").Append(firstPort.DisplayName).Append("–").Append(lastPort.DisplayName)
                .Append(" (").Append(Get("FastStream")).Append(", ").Append(GetSchemaLabel(firstPort))
                .Append("): ").AppendLine(Get("CsvInputOutputs"));
            return;
        }

        var hasPorts = false;
        foreach (var port in definition.Ports)
        {
            if (port.Direction != direction)
            {
                continue;
            }

            hasPorts = true;
            text.Append("- ").Append(port.DisplayName).Append(" (")
                .Append(port.DataKind == PortDataKind.FastStream ? Get("FastStream") : Get("JsonMessage"))
                .Append(", ").Append(GetSchemaLabel(port)).Append("): ")
                .AppendLine(GetPortDescription(definition, port));
        }

        if (!hasPorts)
        {
            text.Append("- ").AppendLine(emptyText);
        }
    }

    private static bool IsUnifiedTestSignal(NodeDefinition definition) =>
        definition.Ports.Any(port => port.Id == TestSignalOutputBlock.StreamPortId && port.SupportedDataSchemas is { Count: > 0 });

    private static string GetPortDescription(NodeDefinition definition, PortDefinition port)
    {
        if (definition.TypeId == CsvOutputBlock.TypeId && port.Id == CsvOutputBlock.InputPortId)
        {
            return Get("CsvOutputInput");
        }

        if (definition.TypeId == PythonOutputBlock.TypeId)
        {
            return port.Id switch
            {
                PythonOutputBlock.FastStreamInputPortId => Get("PythonOutputStream"),
                PythonOutputBlock.JsonMessageInputPortId => Get("PythonOutputMessage"),
                PythonOutputBlock.StatusOutputPortId => Get("PythonOutputStatus"),
                _ => throw new InvalidOperationException($"Unknown PythonOut port '{port.Id}'."),
            };
        }

        if (definition.TypeId == MqttBrokerBlock.TypeId && port.Id == MqttBrokerBlock.OutputPortId)
        {
            return Get("MqttBrokerOutput");
        }

        if (definition.TypeId == MqttInBlock.TypeId && port.Id == MqttInBlock.OutputPortId)
        {
            return Get("MqttInOutput");
        }

        if (definition.TypeId == MqttOutBlock.TypeId && port.Id == MqttOutBlock.InputPortId)
        {
            return Get("MqttOutInput");
        }

        if (definition.TypeId == MicInputFSBlock.TypeId && port.Id == MicInputFSBlock.StreamOutputPortId)
        {
            return Get("Mic2WaveOutput");
        }

        if (definition.TypeId == MovieInputImageBlock.TypeId)
        {
            return port.Id switch
            {
                MovieInputImageBlock.ControlInputPortId => Get("MovieFile2ImageControl"),
                MovieInputImageBlock.ImageOutputPortId => Get("MovieFile2ImageOutput"),
                _ => throw new InvalidOperationException($"Unknown MovieFile2Image port '{port.Id}'."),
            };
        }

        if (definition.TypeId == UVCameraInputImageBlock.TypeId)
        {
            return port.Id switch
            {
                UVCameraInputImageBlock.ControlInputPortId => Get("UVCamera2ImageControl"),
                UVCameraInputImageBlock.ImageOutputPortId => Get("UVCamera2ImageOutput"),
                _ => throw new InvalidOperationException($"Unknown UVCamera2Image port '{port.Id}'."),
            };
        }

        if (definition.TypeId == AudioOutFSBlock.TypeId && port.Id == AudioOutFSBlock.InputPortId)
        {
            return Wave2AudioStrings.Input;
        }

        if (definition.TypeId == HumansImageBlock.TypeId)
        {
            return port.Id switch
            {
                HumansImageBlock.InputPortId => Image2FaceCountStrings.Input,
                HumansImageBlock.OutputPortId => Image2FaceCountStrings.Output,
                _ => throw new InvalidOperationException($"Unknown Image2FaceCount port '{port.Id}'."),
            };
        }

        if (definition.TypeId == FpsMeasurementBlock.TypeId)
        {
            return port.Id switch
            {
                FpsMeasurementBlock.InputPortId => FpsMeasurementStrings.Input,
                FpsMeasurementBlock.OutputPortId => FpsMeasurementStrings.Output,
                _ => throw new InvalidOperationException($"Unknown FpsMeasurement port '{port.Id}'."),
            };
        }

        if (definition.TypeId is WaveFrequencyFilterBlock.TypeId or WaveMovingAverageBlock.TypeId
            && port.SupportedDataSchemas is { Count: > 0 })
        {
            return Get(port.Direction == PortDirection.Input ? "WaveFilterInput" : "WaveFilterOutput");
        }

        if (definition.TypeId is HeartRateTSBlock.TypeId or HeartRateImageBlock.TypeId)
        {
            if (port.Id == HeartRateTSBlock.OutputPortId)
            {
                return Get(definition.TypeId == HeartRateTSBlock.TypeId ? "HeartWaveStream" : "HeartImageStream");
            }

            if (port.Id == HeartRateTSBlock.JsonOutputPortId)
            {
                return Get("HeartJson");
            }

            return Get(definition.TypeId == HeartRateTSBlock.TypeId ? "HeartWaveInput" : "HeartImageInput");
        }

        if (definition.TypeId == WaveletBlock.TypeId)
        {
            return port.Id switch
            {
                WaveletBlock.InputPortId => Get("WaveletInput"),
                WaveletBlock.VectorPortId => Get("WaveletVector"),
                WaveletBlock.MatrixPortId => Get("WaveletMatrix"),
                _ => throw new InvalidOperationException($"Unknown Wavelet port '{port.Id}'."),
            };
        }

        if (definition.TypeId == FftTSBlock.TypeId)
        {
            return port.Id switch
            {
                FftTSBlock.InputPortId => Get("FftInput"),
                FftTSBlock.OutputPortId => Get("FftVector"),
                FftTSBlock.SpectrumPortId => Get("FftSpectrum"),
                FftTSBlock.MatrixPortId => Get("FftMatrix"),
                _ => throw new InvalidOperationException($"Unknown FFT port '{port.Id}'."),
            };
        }

        if (definition.TypeId == Wave2BreathBlock.TypeId)
        {
            return port.Id switch
            {
                Wave2BreathBlock.InputPortId => Get("Wave2BreathInput"),
                Wave2BreathBlock.RateOutputPortId => Get("Wave2BreathStream"),
                Wave2BreathBlock.JsonRateOutputPortId => Get("Wave2BreathJson"),
                Wave2BreathBlock.EventOutputPortId => Get("Wave2BreathEvents"),
                _ => throw new InvalidOperationException($"Unknown Wave2Breath port '{port.Id}'."),
            };
        }

        if (definition.TypeId == Image2BreathBlock.TypeId)
        {
            return port.Id switch
            {
                Image2BreathBlock.InputPortId => Get("Image2BreathInput"),
                Image2BreathBlock.OutputPortId => Get("Image2BreathStream"),
                Image2BreathBlock.JsonOutputPortId => Get("Image2BreathJson"),
                _ => throw new InvalidOperationException($"Unknown Image2Breath port '{port.Id}'."),
            };
        }

        if (definition.TypeId == TestSignalOutputBlock.TypeId && IsUnifiedTestSignal(definition))
        {
            return port.Id switch
            {
                TestSignalOutputBlock.PayloadInputPortId => Get("TestSignalOutputPayloadInput"),
                TestSignalOutputBlock.StreamPortId => Get("TestSignalOutputSignal"),
                TestSignalOutputBlock.PayloadOutputPortId => Get("TestSignalOutputPayloadOutput"),
                _ => throw new InvalidOperationException($"Unknown TestSignal Output port '{port.Id}'."),
            };
        }

        if (definition.TypeId == SerialInputBlock.TypeId && port.SupportedDataSchemas is { Count: > 0 })
        {
            return Get("SerialInputDataPort");
        }

        if (definition.TypeId == BleInputBlock.TypeId && port.Id == BleInputBlock.DataPortId)
        {
            return Get("BleInDataPort");
        }

        if (definition.TypeId == BleNotifyBlock.TypeId)
        {
            return Get(port.Id == BleNotifyBlock.ControlPortId ? "BleNotifyControlPort" : "BleInDataPort");
        }

        if (definition.TypeId is SerialOutBlock.TypeId or BleOutBlock.TypeId)
        {
            return Get(port.Id == SerialOutBlock.DataPortId ? "SerialOutDataPort" : "SerialOutMessagePort");
        }

        if (definition.TypeId == ChartOutputBlock.TypeId && definition.Ports.Count == ChartOutputBlock.MaximumSeries)
        {
            return Get(port.Id == ChartOutputBlock.GetInputPortId(1) ? "ChartOutputFirstPort" : "ChartOutputAdditionalPort");
        }

        if (definition.TypeId is TextOutputBlock.TypeId or TextFileOutputBlock.TypeId)
        {
            return port.Id switch
            {
                TextOutputBlock.InputPortId => Get("TextOutputDataPort"),
                TextOutputBlock.PayloadInputPortId => Get("TextOutputPayloadPort"),
                _ => throw new InvalidOperationException($"Unknown text-output port '{port.Id}'."),
            };
        }

        if (definition.TypeId == HeatmapOutputBlock.TypeId)
        {
            var heatmapKey = port.Id switch
            {
                HeatmapOutputBlock.InputPortId => "HeatmapOutputVectorPort",
                HeatmapOutputBlock.ImageOutputPortId => "HeatmapOutputImagePort",
                _ => null,
            };
            if (heatmapKey is not null)
            {
                return Get(heatmapKey);
            }
        }

        if (definition.TypeId == CameraInputImageBlock.TypeId)
        {
            var cameraKey = port.Id switch
            {
                CameraInputImageBlock.TriggerInputPortId => "CameraControlPort",
                CameraInputImageBlock.StatusOutputPortId => "CameraStatusPort",
                CameraInputImageBlock.ImageOutputPortId => "CameraImagePort",
                _ => null,
            };
            if (cameraKey is not null)
            {
                return Get(cameraKey);
            }
        }

        if (definition.TypeId == ImageOutputBlock.TypeId)
        {
            var imageOutputKey = port.Id switch
            {
                ImageOutputBlock.InputPortId => "ImageOutputImagePort",
                _ => null,
            };
            if (imageOutputKey is not null)
            {
                return Get(imageOutputKey);
            }
        }

        if (definition.TypeId == ImageFileOutputBlock.TypeId)
        {
            var imageFileOutputKey = port.Id switch
            {
                ImageFileOutputBlock.ImageInputPortId => "ImageFileOutputImagePort",
                ImageFileOutputBlock.PayloadInputPortId => "ImageFileOutputPayloadPort",
                _ => null,
            };
            if (imageFileOutputKey is not null)
            {
                return Get(imageFileOutputKey);
            }
        }

        if (definition.TypeId == MovieFileOutputBlock.TypeId)
        {
            var movieFileOutputKey = port.Id switch
            {
                MovieFileOutputBlock.ImageInputPortId => "MovieFileOutputImagePort",
                MovieFileOutputBlock.PayloadInputPortId => "MovieFileOutputPayloadPort",
                _ => null,
            };
            if (movieFileOutputKey is not null)
            {
                return Get(movieFileOutputKey);
            }
        }

        if (!string.IsNullOrWhiteSpace(port.Description))
        {
            return port.Description;
        }

        if (port.SupportedDataSchemas is { Count: > 0 } supportedSchemas)
        {
            var supported = string.Join(", ", supportedSchemas.Select(GetSchemaBadge));
            return $"{Get(port.Direction == PortDirection.Input ? "AcceptedSchemas" : "SelectedByInput")}: {supported}.";
        }

        var key = port.DataSchema switch
        {
            PortDataSchema.TimeSeries1D => "SchemaTimeSeries",
            PortDataSchema.FixedRateTimeSeries1D => "SchemaFixedRateTimeSeries",
            PortDataSchema.Spectrum1D => "SchemaSpectrum",
            PortDataSchema.NumericVector1D => "SchemaNumericVector",
            PortDataSchema.NumericMatrix2D => "SchemaNumericMatrix",
            PortDataSchema.Image2D => "SchemaImage",
            PortDataSchema.JsonEnvelope => "SchemaJsonEnvelope",
            _ => "SchemaUnspecified",
        };
        return Get(key);
    }

    private static string GetSchemaLabel(PortDefinition port)
    {
        if (port.SupportedDataSchemas is { Count: > 0 } supportedSchemas)
        {
            return string.Join("/", supportedSchemas.Select(GetSchemaBadge));
        }

        return GetSchemaBadge(port.DataSchema);
    }

    private static string GetSchemaBadge(PortDataSchema schema)
    {
        return schema switch
        {
            PortDataSchema.TimeSeries1D => "TS",
            PortDataSchema.FixedRateTimeSeries1D => "FS",
            PortDataSchema.Spectrum1D or PortDataSchema.NumericVector1D or PortDataSchema.NumericMatrix2D => "VEC",
            PortDataSchema.Image2D => "IMG",
            PortDataSchema.JsonEnvelope => "JSON",
            _ => "Unspecified",
        };
    }

    private static string Get(string key)
    {
        return Strings.GetString(key, CultureInfo.CurrentUICulture)
            ?? Strings.GetString(key, CultureInfo.InvariantCulture)
            ?? key;
    }
}
