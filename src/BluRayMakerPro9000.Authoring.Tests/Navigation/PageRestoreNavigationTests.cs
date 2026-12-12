using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Navigation
{
    /// <summary>Page tracking (r7/r8) and the page-restore button that survives a menu-clip loop.</summary>
    public sealed class PageRestoreNavigationTests
    {
        private static readonly HdmvOperand ResumePage = HdmvOperand.Gpr(NavigationRegisters.ResumePage);

        // Menu 0 (main): one button to menu 1. Menu 1: page 0 with Play, Chapters (to page 1 on button 20) and the
        // restore button 9; page 1 with a chapter button and Back.
        private static DiscNavigation Disc(ushort? chaptersTarget = 20, bool restore = true)
        {
            List<MenuButtonDefinition> page0 =
            [
                new MenuButtonDefinition(5, new PlayTitleAction(1)),
                new MenuButtonDefinition(6, new ShowPageAction(1, chaptersTarget)),
            ];
            if (restore)
            {
                page0.Add(new MenuButtonDefinition(9, new RestorePageAction()));
            }

            return new DiscNavigation(
                [new TitleDefinition(1, [0, 1])],
                [
                    new MenuDefinition(100, [new MenuPageDefinition(0, [new MenuButtonDefinition(1, new ShowMenuAction(1))])]),
                    new MenuDefinition(101,
                    [
                        new MenuPageDefinition(0, page0),
                        new MenuPageDefinition(1,
                        [
                            new MenuButtonDefinition(20, new PlayChapterAction(1, 2)),
                            new MenuButtonDefinition(21, new ShowPageAction(0, 6)),
                        ]),
                    ]),
                ]);
        }

        [Fact]
        public void MenuObjectPreselectsTheRestoreButtonWhenAPageIsStored()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(Disc());
            IReadOnlyList<HdmvCommand> menu = compiled.MovieObjects[compiled.MenuObjectIds[1]].Commands;

            Assert.Equal(
            [
                HdmvCommands.Move(NavigationRegisters.ReturnMenu, 1),
                HdmvCommands.SetButtonFromRegister(NavigationRegisters.ReturnButton),
                HdmvCommands.NotEqual(ResumePage, HdmvOperand.Immediate(0)),
                HdmvCommands.SetButtonPage(9, null),
                HdmvCommands.PlayPlaylist(101),
                HdmvCommands.Goto(2),
            ], menu);

            // The main menu has no restore button and keeps the plain loop.
            Assert.Equal(4, compiled.MovieObjects[compiled.MenuObjectIds[0]].Commands.Count);
        }

        [Fact]
        public void RestoreButtonSwitchesToTheStoredPageAndButton()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(Disc());

            HdmvCommand restore = Assert.Single(compiled.ButtonCommands[9]);
            Assert.Equal(HdmvCommands.SetButtonPageFromRegisters(NavigationRegisters.ResumeButton, NavigationRegisters.ResumePage), restore);
            Assert.Equal("51000003800000088000000" + "7", Hex.Format(restore.ToBytes()));
        }

        [Fact]
        public void PageChangesStoreTheirTargetAndLeavingClearsIt()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(Disc());

            Assert.Equal(
                [HdmvCommands.Move(NavigationRegisters.ResumePage, 1), HdmvCommands.Move(NavigationRegisters.ResumeButton, 20), HdmvCommands.SetButtonPage(20, 1)],
                compiled.ButtonCommands[6]);
            Assert.Equal([HdmvCommands.Move(NavigationRegisters.ResumePage, 0), HdmvCommands.SetButtonPage(6, 0)], compiled.ButtonCommands[21]);
            Assert.Equal(HdmvCommands.Move(NavigationRegisters.ResumePage, 0), compiled.ButtonCommands[20][0]);
            Assert.Equal(HdmvCommands.Move(NavigationRegisters.ResumePage, 0), compiled.ButtonCommands[5][0]);
            Assert.Equal(HdmvCommands.Move(NavigationRegisters.ResumePage, 0), compiled.ButtonCommands[1][0]);
        }

        [Fact]
        public void TopMenuAndFirstPlayClearTheStoredPage()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(Disc());
            IReadOnlyList<HdmvCommand> topMenu = compiled.MovieObjects[1].Commands;

            Assert.Equal(HdmvCommands.Move(NavigationRegisters.ResumePage, 0), topMenu[0]);
            Assert.Equal(HdmvCommands.Goto(7), topMenu[4]);
            Assert.Equal(HdmvCommands.Move(NavigationRegisters.ReturnPending, 0), topMenu[7]);
            Assert.Contains(HdmvCommands.Move(NavigationRegisters.ResumePage, 0), compiled.MovieObjects[0].Commands);
        }

        [Fact]
        public void WithoutRestoreButtonsNothingIsTracked()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(Disc(restore: false));

            Assert.Equal([HdmvCommands.SetButtonPage(20, 1)], compiled.ButtonCommands[6]);
            Assert.Equal(HdmvCommands.Goto(6), compiled.MovieObjects[1].Commands[3]);
        }

        [Fact]
        public void TrackedPageChangesMustNameTheirButton()
        {
            Assert.Throws<ArgumentException>(() => NavigationCompiler.Compile(Disc(chaptersTarget: null)));
        }
    }
}
