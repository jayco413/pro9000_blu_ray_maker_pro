using System.Text;

namespace BluRayMakerPro9000.AppSupport.Identity
{
    /// <summary>
    /// The self-reported actor written into <c>created_by</c>/<c>modified_by</c> through the session setting
    /// <c>bluray_studio.actor</c>: <c>&lt;windows-user&gt;@&lt;machine&gt;:&lt;channel&gt;</c>, or
    /// <c>agent:&lt;session&gt;</c> for agent runs (STUDIO_DATABASE_GUIDELINES.md section 4). Attribution only.
    /// </summary>
    public sealed record ActorIdentity
    {
        /// <summary>The environment variable an agent sets to identify its session.</summary>
        public const string AgentSessionVariable = "BDMAKER_AGENT_SESSION";

        private ActorIdentity(string value)
        {
            Value = value;
        }

        /// <summary>Gets the actor text (only letters, digits and <c>@ : . _ -</c>).</summary>
        public string Value { get; }

        /// <summary>Creates the actor of a person at a machine using a channel (<c>cli</c>, <c>gui</c>).</summary>
        public static ActorIdentity ForUser(string userName, string machineName, string channel)
        {
            return new ActorIdentity($"{Clean(userName)}@{Clean(machineName)}:{Clean(channel)}");
        }

        /// <summary>Creates the actor of an agent session.</summary>
        public static ActorIdentity ForAgent(string session)
        {
            return new ActorIdentity($"agent:{Clean(session)}");
        }

        /// <summary>
        /// Resolves the actor: an agent session when <see cref="AgentSessionVariable"/> is set, else the Windows user
        /// at this machine.
        /// </summary>
        public static ActorIdentity Resolve(Environment.IEnvironmentReader environment, string channel)
        {
            ArgumentNullException.ThrowIfNull(environment);
            string? session = environment.GetVariable(AgentSessionVariable);
            return string.IsNullOrWhiteSpace(session)
                ? ForUser(environment.UserName, environment.MachineName, channel)
                : ForAgent(session);
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return Value;
        }

        /// <summary>
        /// Keeps the actor safe inside a startup option (<c>-c bluray_studio.actor=...</c>), where spaces and
        /// backslashes would need escaping: anything else becomes <c>_</c>.
        /// </summary>
        private static string Clean(string text)
        {
            StringBuilder builder = new(text.Length);
            foreach (char c in text.Trim())
            {
                builder.Append(char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-' ? c : '_');
            }

            return builder.Length == 0 ? "unknown" : builder.ToString();
        }
    }
}
