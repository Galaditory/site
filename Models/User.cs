using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;

namespace CloudStorageNet.Models;

public class User : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;

    public ICollection<Friendship> Friendships { get; set; } = new List<Friendship>();
    public ICollection<FriendRequest> SentFriendRequests { get; set; } = new List<FriendRequest>();
    public ICollection<FriendRequest> ReceivedFriendRequests { get; set; } = new List<FriendRequest>();
}
