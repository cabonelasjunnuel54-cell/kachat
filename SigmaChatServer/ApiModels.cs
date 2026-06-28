using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SigmaChatServer.ApiModels
{
    // Authentication Models
    public class LoginRequest
    {
        [Required]
        public string Username { get; set; }
        
        [Required]
        public string Password { get; set; }
    }

    public class RegisterRequest
    {
        [Required]
        [MinLength(3)]
        public string Username { get; set; }
        
        [Required]
        [EmailAddress]
        public string Email { get; set; }
        
        [Required]
        [MinLength(6)]
        public string Password { get; set; }
    }

    public class AuthResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string Token { get; set; }
        public UserDto User { get; set; }
    }

    // User Models
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
        public bool IsOnline { get; set; }
    }

    // Message Models
    public class SendMessageRequest
    {
        [Required]
        public string ToUser { get; set; }
        
        [Required]
        public string Content { get; set; }
        
        public string MessageType { get; set; } = "private";
    }

    public class MessageDto
    {
        public int Id { get; set; }
        public string Content { get; set; }
        public string SenderUsername { get; set; }
        public string ReceiverUsername { get; set; }
        public DateTime SentAt { get; set; }
        public string MessageType { get; set; }
        public bool IsEdited { get; set; }
        public DateTime? EditedAt { get; set; }
        public bool IsPinned { get; set; }
        public DateTime? PinnedAt { get; set; }
        public string PinnedBy { get; set; }
    }

    public class ChatHistoryRequest
    {
        [Required]
        public string WithUser { get; set; }
        
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    public class ChatHistoryResponse
    {
        public List<MessageDto> Messages { get; set; }
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public bool HasMore { get; set; }
    }

    // Group/Room Models
    public class CreateRoomRequest
    {
        [Required]
        public string Name { get; set; }
        
        public bool IsPrivate { get; set; } = false;
        public string Description { get; set; }
    }

    public class JoinRoomRequest
    {
        [Required]
        public string RoomName { get; set; }
    }

    public class RoomDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsPrivate { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public int MemberCount { get; set; }
        public List<RoomMemberDto> Members { get; set; } = new List<RoomMemberDto>();
        public bool IsAdmin { get; set; } // For current user
        public DateTime? LastMessageAt { get; set; }
        public string LastMessage { get; set; }
    }

    // Group Management Models
    public class CreateGroupRequest
    {
        [Required]
        [MinLength(3)]
        public string Name { get; set; }
        
        public string Description { get; set; }
        public bool IsPrivate { get; set; } = false;
        public List<string> InitialMembers { get; set; } = new List<string>();
    }

    public class UpdateGroupRequest
    {
        [Required]
        public int GroupId { get; set; }
        
        public string Name { get; set; }
        public string Description { get; set; }
        public bool? IsPrivate { get; set; }
    }

    public class GroupMemberActionRequest
    {
        [Required]
        public int GroupId { get; set; }
        
        [Required]
        public string Username { get; set; }
        
        public string Action { get; set; } // "add", "remove", "promote", "demote"
    }

    public class RoomMemberDto
    {
        public string Username { get; set; }
        public string Email { get; set; }
        public DateTime JoinedAt { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsOnline { get; set; }
        public DateTime? LastSeen { get; set; }
    }

    public class GroupInfoResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public RoomDto Group { get; set; }
    }

    public class GroupListResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<RoomDto> Groups { get; set; } = new List<RoomDto>();
    }

    public class GroupActionResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public RoomDto Group { get; set; }
    }

    // Group Message Models
    public class SendGroupMessageRequest
    {
        [Required]
        public int GroupId { get; set; }
        
        [Required]
        public string Content { get; set; }
        
        public string MessageType { get; set; } = "group";
    }

    public class GroupMessageDto : MessageDto
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public int UnreadCount { get; set; }
    }

    // Generic Response Models
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }
    }

    public class ApiResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    // Status Models
    public class OnlineUsersResponse
    {
        public List<UserDto> OnlineUsers { get; set; }
        public int Count { get; set; }
    }

    public class UserStatusUpdate
    {
        public string Username { get; set; }
        public bool IsOnline { get; set; }
        public DateTime LastSeen { get; set; }
    }

    // Search Models
    public class SearchRequest
    {
        public string Keyword { get; set; }
        public string User { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int Limit { get; set; } = 50;
    }

    public class SearchResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<MessageDto> Results { get; set; } = new List<MessageDto>();
        public int TotalResults { get; set; }
    }

    // Pinned Message Models
    public class PinMessageRequest
    {
        [Required]
        public int MessageId { get; set; }
    }

    public class GetPinnedMessagesRequest
    {
        [Required]
        public string WithUser { get; set; }
    }

    public class PinnedMessagesResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<MessageDto> PinnedMessages { get; set; } = new List<MessageDto>();
    }
} 