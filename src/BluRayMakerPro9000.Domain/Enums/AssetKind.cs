namespace BluRayMakerPro9000.Domain.Enums
{
    /// <summary>
    /// What an asset is (database <c>asset.asset_kind</c>, constraint <c>ck_asset_asset_kind</c>).
    /// </summary>
    public enum AssetKind
    {
        /// <summary>A video source (<c>video</c>).</summary>
        Video,

        /// <summary>An audio source (<c>audio</c>).</summary>
        Audio,

        /// <summary>A subtitle file (<c>subtitle</c>).</summary>
        Subtitle,

        /// <summary>A still image or menu art (<c>image</c>).</summary>
        Image,

        /// <summary>A font (<c>font</c>).</summary>
        Font,

        /// <summary>A short user-interface sound (<c>sound_effect</c>).</summary>
        SoundEffect,

        /// <summary>A document such as a script or credit list (<c>document</c>).</summary>
        Document,

        /// <summary>Anything else (<c>other</c>).</summary>
        Other,
    }
}
