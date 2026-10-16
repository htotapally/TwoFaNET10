namespace Shared.Models
{
    /// <summary>
    /// Data Transfer Object representing a clean Section record dataset.
    /// </summary>
    /// <param name="SectionId">Maps to the primary key SQL [SectionId]</param>
    /// <param name="SectionName">Maps to the text string SQL [Section]</param>
    /// <param name="DeptId">Maps to the nullable foreign key SQL [DeptId]</param>
    public record SectionDto(
        int SectionId,
        string SectionName,
        int? DeptId
    );
}
