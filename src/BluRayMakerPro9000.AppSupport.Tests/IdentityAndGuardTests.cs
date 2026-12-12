using BluRayMakerPro9000.AppSupport.Identity;
using BluRayMakerPro9000.AppSupport.Safety;
using BluRayMakerPro9000.AppSupport.Tests.Fakes;

namespace BluRayMakerPro9000.AppSupport.Tests
{
    public class IdentityAndGuardTests
    {
        [Fact]
        public void TheActorIsTheWindowsUserAtTheMachine()
        {
            Assert.Equal("someone@WORKSTATION:cli", ActorIdentity.Resolve(new FakeEnvironment(), "cli").Value);
        }

        [Fact]
        public void AnAgentSessionIsRecordedAsAnAgent()
        {
            FakeEnvironment environment = new();
            environment.Variables[ActorIdentity.AgentSessionVariable] = "claude 01LSw";

            Assert.Equal("agent:claude_01LSw", ActorIdentity.Resolve(environment, "cli").Value);
        }

        [Fact]
        public void ActorTextIsSafeInsideAStartupOption()
        {
            Assert.Equal("DOMAIN_Jane_Doe@PC-1:gui", ActorIdentity.ForUser("DOMAIN\\Jane Doe", "PC-1", "gui").Value);
            Assert.Equal("unknown@unknown:cli", ActorIdentity.ForUser("  ", "", "cli").Value);
        }

        [Theory]
        [InlineData("S:/Shared/Studio/final harbor lights.dv", true)]
        [InlineData("T:/Archive", true)]
        [InlineData("T:/Archive/harbor/final/x.mp4", true)]
        [InlineData("T:/Archive2/x", false)]
        [InlineData("W:/bdmaker/sample-disc/x.264", false)]
        [InlineData("D:/Films/01/source/x.dv", true)]
        [InlineData("W:/bdmaker-work/out.json", false)]
        public void TheGuardMatchesWholePathSegmentsCaseInsensitively(string path, bool readOnly)
        {
            ReadOnlyRootGuard guard = new(["S:/", "T:/Archive", "D:/Films/"]);

            Assert.Equal(readOnly, guard.IsReadOnly(path));
        }

        [WindowsFact]
        public void OnWindowsBackslashesSeparateSegmentsToo()
        {
            ReadOnlyRootGuard guard = new(["S:/"]);

            Assert.True(guard.IsReadOnly("s:\\x"));
        }

        [Fact]
        public void TheGuardRefusesWritesWithTheRootNamed()
        {
            ReadOnlyRootGuard guard = new(["T:/NightTrain"]);

            ReadOnlySourceException exception = Assert.Throws<ReadOnlySourceException>(() => guard.EnsureWritable("T:/NightTrain/renders/new.json"));

            Assert.Contains("T:" + Path.DirectorySeparatorChar + "NightTrain", exception.Message, StringComparison.Ordinal);
            guard.EnsureWritable("W:/bdmaker/sample-disc/project.json");
        }

        [Theory]
        [InlineData("Development", "bdmaker_dev", null, true)]
        [InlineData("LocalDevelopment", "bdmaker_dev", null, true)]
        [InlineData("Development", "bdmaker", null, false)]
        [InlineData("Development", "bdmaker", "bdmaker", false)]
        [InlineData("Production", "bdmaker", null, false)]
        [InlineData("Production", "bdmaker", "bdmaker_dev", false)]
        [InlineData("Production", "bdmaker", "bdmaker", true)]
        [InlineData("Production", "other_db", null, false)]
        [InlineData("Production", "other_db", "other_db", true)]
        public void ProductionWritesNeedTheProductionEnvironmentAndConfirmation(string environment, string database, string? confirm, bool allowed)
        {
            string? refusal = ProductionDatabaseGuard.CheckWrite(environment, database, confirm);

            Assert.Equal(allowed, refusal is null);
            if (!allowed)
            {
                Assert.Contains("--confirm-database", refusal, StringComparison.Ordinal);
            }
        }
    }
}
