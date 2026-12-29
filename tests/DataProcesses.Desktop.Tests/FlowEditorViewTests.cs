using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.Threading;

using DataProcesses.Desktop.Resources;
using DataProcesses.Desktop.Services;
using DataProcesses.Desktop.ViewModels;
using DataProcesses.Desktop.Views;
using DataProcesses.Engine;
using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.FilterTS;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;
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
    public async Task ImageOutputInspector_ShowsLocalizedOpenCvWindowSettings()
    {
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApplication));
        await session.Dispatch(() =>
        {
            var factory = new ImageOutputNodeFactory((_, _, _, _) => { }, _ => { });
            var viewModel = new FlowEditorViewModel(
                [factory],
                new FlowRunner([factory]),
                new ProjectFileService());
            var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);
            node.ImageOutputWindowMode = "Normal";
            node.ImageOutputWindowWidth = 1280;
            node.ImageOutputWindowHeight = 720;
            viewModel.SelectedNode = node;
            var view = new FlowEditorView { DataContext = viewModel };
            Dispatcher.UIThread.RunJobs();

            var labels = view.GetLogicalDescendants()
                .OfType<TextBlock>()
                .Select(static textBlock => textBlock.Text)
                .ToArray();
            var sizes = view.GetLogicalDescendants()
                .OfType<NumericUpDown>()
                .Where(static control => control.Value is 1280 or 720)
                .Select(static control => control.Value)
                .ToArray();

            Assert.Contains(ImageOutputStrings.SettingsHeading, labels);
            Assert.Contains(ImageOutputStrings.WindowName, labels);
            Assert.Contains(ImageOutputStrings.WindowMode, labels);
            Assert.Contains(ImageOutputStrings.WindowWidth, labels);
            Assert.Contains(ImageOutputStrings.WindowHeight, labels);
            Assert.Contains(1280, sizes);
            Assert.Contains(720, sizes);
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
