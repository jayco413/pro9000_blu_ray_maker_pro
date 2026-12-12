namespace BluRayMakerPro9000.AppSupport.Credentials
{
    /// <summary>
    /// Supplies secrets by target name. Implementations never log, print or put a secret in an exception.
    /// </summary>
    public interface ISecretSource
    {
        /// <summary>Returns the secret stored under <paramref name="target"/>, or <c>null</c> when there is none.</summary>
        string? ReadSecret(string target);
    }
}
