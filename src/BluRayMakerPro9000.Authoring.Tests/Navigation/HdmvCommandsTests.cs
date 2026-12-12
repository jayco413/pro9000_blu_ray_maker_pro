using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Navigation
{
    public sealed class HdmvCommandsTests
    {
        public static TheoryData<string, string> Encodings()
        {
            HdmvOperand r5 = HdmvOperand.Gpr(5);
            HdmvOperand three = HdmvOperand.Immediate(3);
            return new TheoryData<string, string>
            {
                // First 4 bytes per hdmv-navigation.md section 2 tables; full 12 bytes where the doc gives them.
                { Hex.Format(HdmvCommands.Nop().ToBytes()), "000000000000000000000000" },
                { Hex.Format(HdmvCommands.Goto(7).ToBytes()), "208100000000000700000000" },
                { Hex.Format(HdmvCommands.Break().ToBytes()), "000200000000000000000000" },
                { Hex.Format(HdmvCommands.JumpObject(4).ToBytes()), "218000000000000400000000" },
                { Hex.Format(HdmvCommands.JumpTitle(1).ToBytes()), "218100000000000100000000" },
                { Hex.Format(HdmvCommands.CallObject(HdmvOperand.Immediate(2)).ToBytes()), "218200000000000200000000" },
                { Hex.Format(HdmvCommands.CallTitle(HdmvOperand.Immediate(2)).ToBytes()), "218300000000000200000000" },
                { Hex.Format(HdmvCommands.Resume().ToBytes()), "010400000000000000000000" },
                { Hex.Format(HdmvCommands.PlayPlaylist(10).ToBytes()), "228000000000000a00000000" },
                { Hex.Format(HdmvCommands.PlayPlaylistAtPlayItem(HdmvOperand.Immediate(1), HdmvOperand.Immediate(2)).ToBytes()), "42c100000000000100000002" },
                { Hex.Format(HdmvCommands.PlayPlaylistAtMark(HdmvOperand.Immediate(1), HdmvOperand.Gpr(1)).ToBytes()), "428200000000000100000001" },
                { Hex.Format(HdmvCommands.TerminatePlaylist().ToBytes()), "020300000000000000000000" },
                { Hex.Format(HdmvCommands.LinkPlayItem(HdmvOperand.Immediate(1)).ToBytes()), "228400000000000100000000" },
                { Hex.Format(HdmvCommands.LinkMark(HdmvOperand.Immediate(3)).ToBytes()), "228500000000000300000000" },
                { Hex.Format(HdmvCommands.BitCompare(r5, three).ToBytes()), "484001000000000500000003" },
                { Hex.Format(HdmvCommands.Equal(r5, three).ToBytes()), "484002000000000500000003" },
                { Hex.Format(HdmvCommands.NotEqual(r5, three).ToBytes()), "484003000000000500000003" },
                { Hex.Format(HdmvCommands.GreaterOrEqual(r5, three).ToBytes()), "484004000000000500000003" },
                { Hex.Format(HdmvCommands.Greater(r5, three).ToBytes()), "484005000000000500000003" },
                { Hex.Format(HdmvCommands.LessOrEqual(r5, three).ToBytes()), "484006000000000500000003" },
                { Hex.Format(HdmvCommands.Less(r5, three).ToBytes()), "484007000000000500000003" },
                { Hex.Format(HdmvCommands.Move(1, 7).ToBytes()), "504000010000000100000007" },
                { Hex.Format(HdmvCommands.Move(HdmvOperand.Gpr(2), HdmvOperand.Psr(10)).ToBytes()), "50000001000000028000000a" },
                { Hex.Format(HdmvCommands.Swap(HdmvOperand.Gpr(1), HdmvOperand.Gpr(2)).ToBytes()), "500000020000000100000002" },
                { Hex.Format(HdmvCommands.Add(r5, three).ToBytes()), "504000030000000500000003" },
                { Hex.Format(HdmvCommands.Subtract(r5, three).ToBytes()), "504000040000000500000003" },
                { Hex.Format(HdmvCommands.ShiftRight(r5, three).ToBytes()), "5040000f0000000500000003" },
                { Hex.Format(HdmvCommands.SetStream(1, 1, true, null, null).ToBytes()), "51c000018001c00100000000" },
                { Hex.Format(HdmvCommands.SetNavigationTimer(3, 60).ToBytes()), "51c00002000000030000003c" },
                { Hex.Format(HdmvCommands.SetButtonPage(5, 1).ToBytes()), "51c000038000000580000001" },
                { Hex.Format(HdmvCommands.SetButtonPage(null, 2, skipOutEffects: true).ToBytes()), "51c0000300000000c0000002" },
                { Hex.Format(HdmvCommands.SetButtonFromRegister(2).ToBytes()), "514000038000000200000000" },
                { Hex.Format(HdmvCommands.EnableButton(3).ToBytes()), "318000040000000300000000" },
                { Hex.Format(HdmvCommands.DisableButton(3).ToBytes()), "318000050000000300000000" },
                { Hex.Format(HdmvCommands.PopUpMenuOff().ToBytes()), "110000070000000000000000" },
                { Hex.Format(HdmvCommands.StillOn().ToBytes()), "110000080000000000000000" },
                { Hex.Format(HdmvCommands.StillOff().ToBytes()), "110000090000000000000000" },
            };
        }

        [Theory]
        [MemberData(nameof(Encodings))]
        public void EncodesCanonically(string actual, string expected)
        {
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void ParseIsTheInverseOfEncode()
        {
            HdmvCommand[] commands =
            [
                HdmvCommands.Move(HdmvOperand.Gpr(2), HdmvOperand.Psr(10)),
                HdmvCommands.PlayPlaylistAtMark(HdmvOperand.Immediate(1), HdmvOperand.Gpr(0)),
                HdmvCommands.Break(),
                HdmvCommands.SetButtonFromRegister(3),
            ];
            foreach (HdmvCommand command in commands)
            {
                Assert.Equal(command, HdmvCommand.Parse(command.ToBytes()));
            }
        }

        [Fact]
        public void SetCommandsRefuseNonGprDestinations()
        {
            Assert.Throws<ArgumentException>(() => HdmvCommands.Move(HdmvOperand.Psr(1), HdmvOperand.Immediate(0)));
            Assert.Throws<ArgumentException>(() => HdmvCommands.Move(HdmvOperand.Immediate(1), HdmvOperand.Immediate(0)));
        }
    }
}
