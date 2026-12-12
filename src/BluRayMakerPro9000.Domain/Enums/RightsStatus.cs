namespace BluRayMakerPro9000.Domain.Enums
{
    /// <summary>
    /// Rights clearance of an asset (database <c>asset.rights_status</c>, constraint <c>ck_asset_rights_status</c>).
    /// </summary>
    public enum RightsStatus
    {
        /// <summary>Not yet established (<c>unknown</c>).</summary>
        Unknown,

        /// <summary>Owned by the disc's producer (<c>owned</c>).</summary>
        Owned,

        /// <summary>Used under a license (<c>licensed</c>).</summary>
        Licensed,

        /// <summary>Used under an open license (<c>open_license</c>).</summary>
        OpenLicense,

        /// <summary>Must be cleared before release (<c>needs_clearance</c>).</summary>
        NeedsClearance,

        /// <summary>Must not be used (<c>excluded</c>).</summary>
        Excluded,
    }
}
