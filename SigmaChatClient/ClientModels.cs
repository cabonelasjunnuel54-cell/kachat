using System;
using System.Collections.Generic;

namespace SigmaChat
{
    // Client-side user information class
    public class UserInfo
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
        public bool IsOnline { get; set; }
    }

    // Client-side chat message class
    public class ChatMessage
    {
        public string Content { get; set; }
        public DateTime SentAt { get; set; }
        public string MessageType { get; set; }
        public string SenderUsername { get; set; }
        public string ReceiverUsername { get; set; }
        public int? ChatRoomId { get; set; }
        public bool IsDelivered { get; set; }
        public bool IsRead { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? ReadAt { get; set; }
        public int Id { get; set; }
        public bool IsEdited { get; set; }
        public DateTime? EditedAt { get; set; }
        public Dictionary<string, List<string>> Reactions { get; set; } = new Dictionary<string, List<string>>();
        public bool IsPinned { get; set; }
        public DateTime? PinnedAt { get; set; }
        public string PinnedBy { get; set; }
    }

    // Group chat models
    public class GroupInfo
    {
        public int GroupId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsPrivate { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public int MemberCount { get; set; }
        public bool IsAdmin { get; set; }
        public DateTime? JoinedAt { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public string LastMessage { get; set; }
        public List<GroupMember> Members { get; set; } = new List<GroupMember>();
    }

    public class GroupMember
    {
        public string Username { get; set; }
        public string Email { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsOnline { get; set; }
        public DateTime JoinedAt { get; set; }
        public DateTime? LastSeen { get; set; }
    }

    // Group message class (extends ChatMessage for group-specific data)
    public class GroupMessage : ChatMessage
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public int GroupMemberCount { get; set; }
    }

    // Event args for group operations
    public class GroupEventArgs : EventArgs
    {
        public GroupInfo Group { get; set; }
        public string Action { get; set; } // "created", "joined", "left", "updated", "deleted"
        public string ActionBy { get; set; }
        public DateTime ActionAt { get; set; }

        public GroupEventArgs(GroupInfo group, string action, string actionBy)
        {
            Group = group;
            Action = action;
            ActionBy = actionBy;
            ActionAt = DateTime.Now;
        }
    }

    public class GroupMemberEventArgs : EventArgs
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public string MemberUsername { get; set; }
        public string Action { get; set; } // "added", "removed", "promoted", "demoted"
        public string ActionBy { get; set; }
        public DateTime ActionAt { get; set; }
        public int MemberCount { get; set; }

        public GroupMemberEventArgs(int groupId, string groupName, string memberUsername, string action, string actionBy, int memberCount)
        {
            GroupId = groupId;
            GroupName = groupName;
            MemberUsername = memberUsername;
            Action = action;
            ActionBy = actionBy;
            ActionAt = DateTime.Now;
            MemberCount = memberCount;
        }
    }

    public class GroupMessageEventArgs : EventArgs
    {
        public GroupMessage Message { get; set; }

        public GroupMessageEventArgs(GroupMessage message)
        {
            Message = message;
        }
    }
} 