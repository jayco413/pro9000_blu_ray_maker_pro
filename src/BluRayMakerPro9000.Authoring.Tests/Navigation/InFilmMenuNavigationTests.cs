using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Tests.Navigation
{
    /// <summary>Title objects with the in-film menu (ADR-0004): Idle preselected, and the Menu button's commands.</summary>
    public sealed class InFilmMenuNavigationTests
    {
        private static DiscNavigation Navigation(ushort? idle) => new(
            [
                new TitleDefinition(1, [0, 1], new TitleStreamSelection(2, 5), idle),
                new TitleDefinition(2, [0], new TitleStreamSelection(1, 0), idle),
            ],
            [
                new MenuDefinition(100, [new MenuPageDefinition(0, [new MenuButtonDefinition(1, new ShowMenuAction(1))])]),
                new MenuDefinition(101, [new MenuPageDefinition(0,
                [
                    new MenuButtonDefinition(201, new PlayTitleAction(1)),
                    new MenuButtonDefinition(202, new PlayTitleAction(2)),
                ])]),
            ]);

        [Fact]
        public void TitleObjectsSelectIdleRightBeforeThePlaylist()
        {
            CompiledNavigation with = NavigationCompiler.Compile(Navigation(4001));
            CompiledNavigation without = NavigationCompiler.Compile(Navigation(null));

            foreach (int objectId in with.TitleObjectIds)
            {
                IReadOnlyList<HdmvCommand> commands = with.MovieObjects[objectId].Commands;
                int play = commands.ToList().FindIndex(c => c.Group == 0 && c.SubGroup == 2);
                Assert.Equal(HdmvCommands.SetButtonPage(4001, 0), commands[play - 1]);
                List<HdmvCommand> expected = [.. without.MovieObjects[objectId].Commands];
                expected.Insert(play - 1, HdmvCommands.SetButtonPage(4001, 0));
                Assert.Equal(expected, commands);
            }
        }

        [Fact]
        public void MenuButtonCommandsAreTheTitleEndWithoutThePlayAllChain()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(Navigation(4001));
            IReadOnlyList<HdmvCommand> returnCommands = NavigationCompiler.ReturnToMenuCommands();

            foreach (int objectId in compiled.TitleObjectIds)
            {
                IReadOnlyList<HdmvCommand> commands = compiled.MovieObjects[objectId].Commands;
                int play = commands.ToList().FindIndex(c => c.Group == 0 && c.SubGroup == 2);
                Assert.Equal(returnCommands[0], commands[play + 1]); // clear the start mark right after PlayPL
                Assert.Equal(returnCommands.Skip(1), commands.TakeLast(3));
            }

            Assert.Equal(HdmvCommands.JumpTitle(0), returnCommands[^1]);
            Assert.Equal(HdmvCommands.Move(NavigationRegisters.ReturnPending, 1), returnCommands[2]);
        }

        [Fact]
        public void IdleMustNotReuseAMenuButtonId()
        {
            Assert.Throws<ArgumentException>(() => NavigationCompiler.Compile(Navigation(201)));
        }
    }
}
