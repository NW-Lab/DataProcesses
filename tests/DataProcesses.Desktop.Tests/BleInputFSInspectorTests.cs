using System.Globalization;

using DataProcesses.Core;
using DataProcesses.Desktop.Resources;
using DataProcesses.Desktop.ViewModels;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInputFS;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.Tests;

public sealed class BleInputFSInspectorTests
{
    [Fact]
    public void Inspector_PersistsAllSettingsAndUpdatesBinaryVisibility()
    {
        var node = new CanvasNodeViewModel(new NodeInstance("ble-fs", BleInputBlock.TypeId, 0, 0, "{}"), BleInputBlock.Definition);
        node.SetBleInputOutputSchema(PortDataSchema.FixedRateTimeSeries1D);
        Assert.True(node.IsBleInputNode);
        Assert.True(node.IsBleChannelCountVisible);
        Assert.True(node.IsBleInputFSNode);
        Assert.False(node.IsBleInputFSBinary);
        var changed = new List<string?>();
        node.PropertyChanged += (_, args) => changed.Add(args.PropertyName);
        node.BleInputFormat = "Binary";
        node.BleInputNumericType = "Int16";
        node.BleInputByteOrder = "BigEndian";
        node.BleInputSampleRateHertz = 44100;
        node.BleInputChannelCount = 3;
        node.BleInputTimeoutMilliseconds = 2000;
        node.BleInputDeviceId = "synthetic-device";
        node.BleInputDeviceName = "Synthetic BLE";
        node.BleInputAutoConnect = false;
        Assert.True(node.IsBleInputFSBinary);
        Assert.Contains(nameof(CanvasNodeViewModel.IsBleInputFSBinary), changed);
        var settings = BleInputSettings.FromJson(node.SettingsJson).ToFixedRateSettings();
        Assert.Equal(BleInputFSFormat.Binary, settings.Format);
        Assert.Equal(BleInputFSNumericType.Int16, settings.NumericType);
        Assert.Equal(BleInputFSByteOrder.BigEndian, settings.ByteOrder);
        Assert.Equal(44100, settings.SampleRateHertz);
        Assert.Equal(3, settings.ChannelCount);
        Assert.Equal(2000, settings.TimeoutMilliseconds);
        Assert.False(settings.AutoConnect);
        Assert.Equal("synthetic-device", settings.DeviceId);
        Assert.Equal("Synthetic BLE", settings.DeviceName);
        node.BleInputFormat = "Csv";
        Assert.False(node.IsBleInputFSBinary);
        Assert.Equal("Int16", node.BleInputNumericType);
        node.BleInputResetUuidsCommand.Execute(null);
        Assert.Equal(BleInputFSSettings.Default.ServiceUuid, BleInputFSSettings.FromJson(node.SettingsJson).ServiceUuid);
    }

    [Fact]
    public void Reload_RestoresFormatAndDependentVisibility()
    {
        var node = new CanvasNodeViewModel(new NodeInstance("ble", BleInputBlock.TypeId, 0, 0,
            """{"format":"binary","numericType":"float64","byteOrder":"bigendian","sampleRateHertz":48000}"""), BleInputBlock.Definition);
        node.SetBleInputOutputSchema(PortDataSchema.FixedRateTimeSeries1D);
        Assert.True(node.IsBleInputFSBinary);
        Assert.Equal("Float64", node.BleInputNumericType);
        Assert.Equal("BigEndian", node.BleInputByteOrder);
        Assert.Equal(48000, node.BleInputSampleRateHertz);
        node.SettingsJson = "{}";
        Assert.False(node.IsBleInputFSBinary);
        Assert.Equal(1000, node.BleInputSampleRateHertz);
    }

    [Fact]
    public void OutputSchema_SelectsTheMatchingBleInputMode()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("ble", BleInputBlock.TypeId, 0, 0, "{}"),
            BleInputBlock.Definition);

        Assert.True(node.IsBleInputTSNode);
        node.SetBleInputOutputSchema(PortDataSchema.NumericVector1D);
        Assert.True(node.IsBleInputVectorNode);
        Assert.False(node.IsBleInputTSNode);
        node.SetBleInputOutputSchema(PortDataSchema.FixedRateTimeSeries1D);
        Assert.True(node.IsBleInputFSNode);
    }

    [Theory]
    [InlineData("en", "Input format")]
    [InlineData("ja", "入力形式")]
    public void Resources_LocalizeInspectorLabels(string culture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            Assert.Equal(expected, BleInputFSStrings.Format);
            Assert.False(string.IsNullOrWhiteSpace(BleInputFSStrings.SampleRate));
            Assert.False(string.IsNullOrWhiteSpace(BleInputFSStrings.NumericType));
            Assert.False(string.IsNullOrWhiteSpace(BleInputFSStrings.ByteOrder));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
