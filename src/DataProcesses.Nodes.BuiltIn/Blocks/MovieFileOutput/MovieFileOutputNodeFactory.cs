using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;

/// <summary>
/// Creates Movie File Output runtime instances with their persisted settings.
/// </summary>
public sealed class MovieFileOutputNodeFactory : IConfiguredNodeFactory
{
    private readonly Func<MovieFileOutputSettings, int, int, IMovieFileWriter>? writerFactory;

    public MovieFileOutputNodeFactory(
        Func<MovieFileOutputSettings, int, int, IMovieFileWriter>? writerFactory = null)
    {
        this.writerFactory = writerFactory;
    }

    public NodeDefinition Definition => MovieFileOutputBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new MovieFileOutputNode(MovieFileOutputSettings.Default, writerFactory);
    }

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        ArgumentNullException.ThrowIfNull(settingsJson);
        return new MovieFileOutputNode(MovieFileOutputSettings.FromJson(settingsJson), writerFactory);
    }
}
