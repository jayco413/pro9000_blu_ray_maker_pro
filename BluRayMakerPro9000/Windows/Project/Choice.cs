namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>An item of a drop-down: a value and the text shown for it.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="Value">The value.</param>
    /// <param name="Label">The text shown.</param>
    internal sealed record Choice<T>(T Value, string Label)
    {
        /// <inheritdoc />
        public override string ToString() => Label;
    }
}
