namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>The rule a <see cref="PlanIssue"/> breaks.</summary>
    public enum PlanIssueCode
    {
        /// <summary>The plan's top menu index names no menu.</summary>
        InvalidTopMenu,

        /// <summary>A button id is used more than once on the disc.</summary>
        DuplicateButtonId,

        /// <summary>A menu uses a page id twice, or lacks page 0.</summary>
        InvalidPages,

        /// <summary>A page's default button is not on the page.</summary>
        InvalidDefaultButton,

        /// <summary>A neighbor id (up, down, left, right) names no button of the page.</summary>
        MissingNeighbor,

        /// <summary>A button with an action cannot be reached from the page's default or arrival buttons.</summary>
        UnreachableButton,

        /// <summary>An action names a menu that does not exist.</summary>
        MissingMenu,

        /// <summary>An action names a page its menu lacks.</summary>
        MissingPage,

        /// <summary>An action names a title that does not exist.</summary>
        MissingTitle,

        /// <summary>An action names a chapter its title lacks.</summary>
        MissingChapter,

        /// <summary>An action names a button that is not where it must be (target page, same page, page 0).</summary>
        MissingButton,

        /// <summary>An action lacks a field its type needs.</summary>
        MissingActionField,

        /// <summary>An action has an unknown type.</summary>
        UnknownAction,

        /// <summary>A choice register is outside r5-r4095 (r0-r4 belong to the navigation compiler).</summary>
        InvalidRegister,

        /// <summary>A restorePage button is not on page 0, or a menu has more than one.</summary>
        InvalidRestorePage,

        /// <summary>A button or hint lies (partly) outside its graphics plane, or has no area.</summary>
        OutOfFrame,

        /// <summary>Two buttons of a page that can show at the same time overlap.</summary>
        Overlap,

        /// <summary>An image file named by the plan does not exist.</summary>
        MissingImage,

        /// <summary>An image file's length is not width x height x 4.</summary>
        ImageSizeMismatch,

        /// <summary>A menu's video or audio file does not exist.</summary>
        MissingMedia,

        /// <summary>A title's chapters are not numbered 1..n from 0 s in increasing time, or its stream counts are invalid.</summary>
        InvalidTitle,

        /// <summary>The in-film menu's ids clash or its interval is not positive.</summary>
        InvalidInFilmMenu,
    }
}
