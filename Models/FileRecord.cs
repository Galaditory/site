using System;

namespace CloudStorageNet.Models;

public class FileRecord
{
    public int Id { get; set; }

    // Foreign key to Identity User (string Id)
    public string UserId { get; set; } = string.Empty;
    public User User { get; set; } = null!;

    // Stored file name on disk
    public string Filename { get; set; } = string.Empty;

    // Original name uploaded by the user
    public string OriginalName { get; set; } = string.Empty;

    // File size in bytes
    public long Size { get; set; }

    // When it was uploaded
    public DateTime UploadedAt { get; set; }

    // Public sharing flags
    public bool IsPublic { get; set; }
    public string? PublicToken { get; set; }
}
