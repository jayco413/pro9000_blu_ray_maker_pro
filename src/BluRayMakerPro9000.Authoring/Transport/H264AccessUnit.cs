namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>One H.264 access unit (one coded frame) in Annex B byte-stream form, starting with its AUD.</summary>
    /// <param name="Offset">Byte offset of the access unit in the elementary stream.</param>
    /// <param name="Length">Length in bytes.</param>
    /// <param name="IsIdr">True if the frame contains IDR slices (NAL type 5): a random-access point.</param>
    /// <param name="HasParameterSets">True if SPS and PPS are repeated in this access unit.</param>
    public sealed record H264AccessUnit(int Offset, int Length, bool IsIdr, bool HasParameterSets);
}
