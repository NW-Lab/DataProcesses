using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;

/// <summary>
/// Creates independent runtime instances of the ImageDisplay Block.
/// </summary>
public sealed class ImageOutputNodeFactory : IConfiguredNodeFactory
{
    private readonly Action<string, ImageFrame, ImageOutputSettings, bool>? showImage;
    private readonly Action<string>? destroyWindow;

    public ImageOutputNodeFactory(
        Action<string, ImageFrame, ImageOutputSettings, bool>? showImage = null,
        Action<string>? destroyWindow = null)
    {
        this.showImage = showImage;
        this.destroyWindow = destroyWindow;
    }

    public NodeDefinition Definition => ImageOutputBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new ImageOutputNode(nodeId, ImageOutputSettings.Default, showImage, destroyWindow);
    }

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        ArgumentNullException.ThrowIfNull(settingsJson);
        return new ImageOutputNode(nodeId, ImageOutputSettings.FromJson(settingsJson), showImage, destroyWindow);
    }
}

