namespace CloudStorageNet.Models;

public class Friend
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public User User { get; set; } = null!;

    public string FriendUserId { get; set; } = string.Empty;
    public User FriendUser { get; set; } = null!;

    // Other properties (status, created, etc) stay as they are
}
