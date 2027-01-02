using System.Buffers.Binary;

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Themes.Fluent;

using DataProcesses.Core;
using DataProcesses.Desktop.Resources;
using DataProcesses.Desktop.Services;
using DataProcesses.Desktop.ViewModels;
using DataProcesses.Desktop.Views;
using DataProcesses.Engine;
using DataProcesses.Nodes.BuiltIn;
using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.BleOut;
using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.CdTimeResolvedMethodTS;
using DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateImage;
using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;
using DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalTS;
using DataProcesses.Nodes.BuiltIn.Blocks.Trigger;
using DataProcesses.Nodes.BuiltIn.Blocks.FilterTS;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.Tests;

public static class TestApplication
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<Application>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public sealed class FlowEditorViewTests
{
    [Fact]
    public async Task Dashboard_LiveImageBypassesJsonAndRespectsPause()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            const string nodeId = "image-out";
            var settings = "{\"title\":\"ImageOut\",\"contentKind\":\"image\",\"content\":\"\",\"displayData\":{\"image\":{\"width\":2,\"height\":1,\"pixelFormat\":\"Rgb24\"}},\"supportsAutoScroll\":true,\"isAutoScrollEnabled\":true}";
            var dashboard = new DashboardViewModel();
            dashboard.LoadDocuments([new DashboardDocument(Guid.NewGuid(), "Default dashboard",
                [new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 0, 0, 3, 3, null, nodeId, settings)])]);
            var widget = Assert.Single(dashboard.Widgets);
            static ImageFrame Frame(byte value) => new("image", 2, 1, ImagePixelFormat.Rgb24, new byte[] { value, 0, 0, value, 0, 0 }, value);

            Assert.False(dashboard.TryPublishLiveImage("other-node", Frame(1)));
            Assert.True(dashboard.TryPublishLiveImage(nodeId, Frame(1)));
            var liveBitmap = Assert.IsAssignableFrom<Avalonia.Media.Imaging.Bitmap>(widget.ImageContentBitmap);
            Assert.Equal(new PixelSize(2, 1), liveBitmap.PixelSize);

            // A metadata-only settings refresh during the run must keep the live frame on screen.
            widget.SettingsJson = settings.Replace("\"content\":\"\"", "\"content\":\"refreshed\"", StringComparison.Ordinal);
            Assert.Same(liveBitmap, widget.ImageContentBitmap);

            widget.ToggleAutoScroll();
            Assert.True(dashboard.TryPublishLiveImage(nodeId, Frame(2)));
            Assert.Same(liveBitmap, widget.ImageContentBitmap);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Inspector_SwitchingSelectionDoesNotRewriteSettings()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factories = new BuiltInNodePlugin().NodeFactories.ToArray();
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
            var window = new Window { Width = 1200, Height = 900, Content = new FlowEditorView { DataContext = editor } };
            window.Styles.Add(new FluentTheme());
            window.Show();
            var nodes = editor.Palette.FilteredNodes.Where(static node => node.IsAvailable).ToArray()
                .Select(node => editor.PlacePaletteNode(node, 0, 0)!)
                .ToArray();
            var expected = nodes.Select(static node => node.SettingsJson).ToArray();
            var rewritten = new List<string>();
            var checkedBoxes = 0;

            foreach (var selected in nodes.Concat(nodes.Reverse()).ToArray())
            {
                editor.SelectedNode = selected;
                Dispatcher.UIThread.RunJobs();
                var visibleBoxes = window.GetVisualDescendants().OfType<ComboBox>()
                    .Where(static box => box.IsEffectivelyVisible && box.ItemCount > 0)
                    .ToArray();
                checkedBoxes += visibleBoxes.Length;
                rewritten.AddRange(visibleBoxes
                    .Where(static box => box.SelectedItem is null)
                    .Select(box => $"{selected.TypeId}: empty ComboBox [{string.Join(", ", box.Items.Cast<object>())}]"));
                for (var index = 0; index < nodes.Length; index++)
                {
                    if (nodes[index].SettingsJson != expected[index])
                    {
                        rewritten.Add($"{nodes[index].TypeId}: {nodes[index].SettingsJson}");
                        expected[index] = nodes[index].SettingsJson;
                    }
                }
            }

            Assert.True(rewritten.Count == 0, string.Join(Environment.NewLine, rewritten));
            Assert.NotEqual(0, checkedBoxes);
            window.Close();
        }, CancellationToken.None);
    }

    [Fact]
    public async Task CameraInInspector_SelectionChangeKeepsSettings()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            INodeFactory[] factories = [new CameraInputImageNodeFactory(), new ImageOutputNodeFactory()];
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
            var window = new Window { Width = 1200, Height = 900, Content = new FlowEditorView { DataContext = editor } };
            window.Styles.Add(new FluentTheme());
            window.Show();
            var camera = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == CameraInputImageBlock.TypeId), 0, 0)!;
            var image = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == ImageOutputBlock.TypeId), 300, 0)!;
            editor.SelectedNode = camera;
            Dispatcher.UIThread.RunJobs();
            camera.CameraInputImagePlayState = "Play";
            Dispatcher.UIThread.RunJobs();

            editor.SelectedNode = image;
            Dispatcher.UIThread.RunJobs();
            editor.SelectedNode = camera;
            Dispatcher.UIThread.RunJobs();

            var settings = CameraInputImageSettings.FromJson(camera.SettingsJson);
            Assert.True(settings.IsPlay);
            Assert.Equal(CameraInputImageBlock.CameraMode, settings.Mode);
            CameraInputImageSettings.FromJson(image.SettingsJson);
            window.Close();
        }, CancellationToken.None);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HeartRateInspector_SelectsOutputMode(bool wave)
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            INodeFactory factory = wave ? new HeartRateTSNodeFactory() : new HeartRateImageNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.SelectedNode = editor.PlacePaletteNode(Assert.Single(editor.Palette.FilteredNodes), 0, 0);
            var view = new FlowEditorView { DataContext = editor };
            Dispatcher.UIThread.RunJobs();
            var modes = Assert.Single(view.GetLogicalDescendants().OfType<ComboBox>(),
                control => ReferenceEquals(control.ItemsSource, editor.SelectedNode.HeartRateOutputModes));
            modes.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, editor.SelectedNode.HeartRateOutputModeIndex);
            Assert.Equal("rate-json", System.Text.Json.JsonDocument.Parse(editor.SelectedNode.SettingsJson).RootElement.GetProperty("outputMode").GetString());
            if (!wave)
            {
                modes.SelectedIndex = 2;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(HeartRateOutputMode.Waveform, HeartRateImageSettings.FromJson(editor.SelectedNode.SettingsJson).OutputMode);
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Wavelet_UsesItsOwnIconInLibraryAndCanvas()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new WaveletNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(
                new NodeInstance("wavelet", factory.Definition.TypeId, 0, 0, "{}"), factory.Definition);
            var fft = new PaletteNodeViewModel(new FftTSNodeFactory());

            Assert.NotEmpty(palette.IconPath);
            Assert.NotEmpty(fft.IconPath);
            Assert.Equal(palette.IconPath, placed.IconPath);
            Assert.NotEqual(fft.IconPath, palette.IconPath);
            Assert.NotNull(palette.IconImage);
            Assert.NotNull(placed.IconImage);
            var bytes = File.ReadAllBytes(palette.IconPath);
            Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, bytes[..8]);
            Assert.Equal(64, BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4)));
            Assert.Equal(64, BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4)));
        }, CancellationToken.None);
    }

    [Fact]
    public async Task NodeLibrary_CompactLayoutShowsFullNameAbovePortSummary()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            Application.Current!.Styles.Add(new FluentTheme());
            var factory = new CdTimeResolvedMethodTSNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            var window = new Window { Width = 1000, Height = 700, Content = new FlowEditorView { DataContext = editor } };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var title = Assert.Single(window.GetVisualDescendants().OfType<TextBlock>(),
                    item => item.Text == factory.Definition.Title
                        && item.DataContext is PaletteNodeViewModel
                        && item.IsEffectivelyVisible);
                var row = Assert.IsType<Grid>(title.Parent);
                var ports = Assert.Single(row.Children.OfType<ContentControl>(), item => Grid.GetRow(item) == 1);
                var info = Assert.Single(row.Children.OfType<Button>());

                Assert.Equal(TextWrapping.Wrap, title.TextWrapping);
                Assert.Equal(TextTrimming.None, title.TextTrimming);
                Assert.True(title.Bounds.Height > 16);
                Assert.True(ports.Bounds.Y >= title.Bounds.Bottom);
                Assert.Equal(1, Grid.GetRow(ports));
                Assert.Equal(editor.Palette.FilteredNodes[0].InfoText, ToolTip.GetTip(info));
                Assert.True(info.Focusable);

                var paletteNode = editor.Palette.FilteredNodes[0];
                foreach (var badge in paletteNode.InputBadges.Concat(paletteNode.OutputBadges))
                {
                    var label = Assert.Single(window.GetVisualDescendants().OfType<TextBlock>(),
                        item => ReferenceEquals(item.DataContext, badge)
                            && item.Text == badge.SchemaLabel
                            && item.IsEffectivelyVisible);
                    var position = label.TranslatePoint(default, row)
                        ?? throw new InvalidOperationException("The badge is not in the palette row.");
                    Assert.True(position.X >= 0);
                    Assert.True(position.X + label.Bounds.Width <= row.Bounds.Width);
                }
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task NodeLibrary_ShowsInputSubgroupAndRequestedNodeOrder()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            Application.Current!.Styles.Add(new FluentTheme());
            INodeFactory[] factories = [new TriggerNodeFactory(), new TestSignalOutputNodeFactory()];
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
            var window = new Window { Width = 1000, Height = 700, Content = new FlowEditorView { DataContext = editor } };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var text = window.GetVisualDescendants().OfType<TextBlock>().Where(item => item.IsEffectivelyVisible).ToArray();
                Assert.Contains(text, item => item.Text == NodeLibraryStrings.BasicInput);
                var trigger = Assert.Single(text, item => item.Text == "Trigger" && item.DataContext is PaletteNodeViewModel);
                var signal = Assert.Single(text, item => item.Text == "TestSignal" && item.DataContext is PaletteNodeViewModel);
                var triggerPosition = trigger.TranslatePoint(default, window);
                var signalPosition = signal.TranslatePoint(default, window);
                Assert.NotNull(triggerPosition);
                Assert.NotNull(signalPosition);
                Assert.True(triggerPosition.Value.Y < signalPosition.Value.Y);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task NodeLibrary_ShowsDashboardOutputsInRequestedOrder()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            Application.Current!.Styles.Add(new FluentTheme());
            INodeFactory[] factories = [new ImageOutputNodeFactory(), new ChartOutputNodeFactory(), new TextOutputNodeFactory()];
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
            var window = new Window { Width = 1000, Height = 700, Content = new FlowEditorView { DataContext = editor } };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var text = window.GetVisualDescendants().OfType<TextBlock>().Where(item => item.IsEffectivelyVisible).ToArray();
                Assert.Contains(text, item => item.Text == NodeLibraryStrings.DashboardOutput);
                var positions = new[] { "TextOut", "ChartOut", "ImageOut" }
                    .Select(name => Assert.Single(text, item => item.Text == name && item.DataContext is PaletteNodeViewModel)
                        .TranslatePoint(default, window)).ToArray();
                Assert.All(positions, position => Assert.NotNull(position));
                Assert.True(positions[0]!.Value.Y < positions[1]!.Value.Y);
                Assert.True(positions[1]!.Value.Y < positions[2]!.Value.Y);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task NodeLibrary_ShowsBiologicalNodesWithoutSubgroupHeading()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            Application.Current!.Styles.Add(new FluentTheme());
            INodeFactory[] factories = [new HeartRateTSNodeFactory(), new HeartRateImageNodeFactory(),
                new Wave2BreathNodeFactory(), new Image2BreathNodeFactory()];
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
            var window = new Window { Width = 1000, Height = 700, Content = new FlowEditorView { DataContext = editor } };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var text = window.GetVisualDescendants().OfType<TextBlock>().Where(item => item.IsEffectivelyVisible).ToArray();
                Assert.Contains(text, item => item.Text == NodeLibraryStrings.BiologicalAnalysis);
                Assert.DoesNotContain(text, item => item.DataContext is PaletteNodeCategoryViewModel);
                var positions = new[] { "Image2Breath", "Wave2Breath", "Image2HeartRate", "Wave2HeartRate" }
                    .Select(name => Assert.Single(text, item => item.Text == name && item.DataContext is PaletteNodeViewModel)
                        .TranslatePoint(default, window)).ToArray();
                Assert.All(positions, position => Assert.NotNull(position));
                for (var index = 1; index < positions.Length; index++)
                {
                    Assert.True(positions[index - 1]!.Value.Y < positions[index]!.Value.Y);
                }
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NodeLibrary_UnimplementedOutputShowsStatusAndInformation(bool compact)
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            Application.Current!.Styles.Add(new FluentTheme());
            var factory = new BleInputNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.Palette.IsCompact = compact;
            var placeholder = editor.Palette.FilteredNodes.Single(node => node.DisplayName == "BleOut");
            var window = new Window { Width = 1000, Height = 700, Content = new FlowEditorView { DataContext = editor } };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.Single(window.GetVisualDescendants().OfType<TextBlock>(), item =>
                    ReferenceEquals(item.DataContext, placeholder)
                    && item.Text == NodeLibraryStrings.NotImplementedLabel && item.IsEffectivelyVisible);
                var info = Assert.Single(window.GetVisualDescendants().OfType<Button>(), item =>
                    ReferenceEquals(item.DataContext, placeholder)
                    && item.Classes.Contains("node-info") && item.IsEffectivelyVisible);
                Assert.Equal(placeholder.InfoText, ToolTip.GetTip(info));
                Assert.True(info.Focusable);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BleOut_ShowsIconPortsInformationAndInspector(bool compact)
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            Application.Current!.Styles.Add(new FluentTheme());
            var factory = new BleOutNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.Palette.IsCompact = compact;
            var palette = Assert.Single(editor.Palette.FilteredNodes);
            var placed = editor.PlacePaletteNode(palette, 0, 0);
            editor.SelectedNode = placed;
            var window = new Window { Width = 1200, Height = 900, Content = new FlowEditorView { DataContext = editor } };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.True(palette.IsAvailable);
                Assert.NotNull(palette.IconImage);
                Assert.Contains(window.GetVisualDescendants().OfType<Image>(), image =>
                    ReferenceEquals(image.DataContext, palette) && image.IsEffectivelyVisible && image.Source is not null);
                Assert.Contains(palette.InputBadges, badge => badge.IsFastStream);
                Assert.Contains(palette.InputBadges, badge => badge.IsJsonMessage);
                Assert.Empty(palette.OutputBadges);
                foreach (var badge in palette.InputBadges)
                {
                    var symbol = badge.IsFastStream ? "S" : "J";
                    Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), item =>
                        ReferenceEquals(item.DataContext, badge) && item.Text == symbol && item.IsEffectivelyVisible);
                }
                var info = Assert.Single(window.GetVisualDescendants().OfType<Button>(), item =>
                    ReferenceEquals(item.DataContext, palette) && item.Classes.Contains("node-info") && item.IsEffectivelyVisible);
                Assert.Equal(palette.InfoText, ToolTip.GetTip(info));
                Assert.Contains(window.GetVisualDescendants().OfType<Image>(), image =>
                    ReferenceEquals(image.DataContext, placed) && image.IsEffectivelyVisible && image.Source is not null);
                var placedInfo = Assert.Single(window.GetVisualDescendants().OfType<Button>(), item =>
                    ReferenceEquals(item.DataContext, placed) && item.Classes.Contains("node-info") && item.IsEffectivelyVisible);
                Assert.Equal(placed.InfoText, ToolTip.GetTip(placedInfo));
                Assert.Contains(window.GetLogicalDescendants().OfType<TextBox>(), control =>
                    control.Text == BleOutSettings.Default.WriteCharacteristicUuid && control.IsEffectivelyVisible);
                Assert.Contains(window.GetLogicalDescendants().OfType<ComboBox>(), control =>
                    ReferenceEquals(control.ItemsSource, placed.SerialOutInputSchemas) && control.IsEffectivelyVisible);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task WaveletInspector_SelectsModeAndLevels()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new WaveletNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.SelectedNode = editor.PlacePaletteNode(Assert.Single(editor.Palette.FilteredNodes), 0, 0);
            var view = new FlowEditorView { DataContext = editor };
            Dispatcher.UIThread.RunJobs();
            var modes = Assert.Single(view.GetLogicalDescendants().OfType<ComboBox>(),
                control => ReferenceEquals(control.ItemsSource, editor.SelectedNode.FftInputModes));
            var levels = Assert.Single(view.GetLogicalDescendants().OfType<NumericUpDown>(),
                control => Equals(control.GetValue(AutomationProperties.NameProperty), WaveletStrings.Levels));
            levels.Value = 3;
            modes.SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            var settings = WaveletSettings.FromJson(editor.SelectedNode.SettingsJson);
            Assert.Equal(3, settings.Levels);
            Assert.Equal("matrix", settings.InputMode);
            Assert.Equal(PortDataSchema.NumericMatrix2D, editor.SelectedNode.SelectedFftInputSchema);
            modes.SelectedIndex = 3;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("fs", WaveletSettings.FromJson(editor.SelectedNode.SettingsJson).InputMode);
            Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, editor.SelectedNode.SelectedFftInputSchema);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task FftInspector_SelectsModeAndWaveSettings()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new FftTSNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.SelectedNode = editor.PlacePaletteNode(Assert.Single(editor.Palette.FilteredNodes), 0, 0);
            var view = new FlowEditorView { DataContext = editor };
            Dispatcher.UIThread.RunJobs();
            var combos = view.GetLogicalDescendants().OfType<ComboBox>().ToArray();
            var modes = Assert.Single(combos, control => ReferenceEquals(control.ItemsSource, editor.SelectedNode.FftInputModes));
            var sizes = Assert.Single(combos, control => ReferenceEquals(control.ItemsSource, editor.SelectedNode.FftSampleCounts));
            var timing = Assert.Single(combos, control => ReferenceEquals(control.ItemsSource, editor.SelectedNode.FftTimingModes));
            sizes.SelectedItem = 1024;
            timing.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.True(editor.SelectedNode.IsFftResample);
            var settings = FftTSSettings.FromJson(editor.SelectedNode.SettingsJson);
            Assert.Equal(1024, settings.SampleCount);
            Assert.Equal("resample", settings.TimingMode);
            modes.SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(PortDataSchema.NumericMatrix2D, editor.SelectedNode.SelectedFftInputSchema);
            Assert.False(editor.SelectedNode.IsFftWave);
            modes.SelectedIndex = 3;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("fs", FftTSSettings.FromJson(editor.SelectedNode.SettingsJson).InputMode);
            Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, editor.SelectedNode.SelectedFftInputSchema);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Wave2BreathInspector_SelectsLocalizedOutputMode()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new Wave2BreathNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.SelectedNode = editor.PlacePaletteNode(Assert.Single(editor.Palette.FilteredNodes), 0, 0);
            var view = new FlowEditorView { DataContext = editor };
            Dispatcher.UIThread.RunJobs();
            var choices = Assert.Single(view.GetLogicalDescendants().OfType<ComboBox>(),
                control => ReferenceEquals(control.ItemsSource, editor.SelectedNode.Wave2BreathOutputModes));
            Assert.Equal(1, choices.SelectedIndex);
            choices.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Wave2BreathOutputMode.RateJson, Wave2BreathSettings.FromJson(editor.SelectedNode.SettingsJson).OutputMode);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Image2BreathInspector_SelectsLocalizedOutputMode()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new Image2BreathNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.SelectedNode = editor.PlacePaletteNode(Assert.Single(editor.Palette.FilteredNodes), 0, 0);
            var view = new FlowEditorView { DataContext = editor };
            Dispatcher.UIThread.RunJobs();
            var choices = Assert.Single(view.GetLogicalDescendants().OfType<ComboBox>(),
                control => ReferenceEquals(control.ItemsSource, editor.SelectedNode.Image2BreathOutputModes));
            Assert.Equal(1, choices.SelectedIndex);
            choices.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Image2BreathOutputMode.RateJson, Image2BreathSettings.FromJson(editor.SelectedNode.SettingsJson).OutputMode);
            choices.SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Image2BreathOutputMode.Waveform, Image2BreathSettings.FromJson(editor.SelectedNode.SettingsJson).OutputMode);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task TestSignalOutputInspector_SelectsOutputFormat()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new TestSignalOutputNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.SelectedNode = editor.PlacePaletteNode(Assert.Single(editor.Palette.FilteredNodes), 0, 0);
            var view = new FlowEditorView { DataContext = editor };
            Dispatcher.UIThread.RunJobs();
            var controls = view.GetLogicalDescendants().ToArray();
            var formats = Assert.Single(controls.OfType<ComboBox>(),
                control => ReferenceEquals(control.ItemsSource, editor.SelectedNode.TestSignalOutputFormats));
            formats.SelectedItem = "Vector";
            Dispatcher.UIThread.RunJobs();
            Assert.True(editor.SelectedNode.IsTestSignalVec);
            Assert.Equal("oneShot", editor.SelectedNode.TestSignalWaveType);
            editor.SelectedNode.TestSignalVectorLength = 12;
            formats.SelectedItem = "FS";
            Dispatcher.UIThread.RunJobs();
            Assert.True(editor.SelectedNode.IsTestSignalFSNode);
            editor.SelectedNode.TestSignalFSSampleRateHertz = 2000;
            formats.SelectedItem = "Image";
            Dispatcher.UIThread.RunJobs();
            Assert.True(editor.SelectedNode.IsTestSignalImg);
            editor.SelectedNode.TestSignalImageWidth = 120;
            formats.SelectedItem = "Vector";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("oneShot", editor.SelectedNode.TestSignalWaveType);
            Assert.Equal(12, editor.SelectedNode.TestSignalVectorLength);
            formats.SelectedItem = "FS";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2000, editor.SelectedNode.TestSignalFSSampleRateHertz);
            formats.SelectedItem = "Image";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(120, editor.SelectedNode.TestSignalImageWidth);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task SerialInputInspector_SelectsOutputFormat()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new SerialInputNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.SelectedNode = editor.PlacePaletteNode(
                Assert.Single(editor.Palette.FilteredNodes, node => node.TypeId == SerialInputBlock.TypeId), 0, 0);
            var view = new FlowEditorView { DataContext = editor };
            Dispatcher.UIThread.RunJobs();
            var controls = view.GetLogicalDescendants().ToArray();
            Assert.Contains(controls.OfType<TextBlock>(), control => control.Text == SerialInputStrings.Settings);
            var formats = Assert.Single(controls.OfType<ComboBox>(),
                control => ReferenceEquals(control.ItemsSource, editor.SelectedNode.SerialInputFormats));
            formats.SelectedItem = "Vector";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Vector", editor.SelectedNode.SerialInputFormat);
            Assert.False(editor.SelectedNode.SerialInputIsTimeSeries);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task ChartInspector_ExposesLocalizedControls()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new ChartOutputNodeFactory();
            var editor = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            editor.SelectedNode = editor.PlacePaletteNode(Assert.Single(editor.Palette.FilteredNodes), 0, 0);
            var view = new FlowEditorView { DataContext = editor };
            Dispatcher.UIThread.RunJobs();
            var controls = view.GetLogicalDescendants().ToArray();
            Assert.Contains(controls.OfType<TextBlock>(), control => control.Text == ChartOutputStrings.SettingsHeading);
            Assert.Contains(controls.OfType<CheckBox>(), control => Equals(control.Content, ChartOutputStrings.DashboardSelection));
        }, CancellationToken.None);
    }

    [Fact]
    public async Task ChartDashboard_CheckboxRaisesSeriesSelection()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            Application.Current!.Styles.Add(new FluentTheme());
            var dashboard = new DashboardViewModel();
            var settings = """
                {"title":"Chart","contentKind":"image","displayData":{"chartSelectionEnabled":true,
                "chartSeries":[{"index":1,"name":"Signal","selected":true}]}}
                """;
            dashboard.LoadDocuments([new DashboardDocument(Guid.NewGuid(), "Test",
                [new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 0, 0, 4, 3,
                    SourcePortId: "chart", SettingsJson: settings)])]);
            (string Id, int Index, bool Selected)? requested = null;
            dashboard.ChartSeriesSelectionRequested += (id, index, selected) => requested = (id, index, selected);
            Assert.True(Assert.Single(dashboard.Widgets).ChartSelectionVisible);
            var window = new Window { Width = 900, Height = 700, Content = new DashboardView { DataContext = dashboard } };
            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var descendants = window.GetVisualDescendants().ToArray();
                var checkbox = Assert.Single(descendants.OfType<CheckBox>(),
                    item => item.DataContext is ChartSeriesViewModel { Index: 1 });
                checkbox.IsChecked = false;
                checkbox.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(("chart", 1, false), requested);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task TextFileOutputInspector_ExposesLocalizedControls()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new TextFileOutputNodeFactory();
            var viewModel = new FlowEditorViewModel([factory], new FlowRunner([factory]), new ProjectFileService());
            viewModel.SelectedNode = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);
            var view = new FlowEditorView { DataContext = viewModel };
            Dispatcher.UIThread.RunJobs();
            var controls = view.GetLogicalDescendants().ToArray();
            var labels = controls.OfType<TextBlock>().Select(static control => control.Text).ToArray();

            Assert.Contains(TextOutputStrings.SettingsHeading, labels);
            Assert.Contains(TextOutputStrings.MaxFrames, labels);
            Assert.Contains(TextOutputStrings.DurationSeconds, labels);
            Assert.Contains(TextOutputStrings.FilePath, labels);
            Assert.Contains(TextOutputStrings.WriteMode, labels);
            Assert.Contains(controls.OfType<CheckBox>(), control => Equals(control.Content, TextOutputStrings.StartOnFlowStart));
        }, CancellationToken.None);
    }

    [Fact]
    public async Task MainWindow_ExposesLocalizedHelpButton()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var window = new MainWindow();
            try
            {
                var helpButton = Assert.Single(
                    window.GetLogicalDescendants().OfType<Button>(),
                    button => Equals(button.Content, CameraInputImageStrings.HelpButton));

                Assert.Equal(CameraInputImageStrings.HelpButton, helpButton.Content);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task MainWindow_RunButtonStaysEnabledAndGreenWhileRunningInBothViews()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var viewModel = new MainViewModel();
            var testSignal = viewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalBlock.TypeId);
            viewModel.FlowEditor.PlacePaletteNode(testSignal, 120, 120);
            var window = new MainWindow { DataContext = viewModel };
            try
            {
                window.Show();
                var runButton = Assert.Single(
                    window.GetLogicalDescendants().OfType<Button>(),
                    button => Equals(button.Content, "▶"));
                var green = Color.Parse("#2D9B4E");

                var run = viewModel.RunCommand.ExecuteAsync(null);
                Dispatcher.UIThread.RunJobs();

                foreach (var showFlow in new[] { true, false })
                {
                    viewModel.IsFlowViewSelected = showFlow;
                    Dispatcher.UIThread.RunJobs();

                    Assert.Equal(FlowExecutionState.Running, viewModel.FlowEditor.ExecutionState);
                    Assert.True(runButton.IsEffectivelyEnabled);
                    Assert.Equal(green, RenderedBackground(runButton));
                }

                viewModel.StopCommand.Execute(null);
                var deadline = DateTime.UtcNow.AddSeconds(10);
                while (!run.IsCompleted && DateTime.UtcNow < deadline)
                {
                    Dispatcher.UIThread.RunJobs();
                    Thread.Sleep(10);
                }

                Assert.True(run.IsCompleted);
                Dispatcher.UIThread.RunJobs();
                Assert.NotEqual(green, RenderedBackground(runButton));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

        static Color? RenderedBackground(Button button) =>
            (button.GetVisualDescendants()
                .OfType<Avalonia.Controls.Presenters.ContentPresenter>()
                .First(presenter => presenter.Name == "PART_ContentPresenter")
                .Background as ISolidColorBrush)?.Color;
    }

    [Fact]
    public async Task CameraHelpWindow_DisplaysControlStatusAndOpenCvGuidance()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var window = new CameraInputImageHelpWindow();
            try
            {
                Dispatcher.UIThread.RunJobs();
                var helpText = string.Join(
                    Environment.NewLine,
                    window.GetLogicalDescendants().OfType<TextBlock>().Select(static textBlock => textBlock.Text));

                Assert.Contains("getCameraInfo", helpText, StringComparison.Ordinal);
                Assert.Contains("setCameraNo", helpText, StringComparison.Ordinal);
                Assert.Contains("dataprocesses.input.camera-image.status", helpText, StringComparison.Ordinal);
                Assert.Contains("AutoExposure", helpText, StringComparison.Ordinal);
                Assert.Contains("Off", helpText, StringComparison.Ordinal);
                Assert.Contains("HeatmapOutput", helpText, StringComparison.Ordinal);
                Assert.Contains("Image", helpText, StringComparison.Ordinal);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task ImageFileOutputInspector_ShowsLocalizedSettings()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new ImageFileOutputNodeFactory((_, _) => { });
            var viewModel = new FlowEditorViewModel(
                [factory],
                new FlowRunner([factory]),
                new ProjectFileService());
            var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);
            viewModel.SelectedNode = node;
            var view = new FlowEditorView { DataContext = viewModel };
            Dispatcher.UIThread.RunJobs();

            var labels = view.GetLogicalDescendants()
                .OfType<TextBlock>()
                .Select(static textBlock => textBlock.Text)
                .ToArray();
            var combos = view.GetLogicalDescendants().OfType<ComboBox>().ToArray();

            Assert.Contains(ImageFileOutputStrings.SettingsHeading, labels);
            Assert.Contains(ImageFileOutputStrings.FilePath, labels);
            Assert.Contains(ImageFileOutputStrings.WriteMode, labels);
            var modeItems = combos.SelectMany(static combo =>
                combo.ItemsSource?.OfType<string>() ?? Enumerable.Empty<string>());
            Assert.Contains(ImageFileOutputStrings.SequenceMode, modeItems);
            Assert.Contains(ImageFileOutputStrings.OverwriteMode, modeItems);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task MovieFileOutputInspector_ShowsLocalizedRecordingSettings()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new MovieFileOutputNodeFactory();
            var viewModel = new FlowEditorViewModel(
                [factory],
                new FlowRunner([factory]),
                new ProjectFileService());
            var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);
            viewModel.SelectedNode = node;
            var view = new FlowEditorView { DataContext = viewModel };
            Dispatcher.UIThread.RunJobs();

            var labels = view.GetLogicalDescendants()
                .OfType<TextBlock>()
                .Select(static textBlock => textBlock.Text)
                .ToArray();
            var controls = view.GetLogicalDescendants().OfType<Control>().ToArray();

            Assert.Contains(MovieFileOutputStrings.SettingsHeading, labels);
            Assert.Contains(MovieFileOutputStrings.FilePath, labels);
            Assert.Contains(MovieFileOutputStrings.FramesPerSecond, labels);
            Assert.Contains(MovieFileOutputStrings.FourCc, labels);
            Assert.Contains(controls.OfType<CheckBox>(), control => Equals(control.Content, MovieFileOutputStrings.StartOnFlowStart));
            Assert.Contains(controls.OfType<CheckBox>(), control => Equals(control.Content, MovieFileOutputStrings.OverwriteExisting));
        }, CancellationToken.None);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task DeleteNode_ResponsePolylineRemainsMeasurable(bool useFilter, bool useContextMenu)
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            INodeFactory factory = useFilter ? new FilterTSNodeFactory() : new CameraInputImageNodeFactory();
            var viewModel = new FlowEditorViewModel(
                [factory],
                new FlowRunner([factory]),
                new ProjectFileService());
            var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);
            viewModel.SelectedNode = node;
            var view = new FlowEditorView { DataContext = viewModel };
            var response = Assert.Single(view.GetLogicalDescendants().OfType<Polyline>());
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(node.FilterTSResponsePoints, response.Points);

            if (useContextMenu)
            {
                viewModel.DeleteNodeCommand.Execute(node);
            }
            else
            {
                viewModel.DeleteSelectedCommand.Execute(null);
            }

            Dispatcher.UIThread.RunJobs();

            Assert.Empty(viewModel.Nodes);
            Assert.Null(viewModel.SelectedNode);
            Assert.NotNull(response.Points);
            Assert.Empty(response.Points);
            response.Measure(new Size(248, 72));
        }, CancellationToken.None);
    }

    [Fact]
    public async Task NoSelection_ResponsePolylineRemainsMeasurable()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new FilterTSNodeFactory();
            var viewModel = new FlowEditorViewModel(
                [factory],
                new FlowRunner([factory]),
                new ProjectFileService());
            var view = new FlowEditorView { DataContext = viewModel };
            var response = Assert.Single(view.GetLogicalDescendants().OfType<Polyline>());
            Dispatcher.UIThread.RunJobs();

            Assert.NotNull(response.Points);
            Assert.Empty(response.Points);
            response.Measure(new Size(248, 72));

            var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);
            viewModel.SelectedNode = node;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(node.FilterTSResponsePoints, response.Points);

            var originalPoints = response.Points.ToArray();
            node.FilterTSType = "highPass";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(node.FilterTSResponsePoints, response.Points);
            Assert.False(originalPoints.SequenceEqual(response.Points));

            view.DataContext = null;
            Dispatcher.UIThread.RunJobs();

            Assert.NotNull(response.Points);
            Assert.Empty(response.Points);
            response.InvalidateMeasure();
            response.Measure(new Size(248, 72));
        }, CancellationToken.None);
    }
}
