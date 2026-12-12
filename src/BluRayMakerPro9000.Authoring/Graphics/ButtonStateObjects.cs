namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// The object range drawn for one button state: start == end is a static image; end &gt; start animates the
    /// objects start..end in id order (interactive-graphics.md section 3.4).
    /// </summary>
    /// <param name="StartObjectId">First object id, or 0xFFFF for no graphic.</param>
    /// <param name="EndObjectId">Last object id, or 0xFFFF for no graphic.</param>
    /// <param name="Repeat">Loop the animation (normal and selected states only).</param>
    public sealed record ButtonStateObjects(ushort StartObjectId, ushort EndObjectId, bool Repeat = false)
    {
        /// <summary>No graphic: the button area is cleared in this state.</summary>
        public static ButtonStateObjects None { get; } = new(0xFFFF, 0xFFFF);

        /// <summary>A static image.</summary>
        public static ButtonStateObjects Static(ushort objectId) => new(objectId, objectId);
    }
}
