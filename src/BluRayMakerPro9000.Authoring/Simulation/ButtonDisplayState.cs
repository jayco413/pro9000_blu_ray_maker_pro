namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>How a button of the current page is drawn.</summary>
    public enum ButtonDisplayState
    {
        /// <summary>Not drawn: not on the current page, or not the enabled button of its overlap group.</summary>
        Hidden,

        /// <summary>Drawn with its normal image.</summary>
        Normal,

        /// <summary>Drawn with its selected image (the button holds the focus).</summary>
        Selected,

        /// <summary>Drawn with its activated image (OK was just pressed on it, or it ran as an auto action).</summary>
        Activated,
    }
}
