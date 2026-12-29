using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;

/// <summary>
/// Writes image frames into a configured movie file.
/// </summary>
public interface IMovieFileWriter : IDisposable
{
    void Write(ImageFrame image);
}
