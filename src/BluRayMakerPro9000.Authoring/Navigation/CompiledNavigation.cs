using BluRayMakerPro9000.Authoring.Bdmv;

namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>The output of <see cref="NavigationCompiler"/>.</summary>
    /// <param name="Index">index.bdmv content.</param>
    /// <param name="MovieObjects">MovieObject.bdmv content.</param>
    /// <param name="ButtonCommands">Commands for every button id.</param>
    /// <param name="MenuObjectIds">Movie object id of each menu, by menu index.</param>
    /// <param name="TitleObjectIds">Movie object id of each title, by 0-based title index.</param>
    public sealed record CompiledNavigation(
        IndexTable Index,
        IReadOnlyList<MovieObject> MovieObjects,
        IReadOnlyDictionary<ushort, IReadOnlyList<HdmvCommand>> ButtonCommands,
        IReadOnlyList<int> MenuObjectIds,
        IReadOnlyList<int> TitleObjectIds);
}
