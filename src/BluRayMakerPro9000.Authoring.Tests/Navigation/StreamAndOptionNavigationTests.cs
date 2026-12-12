using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Tests.Navigation
{
    /// <summary>Audio/subtitle choice registers, title stream selection and the radio-option page commands.</summary>
    public sealed class StreamAndOptionNavigationTests
    {
        private static readonly HdmvOperand AudioChoice = HdmvOperand.Gpr(NavigationRegisters.AudioChoice);
        private static readonly HdmvOperand SubtitleChoice = HdmvOperand.Gpr(NavigationRegisters.SubtitleChoice);

        // Menu: page 0 opens the options page (page 1) on its sync button; page 1 has two subtitle options (off, eng)
        // with indicator groups (off-state 11/13, on-state 12/14), two audio options, the sync button and Back.
        private static DiscNavigation OptionsDisc(TitleStreamSelection? streams = null, MenuAction? syncOverride = null)
        {
            MenuAction sync = syncOverride ?? new SyncOptionsAction(
                [
                    new OptionState(6, 0, 12, 20),
                    new OptionState(6, 1, 14, 21),
                    new OptionState(5, 1, 16),
                    new OptionState(5, 2, 18),
                ],
                20);
            return new DiscNavigation(
                [new TitleDefinition(1, [0, 1], streams ?? new TitleStreamSelection(2, 5))],
                [
                    new MenuDefinition(100,
                    [
                        new MenuPageDefinition(0,
                        [
                            new MenuButtonDefinition(1, new PlayTitleAction(1)),
                            new MenuButtonDefinition(2, new ShowPageAction(1, 30)),
                        ]),
                        new MenuPageDefinition(1,
                        [
                            new MenuButtonDefinition(11, new NoAction()),
                            new MenuButtonDefinition(12, new NoAction()),
                            new MenuButtonDefinition(13, new NoAction()),
                            new MenuButtonDefinition(14, new NoAction()),
                            new MenuButtonDefinition(15, new NoAction()),
                            new MenuButtonDefinition(16, new NoAction()),
                            new MenuButtonDefinition(17, new NoAction()),
                            new MenuButtonDefinition(18, new NoAction()),
                            new MenuButtonDefinition(20, new SelectOptionAction(6, 0, 12, [13])),
                            new MenuButtonDefinition(21, new SelectOptionAction(6, 1, 14, [11])),
                            new MenuButtonDefinition(22, new SelectOptionAction(5, 1, 16, [17])),
                            new MenuButtonDefinition(23, new SelectOptionAction(5, 2, 18, [15])),
                            new MenuButtonDefinition(30, sync),
                            new MenuButtonDefinition(31, new ShowPageAction(0, 2)),
                        ]),
                    ]),
                ]);
        }

        [Fact]
        public void FirstPlayInitialisesTheChoiceRegisters()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(OptionsDisc());
            IReadOnlyList<HdmvCommand> firstPlay = compiled.MovieObjects[0].Commands;

            Assert.Contains(HdmvCommands.Move(NavigationRegisters.AudioChoice, 1), firstPlay);
            Assert.Contains(HdmvCommands.Move(NavigationRegisters.SubtitleChoice, 0), firstPlay);
            Assert.True(firstPlay.ToList().IndexOf(HdmvCommands.Move(NavigationRegisters.SubtitleChoice, 0)) < firstPlay.Count - 1);
        }

        [Fact]
        public void TitleSetsAudioThenSubtitlesBeforePlaying()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(OptionsDisc());
            IReadOnlyList<HdmvCommand> title = compiled.MovieObjects[compiled.TitleObjectIds[0]].Commands;

            List<HdmvCommand> expected =
            [
                HdmvCommands.SetStream(1, null, false, null, null),
                HdmvCommands.Equal(AudioChoice, HdmvOperand.Immediate(2)),
                HdmvCommands.SetStream(2, null, false, null, null),
                HdmvCommands.Equal(SubtitleChoice, HdmvOperand.Immediate(0)),
                HdmvCommands.SetStream(null, 1, false, null, null),
            ];
            for (int pg = 1; pg <= 5; pg++)
            {
                expected.Add(HdmvCommands.Equal(SubtitleChoice, HdmvOperand.Immediate((uint)pg)));
                expected.Add(HdmvCommands.SetStream(null, pg, true, null, null));
            }

            Assert.Equal(expected, title.Take(expected.Count));
            Assert.Equal(
                HdmvCommands.PlayPlaylistAtMark(HdmvOperand.Immediate(1), HdmvOperand.Gpr(NavigationRegisters.StartMark)),
                title[expected.Count]);
        }

        [Fact]
        public void TitleWithoutSubtitlesTurnsDisplayOffOnly()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(OptionsDisc(new TitleStreamSelection(1, 0)));
            IReadOnlyList<HdmvCommand> title = compiled.MovieObjects[compiled.TitleObjectIds[0]].Commands;

            Assert.Equal(HdmvCommands.SetStream(1, null, false, null, null), title[0]);
            Assert.Equal(
                HdmvCommands.PlayPlaylistAtMark(HdmvOperand.Immediate(1), HdmvOperand.Gpr(NavigationRegisters.StartMark)),
                title[1]);
        }

        [Fact]
        public void TitleWithoutSelectionLeavesStreamsAlone()
        {
            DiscNavigation disc = OptionsDisc() with { Titles = [new TitleDefinition(1, [0, 1])] };
            CompiledNavigation compiled = NavigationCompiler.Compile(disc);

            Assert.Equal(
                HdmvCommands.PlayPlaylistAtMark(HdmvOperand.Immediate(1), HdmvOperand.Gpr(NavigationRegisters.StartMark)),
                compiled.MovieObjects[compiled.TitleObjectIds[0]].Commands[0]);
        }

        [Fact]
        public void SelectOptionStoresTheValueAndSwitchesIndicators()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(OptionsDisc());

            Assert.Equal(
                [HdmvCommands.Move(6, 1), HdmvCommands.EnableButton(14), HdmvCommands.EnableButton(11)],
                compiled.ButtonCommands[21]);
            Assert.Empty(compiled.ButtonCommands[11]);
        }

        [Fact]
        public void SyncMarksEveryChoiceThenFocusesWithSetButtonPageLast()
        {
            CompiledNavigation compiled = NavigationCompiler.Compile(OptionsDisc());
            IReadOnlyList<HdmvCommand> sync = compiled.ButtonCommands[30];

            List<HdmvCommand> expected =
            [
                HdmvCommands.Equal(SubtitleChoice, HdmvOperand.Immediate(0)), HdmvCommands.EnableButton(12),
                HdmvCommands.Equal(SubtitleChoice, HdmvOperand.Immediate(1)), HdmvCommands.EnableButton(14),
                HdmvCommands.Equal(AudioChoice, HdmvOperand.Immediate(1)), HdmvCommands.EnableButton(16),
                HdmvCommands.Equal(AudioChoice, HdmvOperand.Immediate(2)), HdmvCommands.EnableButton(18),
                HdmvCommands.Equal(SubtitleChoice, HdmvOperand.Immediate(0)), HdmvCommands.SetButtonPage(20, null),
                HdmvCommands.Equal(SubtitleChoice, HdmvOperand.Immediate(1)), HdmvCommands.SetButtonPage(21, null),
                HdmvCommands.SetButtonPage(20, null),
            ];
            Assert.Equal(expected, sync);
        }

        [Fact]
        public void OptionIndicatorsMustBeOnTheOptionsPage()
        {
            DiscNavigation disc = OptionsDisc(syncOverride: new SyncOptionsAction([new OptionState(6, 0, 1)], 20));

            ArgumentException error = Assert.Throws<ArgumentException>(() => NavigationCompiler.Compile(disc));
            Assert.Contains("button 1", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void ChoicesCannotUseCompilerRegisters()
        {
            DiscNavigation disc = OptionsDisc(syncOverride: new SyncOptionsAction([new OptionState(NavigationRegisters.ReturnMenu, 0, 12)], 20));

            Assert.Throws<ArgumentException>(() => NavigationCompiler.Compile(disc));
        }

        [Fact]
        public void RejectsImpossibleStreamCounts()
        {
            Assert.Throws<ArgumentException>(() => NavigationCompiler.Compile(OptionsDisc(new TitleStreamSelection(0, 5))));
        }
    }
}
