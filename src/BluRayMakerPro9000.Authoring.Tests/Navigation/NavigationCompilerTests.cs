using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Tests.Navigation
{
    public sealed class NavigationCompilerTests
    {
        private static DiscNavigation PocNavigation()
        {
            return new DiscNavigation(
                [new TitleDefinition(1, [0, 1, 2, 3]), new TitleDefinition(2, [0, 1, 2, 3])],
                [
                    new MenuDefinition(100,
                    [
                        new MenuPageDefinition(0,
                        [
                            new MenuButtonDefinition(1, new PlayTitleAction(1)),
                            new MenuButtonDefinition(2, new PlayTitleAction(2)),
                            new MenuButtonDefinition(3, new ShowMenuAction(1)),
                            new MenuButtonDefinition(4, new PlayAllAction()),
                        ]),
                    ]),
                    new MenuDefinition(101,
                    [
                        new MenuPageDefinition(0,
                        [
                            new MenuButtonDefinition(20, new PlayChapterAction(1, 3)),
                            new MenuButtonDefinition(21, new ShowPageAction(1, 30)),
                            new MenuButtonDefinition(22, new ShowMenuAction(0, 3)),
                        ]),
                        new MenuPageDefinition(1, [new MenuButtonDefinition(30, new PlayChapterAction(2, 4))]),
                    ]),
                ]);
        }

        [Fact]
        public void LaysOutObjectsAndIndex()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(PocNavigation());

            Assert.Equal(6, compiled.MovieObjects.Count);
            Assert.Equal(new[] { 2, 3 }, compiled.MenuObjectIds);
            Assert.Equal(new[] { 4, 5 }, compiled.TitleObjectIds);
            Assert.Equal(0, compiled.Index.FirstPlay.MovieObjectId);
            Assert.Equal(1, compiled.Index.TopMenu.MovieObjectId);
            Assert.Equal(new ushort[] { 4, 5 }, compiled.Index.Titles.Select(t => t.MovieObjectId));
            Assert.True(compiled.MovieObjects[0].MenuCallMask);
            Assert.True(compiled.MovieObjects[4].ResumeIntention);
        }

        [Fact]
        public void EveryObjectEndsInAJumpOrLoop()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(PocNavigation());
            foreach (MovieObject movieObject in compiled.MovieObjects)
            {
                HdmvCommand last = movieObject.Commands[^1];
                bool isGoto = last.Group == 0 && last.SubGroup == 0 && last.BranchOption == 1;
                bool isJump = last.Group == 0 && last.SubGroup == 1;
                Assert.True(isGoto || isJump, "an object must not fall off its end");
            }
        }

        [Fact]
        public void ButtonsNeverPlayPlaylistsAndRememberThemselves()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(PocNavigation());
            foreach ((ushort id, IReadOnlyList<HdmvCommand> commands) in compiled.ButtonCommands)
            {
                Assert.DoesNotContain(commands, c => c.Group == 0 && c.SubGroup == 2 && c.BranchOption <= 2);
            }

            IReadOnlyList<HdmvCommand> chapter = compiled.ButtonCommands[20];
            Assert.Equal(HdmvCommands.Move(NavigationRegisters.ReturnButton, 20), chapter[0]);
            Assert.Equal(HdmvCommands.Move(NavigationRegisters.StartMark, 2), chapter[1]);
            Assert.Equal(HdmvCommands.JumpTitle(1), chapter[^1]);
            Assert.Equal([HdmvCommands.SetButtonPage(30, 1)], compiled.ButtonCommands[21]);
            Assert.Equal(HdmvCommands.JumpObject(2), compiled.ButtonCommands[22][^1]);
        }

        [Fact]
        public void ButtonsOnLaterPagesRememberThePageZeroButtonThatOpensTheirPage()
        {
            // Button 30 sits on page 1; players reopen menus on page 0, so it remembers button 21 (Show page 1).
            CompiledNavigation compiled = NavigationCompiler.Compile(PocNavigation());
            Assert.Equal(HdmvCommands.Move(NavigationRegisters.ReturnButton, 21), compiled.ButtonCommands[30][0]);
        }

        [Fact]
        public void TitlesChainForPlayAllAndReturnThroughTheTopMenuObject()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(PocNavigation());
            IReadOnlyList<HdmvCommand> title1 = compiled.MovieObjects[4].Commands;
            Assert.Equal(HdmvCommands.PlayPlaylistAtMark(HdmvOperand.Immediate(1), HdmvOperand.Gpr(NavigationRegisters.StartMark)), title1[0]);
            Assert.Contains(HdmvCommands.JumpTitle(2), title1);
            Assert.Equal(HdmvCommands.JumpTitle(0), title1[^1]);
            Assert.DoesNotContain(HdmvCommands.JumpTitle(3), compiled.MovieObjects[5].Commands);

            IReadOnlyList<HdmvCommand> topMenu = compiled.MovieObjects[1].Commands;
            Assert.Contains(HdmvCommands.JumpObject(3), topMenu);
            Assert.Equal(HdmvCommands.JumpObject(2), topMenu[^1]);
        }

        [Fact]
        public void RejectsDuplicateButtonsAndDanglingReferences()
        {
            DiscNavigation navigation = PocNavigation();
            DiscNavigation duplicate = navigation with
            {
                Menus = [navigation.Menus[0], new MenuDefinition(101, [new MenuPageDefinition(0, [new MenuButtonDefinition(1, new PlayTitleAction(1))])])],
            };
            Assert.Throws<ArgumentException>(() => NavigationCompiler.Compile(duplicate));

            DiscNavigation dangling = navigation with
            {
                Menus = [new MenuDefinition(100, [new MenuPageDefinition(0, [new MenuButtonDefinition(1, new PlayChapterAction(2, 9))])])],
            };
            Assert.Throws<ArgumentException>(() => NavigationCompiler.Compile(dangling));
        }
    }
}
