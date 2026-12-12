namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>composition_state of a display set (interactive-graphics.md section 1).</summary>
    public enum CompositionState
    {
        /// <summary>Normal case: an update within the epoch.</summary>
        Normal = 0,

        /// <summary>Acquisition point: a complete refresh within the epoch.</summary>
        AcquisitionPoint = 1,

        /// <summary>Epoch start: the decoder drops all cached objects and palettes.</summary>
        EpochStart = 2,
    }
}
