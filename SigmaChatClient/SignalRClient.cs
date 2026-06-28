using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR.Client;

namespace SigmaChat
{
    public class SignalRClient
    {
        private HubConnection _connection;
        private IHubProxy _hubProxy;
        private string _username;
        private Dashboard _dashboard;

        public event Action<string, bool> UserStatusChanged;
        public event Action<List<string>> OnlineUsersUpdated;
        public event Action<List<dynamic>> AllUsersUpdated;
        public event Action<dynamic> MessageReceived;
        public event Action<List<ChatMessage>> ChatHistoryReceived;
        public event Action<string> ErrorOccurred;
        public event Action<int, DateTime, bool, bool> MessageStatusUpdated;
        public event Action<string, bool> TypingStatusReceived;
        public event Action<string, ChatMessage> LastMessageReceived;
        public event Action<dynamic> FileMessageReceived;
        public event Action<dynamic> MessageEdited;
        public event Action<dynamic> MessageDeleted;
        public event Action<dynamic> ReactionAdded;
        public event Action<dynamic> ReactionRemoved;
        public event Action<dynamic> MessagePinned;
        public event Action<dynamic> MessageUnpinned;
        public event Action<List<ChatMessage>> PinnedMessagesReceived;
        public event Action<int, List<ChatMessage>> GroupPinnedMessagesReceived;

        // Group-related events
        public event Action<List<dynamic>> UserGroupsReceived;
        public event Action<List<dynamic>> AvailableGroupsReceived;
        public event Action<dynamic> GroupCreated;
        public event Action<dynamic> GroupUpdated;
        public event Action<dynamic> GroupDeleted;
        public event Action<dynamic> GroupMemberAdded;
        public event Action<dynamic> GroupMemberRemoved;
        public event Action<dynamic> GroupMemberPromoted;
        public event Action<dynamic> GroupMemberDemoted;
        public event Action<dynamic> GroupInfoReceived;
        public event Action<int, List<ChatMessage>> GroupChatHistoryReceived;

        public SignalRClient(string username, Dashboard dashboard)
        {
            _username = username;
            _dashboard = dashboard;
            InitializeConnection();
        }

        private void InitializeConnection()
        {
            try
            {
                string serverUrl = "http://localhost:8080";
                _connection = new HubConnection(serverUrl);
                _hubProxy = _connection.CreateHubProxy("ChatHub");

                // Setup event handlers
                SetupSignalREvents();

                Console.WriteLine($"SignalR client initialized for user: {_username}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing SignalR client: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to initialize SignalR client: {ex.Message}");
            }
        }

        private void SetupSignalREvents()
        {
            // User status changed (online/offline)
            _hubProxy.On<string, bool>("UserStatusChanged", (username, isOnline) =>
            {
                Console.WriteLine($"User status changed: {username} is {(isOnline ? "online" : "offline")}");
                UserStatusChanged?.Invoke(username, isOnline);
            });

            // Online users list updated
            _hubProxy.On<List<string>>("UpdateOnlineUsers", (onlineUsers) =>
            {
                Console.WriteLine($"[SignalR] Online users updated: {string.Join(", ", onlineUsers)}");
                OnlineUsersUpdated?.Invoke(onlineUsers);
            });

            // All users list updated (online and offline)
            _hubProxy.On<List<dynamic>>("UpdateAllUsers", (allUsers) =>
            {
                Console.WriteLine($"[SignalR] All users updated: {allUsers.Count} users");
                AllUsersUpdated?.Invoke(allUsers);
            });

            // Message received
            _hubProxy.On<dynamic>("ReceiveMessage", (messageData) =>
            {
                Console.WriteLine($"[SignalR] Message received - From: {messageData.From}, To: {messageData.To}, Content: {messageData.Message}");
                MessageReceived?.Invoke(messageData);
            });

            // File message received
            _hubProxy.On<dynamic>("ReceiveFileMessage", (messageData) =>
            {
                Console.WriteLine($"[SignalR] File Message received - From: {messageData.From}, To: {messageData.To}, FileName: {messageData.FileName}");
                FileMessageReceived?.Invoke(messageData);
            });

            // Message status updated
            _hubProxy.On<int, DateTime, bool, bool>("MessageStatusUpdated", (messageId, timestamp, isDelivered, isRead) =>
            {
                Console.WriteLine($"[SignalR] Message status updated - Id: {messageId}, Delivered: {isDelivered}, Read: {isRead}");
                MessageStatusUpdated?.Invoke(messageId, timestamp, isDelivered, isRead);
            });

            // Chat history received
            _hubProxy.On<List<ChatMessage>>("ReceiveChatHistory", (messages) =>
            {
                Console.WriteLine($"Chat history received: {messages.Count} messages");
                ChatHistoryReceived?.Invoke(messages);
            });

            // Error occurred
            _hubProxy.On<string>("ErrorOccurred", (errorMessage) =>
            {
                Console.WriteLine($"Error from hub: {errorMessage}");
                ErrorOccurred?.Invoke(errorMessage);
            });

            // Typing indicator
            _hubProxy.On<string, bool>("UserTypingStatus", (username, isTyping) =>
            {
                Console.WriteLine($"User {username} is {(isTyping ? "typing" : "stopped typing")}");
                TypingStatusReceived?.Invoke(username, isTyping);
            });

            // Group events
            _hubProxy.On<string, string>("UserJoinedGroup", (username, groupName) =>
            {
                Console.WriteLine($"User {username} joined group {groupName}");
            });

            _hubProxy.On<string, string>("UserLeftGroup", (username, groupName) =>
            {
                Console.WriteLine($"User {username} left group {groupName}");
            });

            // Last message preview
            _hubProxy.On<string, dynamic>("ReceiveLastMessage", (otherUser, msgData) =>
            {
                ChatMessage cm = null;
                if (msgData != null)
                {
                    cm = new ChatMessage
                    {
                        Id = msgData.Id,
                        Content = msgData.Content,
                        SentAt = msgData.SentAt,
                        MessageType = msgData.MessageType,
                        SenderUsername = msgData.SenderUsername,
                        ReceiverUsername = msgData.ReceiverUsername,
                        IsDelivered = msgData.IsDelivered ?? false,
                        IsRead = msgData.IsRead ?? false
                    };
                }
                LastMessageReceived?.Invoke(otherUser, cm);
            });

            // Message edited
            _hubProxy.On<dynamic>("MessageEdited", (messageData) =>
            {
                Console.WriteLine($"[SignalR] Message edited - Id: {messageData.MessageId}");
                MessageEdited?.Invoke(messageData);
            });

            // Message deleted
            _hubProxy.On<dynamic>("MessageDeleted", (messageData) =>
            {
                Console.WriteLine($"[SignalR] Message deleted - Id: {messageData.MessageId}");
                MessageDeleted?.Invoke(messageData);
            });

            // Reaction added
            _hubProxy.On<dynamic>("ReactionAdded", (reactionData) =>
            {
                Console.WriteLine($"[SignalR] Reaction added - MessageId: {reactionData.MessageId}, Emoji: {reactionData.Emoji}, User: {reactionData.Username}");
                ReactionAdded?.Invoke(reactionData);
            });

            // Reaction removed
            _hubProxy.On<dynamic>("ReactionRemoved", (reactionData) =>
            {
                Console.WriteLine($"[SignalR] Reaction removed - MessageId: {reactionData.MessageId}, Emoji: {reactionData.Emoji}, User: {reactionData.Username}");
                ReactionRemoved?.Invoke(reactionData);
            });

            // Message pinned
            _hubProxy.On<dynamic>("MessagePinned", (pinData) =>
            {
                Console.WriteLine($"[SignalR] Message pinned - MessageId: {pinData.MessageId}, PinnedBy: {pinData.PinnedBy}");
                MessagePinned?.Invoke(pinData);
            });

            // Message unpinned
            _hubProxy.On<dynamic>("MessageUnpinned", (unpinData) =>
            {
                Console.WriteLine($"[SignalR] Message unpinned - MessageId: {unpinData.MessageId}");
                MessageUnpinned?.Invoke(unpinData);
            });

            // Group-related events (matching server event names)
            _hubProxy.On<List<dynamic>>("ReceiveUserGroups", (groups) =>
            {
                Console.WriteLine($"[SignalR] User groups received: {groups.Count} groups");
                UserGroupsReceived?.Invoke(groups);
            });

            _hubProxy.On<List<dynamic>>("ReceiveAvailableGroups", (groups) =>
            {
                Console.WriteLine($"[SignalR] Available groups received: {groups.Count} groups");
                AvailableGroupsReceived?.Invoke(groups);
            });

            _hubProxy.On<dynamic>("GroupCreated", (groupData) =>
            {
                Console.WriteLine($"[SignalR] Group created - Name: {groupData.Name}");
                GroupCreated?.Invoke(groupData);
            });

            _hubProxy.On<dynamic>("GroupInfoUpdated", (groupData) =>
            {
                Console.WriteLine($"[SignalR] Group updated - Name: {groupData.Name}");
                GroupUpdated?.Invoke(groupData);
            });

            _hubProxy.On<dynamic>("GroupDeleted", (groupData) =>
            {
                Console.WriteLine($"[SignalR] Group deleted - GroupId: {groupData.GroupId}");
                GroupDeleted?.Invoke(groupData);
            });

            _hubProxy.On<dynamic>("MemberAdded", (memberData) =>
            {
                Console.WriteLine($"[SignalR] Group member added - GroupName: {memberData.GroupName}, Username: {memberData.AddedUsername}");
                GroupMemberAdded?.Invoke(memberData);
            });

            _hubProxy.On<dynamic>("MemberRemoved", (memberData) =>
            {
                Console.WriteLine($"[SignalR] Group member removed - GroupName: {memberData.GroupName}, Username: {memberData.RemovedUsername}");
                GroupMemberRemoved?.Invoke(memberData);
            });

            _hubProxy.On<dynamic>("MemberPromoted", (memberData) =>
            {
                Console.WriteLine($"[SignalR] Group member promoted - GroupName: {memberData.GroupName}, Username: {memberData.PromotedUsername}");
                GroupMemberPromoted?.Invoke(memberData);
            });

            _hubProxy.On<dynamic>("MemberDemoted", (memberData) =>
            {
                Console.WriteLine($"[SignalR] Group member demoted - GroupName: {memberData.GroupName}, Username: {memberData.DemotedUsername}");
                GroupMemberDemoted?.Invoke(memberData);
            });

            _hubProxy.On<dynamic>("ReceiveGroupInfo", (groupData) =>
            {
                Console.WriteLine($"[SignalR] Group info received - Name: {groupData.Name}");
                GroupInfoReceived?.Invoke(groupData);
            });

            _hubProxy.On<int, List<ChatMessage>>("ReceiveGroupChatHistory", (groupId, messages) =>
            {
                Console.WriteLine($"[SignalR] Group chat history received - GroupId: {groupId}, Messages: {messages.Count}");
                GroupChatHistoryReceived?.Invoke(groupId, messages);
            });

            // Pinned messages received
            _hubProxy.On<List<ChatMessage>>("ReceivePinnedMessages", (messages) =>
            {
                Console.WriteLine($"[SignalR] Pinned messages received: {messages.Count} messages");
                PinnedMessagesReceived?.Invoke(messages);
            });

            _hubProxy.On<int, List<ChatMessage>>("ReceiveGroupPinnedMessages", (groupId, messages) =>
            {
                Console.WriteLine($"[SignalR] Group pinned messages received - GroupId: {groupId}, Messages: {messages.Count}");
                GroupPinnedMessagesReceived?.Invoke(groupId, messages);
            });
        }

        public async Task<bool> ConnectAsync()
        {
            try
            {
                if (_connection.State == ConnectionState.Disconnected)
                {
                    await _connection.Start();
                    Console.WriteLine("Connected to SignalR hub");

                    // Join the chat system
                    await _hubProxy.Invoke("JoinChat", _username);
                    Console.WriteLine($"User {_username} joined chat");

                    return true;
                }
                return true; // Already connected
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error connecting to SignalR hub: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to connect to chat server: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SendPrivateMessageAsync(string toUser, string message)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("SendPrivateMessage", _username, toUser, message);
                    Console.WriteLine($"Private message sent to {toUser}: {message}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending private message: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to send message: {ex.Message}");
                return false;
            }
        }



        public async Task GetChatHistoryAsync(string otherUser)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("GetChatHistory", _username, otherUser);
                    Console.WriteLine($"Requested chat history with {otherUser}");
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting chat history: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to load chat history: {ex.Message}");
            }
        }

        public async Task SendTypingIndicatorAsync(string toUser, bool isTyping)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("UserTyping", _username, toUser, isTyping);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending typing indicator: {ex.Message}");
            }
        }

        public Task DisconnectAsync()
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    _connection.Stop();
                    Console.WriteLine("Disconnected from SignalR hub");
                }
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error disconnecting from SignalR hub: {ex.Message}");
                return Task.FromException(ex);
            }
        }

        public bool IsConnected()
        {
            return _connection?.State == ConnectionState.Connected;
        }

        public void Dispose()
        {
            try
            {
                // Use a timeout to prevent hanging during shutdown
                var disconnectTask = DisconnectAsync();
                if (!disconnectTask.Wait(3000)) // 3 second timeout
                {
                    Console.WriteLine("SignalR disconnect timed out, forcing disposal");
                }
                
                _connection?.Dispose();
                
                // Clear event handlers to prevent memory leaks
                UserStatusChanged = null;
                OnlineUsersUpdated = null;
                AllUsersUpdated = null;
                MessageReceived = null;
                ChatHistoryReceived = null;
                ErrorOccurred = null;
                TypingStatusReceived = null;
                LastMessageReceived = null;
                FileMessageReceived = null;
                MessageEdited = null;
                MessageDeleted = null;
                ReactionAdded = null;
                ReactionRemoved = null;
                MessagePinned = null;
                MessageUnpinned = null;
                UserGroupsReceived = null;
                AvailableGroupsReceived = null;
                GroupCreated = null;
                GroupUpdated = null;
                GroupDeleted = null;
                GroupMemberAdded = null;
                GroupMemberRemoved = null;
                GroupMemberPromoted = null;
                GroupMemberDemoted = null;
                GroupInfoReceived = null;
                GroupChatHistoryReceived = null;
                PinnedMessagesReceived = null;
                GroupPinnedMessagesReceived = null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error disposing SignalR client: {ex.Message}");
            }
            finally
            {
                _connection = null;
                _hubProxy = null;
                _dashboard = null;
            }
        }

        // Mark a message as delivered
        public async Task MarkMessageAsDelivered(int messageId)
        {
            try
            {
                await _hubProxy.Invoke("MarkMessageAsDelivered", messageId, _username);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error marking message as delivered: {ex.Message}");
            }
        }

        // Mark a message as read
        public async Task MarkMessageAsRead(int messageId)
        {
            try
            {
                await _hubProxy.Invoke("MarkMessageAsRead", messageId, _username);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error marking message as read: {ex.Message}");
            }
        }

        // Mark all messages in a conversation as read
        public async Task MarkConversationAsRead(string otherUser)
        {
            try
            {
                await _hubProxy.Invoke("MarkConversationAsRead", _username, otherUser);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error marking conversation as read: {ex.Message}");
            }
        }

        public async Task RequestLastMessageAsync(string otherUser)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("GetLastMessage", _username, otherUser);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error requesting last message: {ex.Message}");
            }
        }

        public async Task<bool> SendFileMessageAsync(string toUser, string fileName, string fileUrl)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("SendFileMessage", _username, toUser, fileName, fileUrl);
                    Console.WriteLine($"File message sent to {toUser}: {fileName}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending file message: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to send file message: {ex.Message}");
                return false;
            }
        }

        // Edit a message
        public async Task<bool> EditMessageAsync(int messageId, string newContent)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("EditMessage", messageId, newContent, _username);
                    Console.WriteLine($"Edit request sent for message {messageId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error editing message: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to edit message: {ex.Message}");
                return false;
            }
        }

        // Delete a message
        public async Task<bool> DeleteMessageAsync(int messageId)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("DeleteMessage", messageId, _username);
                    Console.WriteLine($"Delete request sent for message {messageId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting message: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to delete message: {ex.Message}");
                return false;
            }
        }

        // Add a reaction to a message
        public async Task<bool> AddReactionAsync(int messageId, string emoji)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("AddReaction", messageId, emoji, _username);
                    Console.WriteLine($"Reaction {emoji} added to message {messageId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding reaction: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to add reaction: {ex.Message}");
                return false;
            }
        }

        // Remove a reaction from a message
        public async Task<bool> RemoveReactionAsync(int messageId, string emoji)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("RemoveReaction", messageId, emoji, _username);
                    Console.WriteLine($"Reaction {emoji} removed from message {messageId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error removing reaction: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to remove reaction: {ex.Message}");
                return false;
            }
        }

        // Pin a message
        public async Task<bool> PinMessageAsync(int messageId)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("PinMessage", messageId, _username);
                    Console.WriteLine($"Pin request sent for message {messageId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error pinning message: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to pin message: {ex.Message}");
                return false;
            }
        }

        // Unpin a message
        public async Task<bool> UnpinMessageAsync(int messageId)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("UnpinMessage", messageId, _username);
                    Console.WriteLine($"Unpin request sent for message {messageId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error unpinning message: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to unpin message: {ex.Message}");
                return false;
            }
        }

        // ==================== GROUP METHODS ====================

        // Create a new group
        public async Task<bool> CreateGroupAsync(string groupName, string description, bool isPrivate, List<string> initialMembers)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("CreateGroup", groupName, description, isPrivate, initialMembers ?? new List<string>(), _username);
                    Console.WriteLine($"Create group request sent for '{groupName}'");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating group: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to create group: {ex.Message}");
                return false;
            }
        }

        // Join a group by ID
        public async Task<bool> JoinGroupAsync(int groupId)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("JoinGroupById", groupId, _username);
                    Console.WriteLine($"Join group request sent for group ID: {groupId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error joining group: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to join group: {ex.Message}");
                return false;
            }
        }

        // Leave a group
        public async Task<bool> LeaveGroupAsync(int groupId)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("LeaveGroup", groupId, _username);
                    Console.WriteLine($"Leave group request sent for group ID: {groupId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error leaving group: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to leave group: {ex.Message}");
                return false;
            }
        }

        // Send message to group
        public async Task<bool> SendGroupMessageAsync(int groupId, string message)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("SendGroupMessage", _username, groupId, message);
                    Console.WriteLine($"Group message sent to group ID {groupId}: {message}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending group message: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to send group message: {ex.Message}");
                return false;
            }
        }

        // Get group chat history
        public async Task<bool> GetGroupChatHistoryAsync(int groupId)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("GetGroupChatHistory", groupId, _username);
                    Console.WriteLine($"Group chat history requested for group ID: {groupId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting group chat history: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to load group chat history: {ex.Message}");
                return false;
            }
        }

        // Add member to group (admin only)
        public async Task<bool> AddGroupMemberAsync(int groupId, string targetUsername)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("AddGroupMember", groupId, targetUsername, _username);
                    Console.WriteLine($"Add member request sent for group ID {groupId}: {targetUsername}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding group member: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to add member: {ex.Message}");
                return false;
            }
        }

        // Remove member from group (admin only)
        public async Task<bool> RemoveGroupMemberAsync(int groupId, string targetUsername)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("RemoveGroupMember", groupId, targetUsername, _username);
                    Console.WriteLine($"Remove member request sent for group ID {groupId}: {targetUsername}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error removing group member: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to remove member: {ex.Message}");
                return false;
            }
        }

        // Promote member to admin (admin only)
        public async Task<bool> PromoteGroupMemberAsync(int groupId, string targetUsername)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("PromoteGroupMember", groupId, targetUsername, _username);
                    Console.WriteLine($"Promote member request sent for group ID {groupId}: {targetUsername}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error promoting group member: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to promote member: {ex.Message}");
                return false;
            }
        }

        // Demote admin to regular member (admin only)
        public async Task<bool> DemoteGroupMemberAsync(int groupId, string targetUsername)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("DemoteGroupMember", groupId, targetUsername, _username);
                    Console.WriteLine($"Demote member request sent for group ID {groupId}: {targetUsername}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error demoting group member: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to demote member: {ex.Message}");
                return false;
            }
        }

        // Update group information (admin only)
        public async Task<bool> UpdateGroupInfoAsync(int groupId, string newName, string newDescription, bool isPrivate)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("UpdateGroupInfo", groupId, newName, newDescription, isPrivate, _username);
                    Console.WriteLine($"Update group info request sent for group ID: {groupId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating group info: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to update group: {ex.Message}");
                return false;
            }
        }

        // Get user's groups
        public async Task<bool> GetUserGroupsAsync()
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("GetUserGroups", _username);
                    Console.WriteLine($"User groups requested for: {_username}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting user groups: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to load groups: {ex.Message}");
                return false;
            }
        }

        // Get available groups to join
        public async Task<bool> GetAvailableGroupsAsync()
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("GetAvailableGroups", _username);
                    Console.WriteLine($"Available groups requested for: {_username}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting available groups: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to load available groups: {ex.Message}");
                return false;
            }
        }

        // Delete group (admin only)
        public async Task<bool> DeleteGroupAsync(int groupId)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("DeleteGroup", groupId, _username);
                    Console.WriteLine($"Delete group request sent for group ID: {groupId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting group: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to delete group: {ex.Message}");
                return false;
            }
        }

        // Get group information
        public async Task<bool> GetGroupInfoAsync(int groupId)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("GetGroupInfo", groupId, _username);
                    Console.WriteLine($"Group info requested for group ID: {groupId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting group info: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to load group information: {ex.Message}");
                return false;
            }
        }

        // Get pinned messages for private chat
        public async Task<bool> GetPinnedMessagesAsync(string otherUser)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("GetPinnedMessages", _username, otherUser);
                    Console.WriteLine($"Pinned messages requested for conversation with: {otherUser}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting pinned messages: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to load pinned messages: {ex.Message}");
                return false;
            }
        }

        // Get pinned messages for group chat
        public async Task<bool> GetGroupPinnedMessagesAsync(int groupId)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("GetGroupPinnedMessages", groupId, _username);
                    Console.WriteLine($"Group pinned messages requested for group ID: {groupId}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting group pinned messages: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to load group pinned messages: {ex.Message}");
                return false;
            }
        }

        // Send file message to group
        public async Task<bool> SendGroupFileMessageAsync(int groupId, string fileName, string fileUrl)
        {
            try
            {
                if (_connection.State == ConnectionState.Connected)
                {
                    await _hubProxy.Invoke("SendGroupFileMessage", _username, groupId, fileName, fileUrl);
                    Console.WriteLine($"Group file message sent to group ID {groupId}: {fileName}");
                    return true;
                }
                else
                {
                    ErrorOccurred?.Invoke("Not connected to chat server");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending group file message: {ex.Message}");
                ErrorOccurred?.Invoke($"Failed to send file message: {ex.Message}");
                return false;
            }
        }
    }
} 