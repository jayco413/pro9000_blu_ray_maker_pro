namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// Trigger-maintained audit columns of a stored row: <c>"&lt;session_user&gt;/&lt;actor&gt;"</c> and the time of
    /// creation and last change (database partial 020).
    /// </summary>
    /// <param name="CreatedBy">Who created the row.</param>
    /// <param name="CreatedDate">When the row was created.</param>
    /// <param name="ModifiedBy">Who last changed the row.</param>
    /// <param name="ModifiedDate">When the row was last changed.</param>
    public sealed record AuditInfo(string CreatedBy, DateTimeOffset CreatedDate, string ModifiedBy, DateTimeOffset ModifiedDate);
}
