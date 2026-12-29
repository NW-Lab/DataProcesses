using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;

/// <summary>
/// Creates Image File Output runtime instances with their persisted settings.
/// </summary>
public sealed class ImageFileOutputNodeFactory : IConfiguredNodeFactory
{
    private readonly Action<string, ImageFrame>? writeImage;

    public ImageFileOutputNodeFactory(Action<string, ImageFrame>? writeImage = null)
    {
        this.writeImage = writeImage;
    }

    public NodeDefinition Definition => ImageFileOutputBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new ImageFileOutputNode(ImageFileOutputSettings.Default, writeImage);
    }

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        ArgumentNullException.ThrowIfNull(settingsJson);
        return new ImageFileOutputNode(ImageFileOutputSettings.FromJson(settingsJson), writeImage);
    }
}
