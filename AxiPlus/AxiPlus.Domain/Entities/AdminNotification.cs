using AxiPlus.Domain.Common;

namespace AxiPlus.Domain.Entities;

public class AdminNotification : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string Type { get; set; } = "Info";

    public Guid? RelatedBatchId { get; set; }

    public Batch? RelatedBatch { get; set; }

    public bool IsRead { get; set; }

    public DateTime? ReadAt { get; set; }
}

