using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;

namespace SigmaChatServer
{
    public class ChatHub : Hub
    {
        // Store connected users with their connection IDs
        private static readonly Dictionary<string, string> ConnectedUsers = new Dictionary<string, string>();
        
        // Store user groups/rooms
        private static readonly Dictionary<string, HashSet<string>> UserRooms = new Dictionary<string, HashSet<string>>();

        public override Task OnConnected()
        {
            string connectionId = Context.ConnectionId;
            Console.WriteLine($"User connected: {connectionId}");
            return base.OnConnected();
        }

        public override Task OnDisconnected(bool stopCalled)
        {
            string connectionId = Context.ConnectionId;
            
            // Find and remove user from connected users
            string disconnectedUser = null;
            foreach (var kvp in ConnectedUsers)
            {
                if (kvp.Value == connectionId)
                {
                    disconnectedUser = kvp.Key;
                    break;
                }
            }

            if (disconnectedUser != null)
            {
                ConnectedUsers.Remove(disconnectedUser);
                
                // Update user offline status in database
                DatabaseHelper.UpdateUserOnlineStatus(disconnectedUser, false);
                
                // Notify other users that this user went offline
                Clients.All.UserStatusChanged(disconnectedUser, false);
                
                // Send updated online users list to all remaining clients
                var onlineUsers = new List<string>(ConnectedUsers.Keys);
                Clients.All.UpdateOnlineUsers(onlineUsers);
                
                // Also send all users with their status to all clients
                SendAllUsersWithStatus().Wait();
                
                Console.WriteLine($"User disconnected: {disconnectedUser}. Remaining online users: {string.Join(", ", onlineUsers)}");
            }

            return base.OnDisconnected(stopCalled);
        }

        // User joins the chat system
        public async Task JoinChat(string username)
        {
            string connectionId = Context.ConnectionId;
            
            // Store the user connection
            ConnectedUsers[username] = connectionId;
            
            // Update user online status in database
            DatabaseHelper.UpdateUserOnlineStatus(username, true);
            
            // Join user to all their groups
            var userGroups = DatabaseHelper.GetUserChatRooms(username);
            foreach (var group in userGroups)
            {
                await Groups.Add(connectionId, $"group_{group.Id}");
                Console.WriteLine($"User {username} auto-joined SignalR group: group_{group.Id}");
            }
            
            // Notify all clients that this user is now online
            await Clients.All.UserStatusChanged(username, true);
            
            // Send updated online users list to ALL clients (including the new user)
            var onlineUsers = new List<string>(ConnectedUsers.Keys);
            await Clients.All.UpdateOnlineUsers(onlineUsers);
            
            // Send all users with their status to all clients
            await SendAllUsersWithStatus();
            
            // Send user's groups list
            await SendUserGroupList(username);
            
            Console.WriteLine($"User {username} joined chat with connection {connectionId}. Online users: {string.Join(", ", onlineUsers)}");
        }

        // Send a private message to a specific user
        public async Task SendPrivateMessage(string fromUser, string toUser, string message)
        {
            try
            {
                // Store message in database
                var messageId = DatabaseHelper.SaveMessage(fromUser, toUser, message, "private");
                
                // Get connection IDs for both users
                var senderConnectionId = ConnectedUsers.ContainsKey(fromUser) ? ConnectedUsers[fromUser] : null;
                var receiverConnectionId = ConnectedUsers.ContainsKey(toUser) ? ConnectedUsers[toUser] : null;

                var messageData = new
                {
                    MessageId = messageId,
                    From = fromUser,
                    To = toUser,
                    Message = message,
                    Timestamp = DateTime.Now,
                    MessageType = "private",
                    IsDelivered = false,
                    IsRead = false
                };

                // Send to sender (for confirmation)
                if (senderConnectionId != null)
                {
                    await Clients.Client(senderConnectionId).ReceiveMessage(messageData);
                }

                // Send to receiver (if online)
                if (receiverConnectionId != null)
                {
                    await Clients.Client(receiverConnectionId).ReceiveMessage(messageData);
                    // Mark as delivered immediately if receiver is online
                    await MarkMessageAsDelivered(messageId, toUser);
                }
                else
                {
                    // User is offline, message is stored in database for later retrieval
                    Console.WriteLine($"Message stored for offline user: {toUser}");
                }

                Console.WriteLine($"Private message sent from {fromUser} to {toUser}: {message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending private message: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to send message: {ex.Message}");
            }
        }

        // Mark message as delivered
        public async Task MarkMessageAsDelivered(int messageId, string receiverUsername)
        {
            try
            {
                var message = DatabaseHelper.GetMessage(messageId);
                if (message?.ReceiverUsername == receiverUsername)
                {
                    DatabaseHelper.UpdateMessageDeliveryStatus(messageId, true);
                    
                    // Notify the sender that the message was delivered
                    var senderConnectionId = ConnectedUsers.ContainsKey(message.SenderUsername) ? 
                        ConnectedUsers[message.SenderUsername] : null;
                    
                    if (senderConnectionId != null)
                    {
                        await Clients.Client(senderConnectionId).MessageStatusUpdated(
                            messageId,
                            message.SentAt,
                            true,  // delivered
                            false  // not read yet
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error marking message as delivered: {ex.Message}");
            }
        }

        // Mark message as read
        public async Task MarkMessageAsRead(int messageId, string receiverUsername)
        {
            try
            {
                var message = DatabaseHelper.GetMessage(messageId);
                if (message?.ReceiverUsername == receiverUsername)
                {
                    DatabaseHelper.UpdateMessageReadStatus(messageId, true);
                    
                    // Notify the sender that the message was read
                    var senderConnectionId = ConnectedUsers.ContainsKey(message.SenderUsername) ? 
                        ConnectedUsers[message.SenderUsername] : null;
                    
                    if (senderConnectionId != null)
                    {
                        await Clients.Client(senderConnectionId).MessageStatusUpdated(
                            messageId,
                            message.SentAt,
                            true,  // delivered
                            true   // read
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error marking message as read: {ex.Message}");
            }
        }

        // Mark all unread messages in a conversation as read
        public async Task MarkConversationAsRead(string currentUser, string otherUser)
        {
            try
            {
                var unreadMessages = DatabaseHelper.GetUnreadMessages(currentUser, otherUser);
                foreach (var message in unreadMessages)
                {
                    await MarkMessageAsRead(message.Id, currentUser);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error marking conversation as read: {ex.Message}");
            }
        }



        public async Task SendFileMessage(string fromUser, string toUser, string fileName, string fileUrl)
        {
            try
            {
                // The message content will be a formatted string that the client can parse
                string messageContent = $"file:{fileName}|{fileUrl}";
                
                // Store message in database
                var messageId = DatabaseHelper.SaveMessage(fromUser, toUser, messageContent, "file");
                
                // Get connection IDs for both users
                var senderConnectionId = ConnectedUsers.ContainsKey(fromUser) ? ConnectedUsers[fromUser] : null;
                var receiverConnectionId = ConnectedUsers.ContainsKey(toUser) ? ConnectedUsers[toUser] : null;

                var messageData = new
                {
                    MessageId = messageId,
                    From = fromUser,
                    To = toUser,
                    FileName = fileName,
                    FileUrl = fileUrl,
                    Timestamp = DateTime.Now,
                    MessageType = "file",
                    IsDelivered = false,
                    IsRead = false
                };

                // Send to sender (for confirmation)
                if (senderConnectionId != null)
                {
                    await Clients.Client(senderConnectionId).ReceiveFileMessage(messageData);
                }

                // Send to receiver (if online)
                if (receiverConnectionId != null)
                {
                    await Clients.Client(receiverConnectionId).ReceiveFileMessage(messageData);
                    // Mark as delivered immediately if receiver is online
                    await MarkMessageAsDelivered(messageId, toUser);
                }
                else
                {
                    // User is offline, message is stored in database for later retrieval
                    Console.WriteLine($"File message stored for offline user: {toUser}");
                }

                Console.WriteLine($"File message sent from {fromUser} to {toUser}: {fileName}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending file message: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to send file message: {ex.Message}");
            }
        }



        // Typing indicator
        public async Task UserTyping(string fromUser, string toUser, bool isTyping)
        {
            try
            {
                if (ConnectedUsers.ContainsKey(toUser))
                {
                    string receiverConnectionId = ConnectedUsers[toUser];
                    await Clients.Client(receiverConnectionId).UserTypingStatus(fromUser, isTyping);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending typing indicator: {ex.Message}");
            }
        }

        // Get chat history for a conversation
        public async Task GetChatHistory(string user1, string user2)
        {
            try
            {
                var messages = DatabaseHelper.GetChatHistory(user1, user2);
                await Clients.Caller.ReceiveChatHistory(messages);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting chat history: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to load chat history: {ex.Message}");
            }
        }

        // Send all users with their online/offline status
        private async Task SendAllUsersWithStatus()
        {
            try
            {
                var allUsers = DatabaseHelper.GetAllUsers();
                var usersWithStatus = new List<dynamic>();

                foreach (var user in allUsers)
                {
                    bool isOnline = ConnectedUsers.ContainsKey(user.Username);
                    usersWithStatus.Add(new
                    {
                        Username = user.Username,
                        Email = user.Email,
                        IsOnline = isOnline,
                        LastLogin = user.LastLogin
                    });
                }

                await Clients.All.UpdateAllUsers(usersWithStatus);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending all users with status: {ex.Message}");
            }
        }

        // Get last message between two users and send only to caller
        public async Task GetLastMessage(string currentUser, string otherUser)
        {
            try
            {
                var message = DatabaseHelper.GetLastMessage(currentUser, otherUser);
                await Clients.Caller.ReceiveLastMessage(otherUser, message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting last message: {ex.Message}");
            }
        }

        // Edit a message
        public async Task EditMessage(int messageId, string newContent, string username)
        {
            try
            {
                bool success = DatabaseHelper.EditMessage(messageId, newContent, username);
                
                if (success)
                {
                    // Get the updated message details
                    var updatedMessage = DatabaseHelper.GetMessage(messageId);
                    
                    if (updatedMessage != null)
                    {
                        var messageData = new
                        {
                            MessageId = messageId,
                            Content = newContent,
                            IsEdited = true,
                            EditedAt = updatedMessage.EditedAt,
                            SenderUsername = updatedMessage.SenderUsername,
                            ReceiverUsername = updatedMessage.ReceiverUsername
                        };

                        // Check if this is a group message
                        if (updatedMessage.ChatRoomId.HasValue)
                        {
                            // Group message - notify all group members
                            await Clients.Group($"group_{updatedMessage.ChatRoomId.Value}").MessageEdited(messageData);
                            Console.WriteLine($"Group message {messageId} edited by {username} in group {updatedMessage.ChatRoomId.Value}");
                        }
                        else
                        {
                            // Private message - notify sender and receiver
                            var senderConnectionId = ConnectedUsers.ContainsKey(updatedMessage.SenderUsername) ? 
                                ConnectedUsers[updatedMessage.SenderUsername] : null;
                            var receiverConnectionId = ConnectedUsers.ContainsKey(updatedMessage.ReceiverUsername) ? 
                                ConnectedUsers[updatedMessage.ReceiverUsername] : null;

                            // Notify sender
                            if (senderConnectionId != null)
                            {
                                await Clients.Client(senderConnectionId).MessageEdited(messageData);
                            }

                            // Notify receiver
                            if (receiverConnectionId != null)
                            {
                                await Clients.Client(receiverConnectionId).MessageEdited(messageData);
                            }

                            Console.WriteLine($"Private message {messageId} edited by {username}");
                        }
                    }
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to edit message. You can only edit your own text messages.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error editing message: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to edit message: {ex.Message}");
            }
        }

        // Delete a message
        public async Task DeleteMessage(int messageId, string username)
        {
            try
            {
                // Get message details before deletion
                var message = DatabaseHelper.GetMessage(messageId);
                
                if (message == null)
                {
                    await Clients.Caller.ErrorOccurred("Message not found.");
                    return;
                }

                bool success = DatabaseHelper.DeleteMessage(messageId, username);
                
                if (success)
                {
                    var messageData = new
                    {
                        MessageId = messageId,
                        Content = "Deleted message",
                        MessageType = "deleted",
                        SenderUsername = message.SenderUsername,
                        ReceiverUsername = message.ReceiverUsername
                    };

                    // Check if this is a group message
                    if (message.ChatRoomId.HasValue)
                    {
                        // Group message - notify all group members
                        await Clients.Group($"group_{message.ChatRoomId.Value}").MessageDeleted(messageData);
                        Console.WriteLine($"Group message {messageId} deleted by {username} in group {message.ChatRoomId.Value}");
                    }
                    else
                    {
                        // Private message - notify sender and receiver
                        var senderConnectionId = ConnectedUsers.ContainsKey(message.SenderUsername) ? 
                            ConnectedUsers[message.SenderUsername] : null;
                        var receiverConnectionId = ConnectedUsers.ContainsKey(message.ReceiverUsername) ? 
                            ConnectedUsers[message.ReceiverUsername] : null;

                        // Notify sender
                        if (senderConnectionId != null)
                        {
                            await Clients.Client(senderConnectionId).MessageDeleted(messageData);
                        }

                        // Notify receiver
                        if (receiverConnectionId != null)
                        {
                            await Clients.Client(receiverConnectionId).MessageDeleted(messageData);
                        }

                        Console.WriteLine($"Private message {messageId} deleted by {username}");
                    }
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to delete message. You can only delete your own messages.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting message: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to delete message: {ex.Message}");
            }
        }

        // Add a reaction to a message
        public async Task AddReaction(int messageId, string emoji, string username)
        {
            try
            {
                // Get message details to find participants
                var message = DatabaseHelper.GetMessage(messageId);
                
                if (message == null)
                {
                    await Clients.Caller.ErrorOccurred("Message not found.");
                    return;
                }

                bool success = DatabaseHelper.AddReaction(messageId, emoji, username);
                
                if (success)
                {
                    var reactionData = new
                    {
                        MessageId = messageId,
                        Emoji = emoji,
                        Username = username
                    };

                    // Check if this is a group message
                    if (message.ChatRoomId.HasValue)
                    {
                        // Group message - notify all group members
                        await Clients.Group($"group_{message.ChatRoomId.Value}").ReactionAdded(reactionData);
                        Console.WriteLine($"Reaction {emoji} added to group message {messageId} by {username} in group {message.ChatRoomId.Value}");
                    }
                    else
                    {
                        // Private message - notify sender and receiver
                        var senderConnectionId = ConnectedUsers.ContainsKey(message.SenderUsername) ? 
                            ConnectedUsers[message.SenderUsername] : null;
                        var receiverConnectionId = ConnectedUsers.ContainsKey(message.ReceiverUsername) ? 
                            ConnectedUsers[message.ReceiverUsername] : null;

                        // Notify sender
                        if (senderConnectionId != null)
                        {
                            await Clients.Client(senderConnectionId).ReactionAdded(reactionData);
                        }

                        // Notify receiver
                        if (receiverConnectionId != null)
                        {
                            await Clients.Client(receiverConnectionId).ReactionAdded(reactionData);
                        }

                        Console.WriteLine($"Reaction {emoji} added to private message {messageId} by {username}");
                    }
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to add reaction.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding reaction: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to add reaction: {ex.Message}");
            }
        }

        // Remove a reaction from a message
        public async Task RemoveReaction(int messageId, string emoji, string username)
        {
            try
            {
                // Get message details to find participants
                var message = DatabaseHelper.GetMessage(messageId);
                
                if (message == null)
                {
                    await Clients.Caller.ErrorOccurred("Message not found.");
                    return;
                }

                bool success = DatabaseHelper.RemoveReaction(messageId, emoji, username);
                
                if (success)
                {
                    var reactionData = new
                    {
                        MessageId = messageId,
                        Emoji = emoji,
                        Username = username
                    };

                    // Check if this is a group message
                    if (message.ChatRoomId.HasValue)
                    {
                        // Group message - notify all group members
                        await Clients.Group($"group_{message.ChatRoomId.Value}").ReactionRemoved(reactionData);
                        Console.WriteLine($"Reaction {emoji} removed from group message {messageId} by {username} in group {message.ChatRoomId.Value}");
                    }
                    else
                    {
                        // Private message - notify sender and receiver
                        var senderConnectionId = ConnectedUsers.ContainsKey(message.SenderUsername) ? 
                            ConnectedUsers[message.SenderUsername] : null;
                        var receiverConnectionId = ConnectedUsers.ContainsKey(message.ReceiverUsername) ? 
                            ConnectedUsers[message.ReceiverUsername] : null;

                        // Notify sender
                        if (senderConnectionId != null)
                        {
                            await Clients.Client(senderConnectionId).ReactionRemoved(reactionData);
                        }

                        // Notify receiver
                        if (receiverConnectionId != null)
                        {
                            await Clients.Client(receiverConnectionId).ReactionRemoved(reactionData);
                        }

                        Console.WriteLine($"Reaction {emoji} removed from private message {messageId} by {username}");
                    }
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to remove reaction.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error removing reaction: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to remove reaction: {ex.Message}");
            }
        }

        // Pin a message
        public async Task PinMessage(int messageId, string username)
        {
            try
            {
                bool success = DatabaseHelper.PinMessage(messageId, username);
                
                if (success)
                {
                    // Get the updated message details
                    var message = DatabaseHelper.GetMessage(messageId);
                    
                    if (message != null)
                    {
                        var pinData = new
                        {
                            MessageId = messageId,
                            IsPinned = true,
                            PinnedAt = message.PinnedAt,
                            PinnedBy = message.PinnedBy,
                            SenderUsername = message.SenderUsername,
                            ReceiverUsername = message.ReceiverUsername,
                            Content = message.Content
                        };

                        // Check if this is a group message
                        if (message.ChatRoomId.HasValue)
                        {
                            // Group message - notify all group members
                            await Clients.Group($"group_{message.ChatRoomId.Value}").MessagePinned(pinData);
                            Console.WriteLine($"Group message {messageId} pinned by {username} in group {message.ChatRoomId.Value}");
                        }
                        else
                        {
                            // Private message - notify sender and receiver
                            var senderConnectionId = ConnectedUsers.ContainsKey(message.SenderUsername) ? 
                                ConnectedUsers[message.SenderUsername] : null;
                            var receiverConnectionId = ConnectedUsers.ContainsKey(message.ReceiverUsername) ? 
                                ConnectedUsers[message.ReceiverUsername] : null;

                            // Notify sender
                            if (senderConnectionId != null)
                            {
                                await Clients.Client(senderConnectionId).MessagePinned(pinData);
                            }

                            // Notify receiver
                            if (receiverConnectionId != null)
                            {
                                await Clients.Client(receiverConnectionId).MessagePinned(pinData);
                            }

                            Console.WriteLine($"Private message {messageId} pinned by {username}");
                        }
                    }
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to pin message. You can only pin messages from conversations you're part of.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error pinning message: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to pin message: {ex.Message}");
            }
        }

        // Unpin a message
        public async Task UnpinMessage(int messageId, string username)
        {
            try
            {
                bool success = DatabaseHelper.UnpinMessage(messageId, username);
                
                if (success)
                {
                    // Get the message to find who should be notified
                    var message = DatabaseHelper.GetMessage(messageId);
                    
                    if (message != null)
                    {
                        var unpinData = new
                        {
                            MessageId = messageId,
                            IsPinned = false,
                            SenderUsername = message.SenderUsername,
                            ReceiverUsername = message.ReceiverUsername
                        };

                        // Check if this is a group message
                        if (message.ChatRoomId.HasValue)
                        {
                            // Group message - notify all group members
                            await Clients.Group($"group_{message.ChatRoomId.Value}").MessageUnpinned(unpinData);
                            Console.WriteLine($"Group message {messageId} unpinned by {username} in group {message.ChatRoomId.Value}");
                        }
                        else
                        {
                            // Private message - notify sender and receiver
                            var senderConnectionId = ConnectedUsers.ContainsKey(message.SenderUsername) ? 
                                ConnectedUsers[message.SenderUsername] : null;
                            var receiverConnectionId = ConnectedUsers.ContainsKey(message.ReceiverUsername) ? 
                                ConnectedUsers[message.ReceiverUsername] : null;

                            // Notify sender
                            if (senderConnectionId != null)
                            {
                                await Clients.Client(senderConnectionId).MessageUnpinned(unpinData);
                            }

                            // Notify receiver
                            if (receiverConnectionId != null)
                            {
                                await Clients.Client(receiverConnectionId).MessageUnpinned(unpinData);
                            }

                            Console.WriteLine($"Private message {messageId} unpinned by {username}");
                        }
                    }
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to unpin message. You can only unpin messages you pinned or from conversations you're part of.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error unpinning message: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to unpin message: {ex.Message}");
            }
        }

        // Get pinned messages for a conversation
        public async Task GetPinnedMessages(string currentUser, string otherUser)
        {
            try
            {
                var pinnedMessages = DatabaseHelper.GetPinnedMessages(currentUser, otherUser);
                await Clients.Caller.ReceivePinnedMessages(pinnedMessages);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting pinned messages: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to load pinned messages: {ex.Message}");
            }
        }

        // Get pinned messages for a group
        public async Task GetGroupPinnedMessages(int groupId, string username)
        {
            try
            {
                // Verify user is a member of the group
                if (!DatabaseHelper.IsUserRoomMember(username, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You are not a member of this group.");
                    return;
                }

                var pinnedMessages = DatabaseHelper.GetGroupPinnedMessages(groupId);
                await Clients.Caller.ReceiveGroupPinnedMessages(groupId, pinnedMessages);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting group pinned messages: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to load group pinned messages: {ex.Message}");
            }
        }

        // ==================== GROUP CHAT METHODS ====================

        // Create a new group/chat room
        public async Task CreateGroup(string groupName, string description, bool isPrivate, List<string> initialMembers, string creatorUsername)
        {
            try
            {
                // Create the group in database
                int groupId = DatabaseHelper.CreateChatRoom(groupName, description, isPrivate, creatorUsername);
                
                if (groupId > 0)
                {
                    // Add initial members to the group
                    foreach (string memberUsername in initialMembers ?? new List<string>())
                    {
                        if (memberUsername != creatorUsername) // Creator is already added as admin
                        {
                            DatabaseHelper.AddUserToRoom(memberUsername, groupId, false);
                        }
                    }
                    
                    // Get the complete group information
                    var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                    
                    // Add creator to SignalR group
                    await Groups.Add(Context.ConnectionId, $"group_{groupId}");
                    
                    // Add other online members to SignalR group
                    foreach (var member in groupInfo.Members)
                    {
                        if (ConnectedUsers.ContainsKey(member.Username))
                        {
                            string memberConnectionId = ConnectedUsers[member.Username];
                            await Groups.Add(memberConnectionId, $"group_{groupId}");
                        }
                    }
                    
                    // Notify all group members about the new group
                    await Clients.Group($"group_{groupId}").GroupCreated(new
                    {
                        GroupId = groupId,
                        Name = groupInfo.Name,
                        Description = groupInfo.Description,
                        IsPrivate = groupInfo.IsPrivate,
                        CreatedBy = groupInfo.CreatedBy,
                        CreatedAt = groupInfo.CreatedAt,
                        Members = groupInfo.Members.Select(m => new
                        {
                            Username = m.Username,
                            IsAdmin = m.IsAdmin,
                            IsOnline = m.IsOnline,
                            JoinedAt = m.JoinedAt
                        }).ToList()
                    });
                    
                    // Send updated group list to creator
                    await SendUserGroupList(creatorUsername);
                    
                    Console.WriteLine($"Group '{groupName}' created by {creatorUsername} with {groupInfo.Members.Count} members");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to create group. Group name might already exist.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating group: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to create group: {ex.Message}");
            }
        }

        // Join an existing group
        public async Task JoinGroupById(int groupId, string username)
        {
            try
            {
                // Check if group exists and user is not already a member
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                if (DatabaseHelper.IsUserRoomMember(username, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You are already a member of this group.");
                    return;
                }
                
                // Add user to group
                bool success = DatabaseHelper.AddUserToRoom(username, groupId, false);
                
                if (success)
                {
                    // Add user to SignalR group
                    await Groups.Add(Context.ConnectionId, $"group_{groupId}");
                    
                    // Get updated group info
                    groupInfo = DatabaseHelper.GetChatRoom(groupId);
                    
                    // Notify all group members about the new member
                    await Clients.Group($"group_{groupId}").UserJoinedGroup(new
                    {
                        GroupId = groupId,
                        GroupName = groupInfo.Name,
                        Username = username,
                        JoinedAt = DateTime.Now,
                        MemberCount = groupInfo.MemberCount
                    });
                    
                    // Send updated group list to the new member
                    await SendUserGroupList(username);
                    
                    Console.WriteLine($"User {username} joined group '{groupInfo.Name}' (ID: {groupId})");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to join group.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error joining group: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to join group: {ex.Message}");
            }
        }

        // Leave a group
        public async Task LeaveGroup(int groupId, string username)
        {
            try
            {
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                if (!DatabaseHelper.IsUserRoomMember(username, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You are not a member of this group.");
                    return;
                }
                
                // Remove user from group
                bool success = DatabaseHelper.RemoveUserFromRoom(username, groupId);
                
                if (success)
                {
                    // Remove user from SignalR group
                    await Groups.Remove(Context.ConnectionId, $"group_{groupId}");
                    
                    // Get updated group info
                    groupInfo = DatabaseHelper.GetChatRoom(groupId);
                    
                    // If group is empty, delete it
                    if (groupInfo.MemberCount == 0)
                    {
                        DatabaseHelper.DeleteChatRoom(groupId, username);
                        await Clients.Group($"group_{groupId}").GroupDeleted(groupId);
                    }
                    else
                    {
                        // Notify remaining group members
                        await Clients.Group($"group_{groupId}").UserLeftGroup(new
                        {
                            GroupId = groupId,
                            GroupName = groupInfo.Name,
                            Username = username,
                            LeftAt = DateTime.Now,
                            MemberCount = groupInfo.MemberCount
                        });
                    }
                    
                    // Send updated group list to the user who left
                    await SendUserGroupList(username);
                    
                    Console.WriteLine($"User {username} left group '{groupInfo.Name}' (ID: {groupId})");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to leave group.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error leaving group: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to leave group: {ex.Message}");
            }
        }

        // Send a message to a group
        public async Task SendGroupMessage(string fromUser, int groupId, string message)
        {
            try
            {
                // Verify user is a member of the group
                if (!DatabaseHelper.IsUserRoomMember(fromUser, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You are not a member of this group.");
                    return;
                }
                
                // Get group information
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                // Store message in database
                var messageId = DatabaseHelper.SaveGroupMessage(fromUser, groupId, message, "group");
                
                if (messageId > 0)
                {
                    var messageData = new
                    {
                        MessageId = messageId,
                        From = fromUser,
                        To = groupInfo.Name,
                        GroupId = groupId,
                        Message = message,
                        Timestamp = DateTime.Now,
                        MessageType = "group",
                        GroupMemberCount = groupInfo.MemberCount
                    };

                    // Send to all users in the group
                    await Clients.Group($"group_{groupId}").ReceiveMessage(messageData);
                    
                    Console.WriteLine($"Group message sent from {fromUser} to group '{groupInfo.Name}' (ID: {groupId}): {message}");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to send message.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending group message: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to send group message: {ex.Message}");
            }
        }

        // Get group chat history
        public async Task GetGroupChatHistory(int groupId, string username)
        {
            try
            {
                // Verify user is a member of the group
                if (!DatabaseHelper.IsUserRoomMember(username, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You are not a member of this group.");
                    return;
                }
                
                var messages = DatabaseHelper.GetGroupChatHistory(groupId);
                await Clients.Caller.ReceiveGroupChatHistory(groupId, messages);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting group chat history: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to load group chat history: {ex.Message}");
            }
        }

        // Send file message to group
        public async Task SendGroupFileMessage(string fromUser, int groupId, string fileName, string fileUrl)
        {
            try
            {
                // Verify user is a member of the group
                if (!DatabaseHelper.IsUserRoomMember(fromUser, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You are not a member of this group.");
                    return;
                }
                
                // Save the file message to database
                string fileContent = $"file:{fileName}|{fileUrl}";
                int messageId = DatabaseHelper.SaveGroupMessage(fromUser, groupId, fileContent, "file");
                
                if (messageId > 0)
                {
                    // Send to all group members
                    await Clients.Group($"group_{groupId}").ReceiveFileMessage(new
                    {
                        From = fromUser,
                        GroupId = groupId,
                        FileName = fileName,
                        FileUrl = fileUrl,
                        Timestamp = DateTime.Now,
                        MessageId = messageId,
                        IsDelivered = true,
                        IsRead = false,
                        MessageType = "group"
                    });
                    
                    Console.WriteLine($"File '{fileName}' sent to group {groupId} by {fromUser}");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to send file message.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending group file message: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to send file message: {ex.Message}");
            }
        }

        // Add member to group (admin only)
        public async Task AddGroupMember(int groupId, string targetUsername, string adminUsername)
        {
            try
            {
                // Verify admin privileges
                if (!DatabaseHelper.IsUserRoomAdmin(adminUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You don't have permission to add members to this group.");
                    return;
                }
                
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                if (DatabaseHelper.IsUserRoomMember(targetUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("User is already a member of this group.");
                    return;
                }
                
                // Add user to group
                bool success = DatabaseHelper.AddUserToRoom(targetUsername, groupId, false);
                
                if (success)
                {
                    // Add user to SignalR group if online
                    if (ConnectedUsers.ContainsKey(targetUsername))
                    {
                        string targetConnectionId = ConnectedUsers[targetUsername];
                        await Groups.Add(targetConnectionId, $"group_{groupId}");
                    }
                    
                    // Get updated group info
                    groupInfo = DatabaseHelper.GetChatRoom(groupId);
                    
                    // Notify all group members
                    await Clients.Group($"group_{groupId}").MemberAdded(new
                    {
                        GroupId = groupId,
                        GroupName = groupInfo.Name,
                        AddedUsername = targetUsername,
                        AddedBy = adminUsername,
                        AddedAt = DateTime.Now,
                        MemberCount = groupInfo.MemberCount
                    });
                    
                    // Send updated group list to the new member
                    await SendUserGroupList(targetUsername);
                    
                    Console.WriteLine($"Admin {adminUsername} added {targetUsername} to group '{groupInfo.Name}' (ID: {groupId})");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to add member to group.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding group member: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to add member: {ex.Message}");
            }
        }

        // Remove member from group (admin only)
        public async Task RemoveGroupMember(int groupId, string targetUsername, string adminUsername)
        {
            try
            {
                // Verify admin privileges
                if (!DatabaseHelper.IsUserRoomAdmin(adminUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You don't have permission to remove members from this group.");
                    return;
                }
                
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                if (!DatabaseHelper.IsUserRoomMember(targetUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("User is not a member of this group.");
                    return;
                }
                
                // Don't allow removing the group creator (unless they're removing themselves)
                if (groupInfo.CreatedBy == targetUsername && adminUsername != targetUsername)
                {
                    await Clients.Caller.ErrorOccurred("Cannot remove the group creator.");
                    return;
                }
                
                // Remove user from group
                bool success = DatabaseHelper.RemoveUserFromRoom(targetUsername, groupId);
                
                if (success)
                {
                    // Remove user from SignalR group if online
                    if (ConnectedUsers.ContainsKey(targetUsername))
                    {
                        string targetConnectionId = ConnectedUsers[targetUsername];
                        await Groups.Remove(targetConnectionId, $"group_{groupId}");
                    }
                    
                    // Get updated group info
                    groupInfo = DatabaseHelper.GetChatRoom(groupId);
                    
                    // Notify all group members
                    await Clients.Group($"group_{groupId}").MemberRemoved(new
                    {
                        GroupId = groupId,
                        GroupName = groupInfo.Name,
                        RemovedUsername = targetUsername,
                        RemovedBy = adminUsername,
                        RemovedAt = DateTime.Now,
                        MemberCount = groupInfo.MemberCount
                    });
                    
                    // Send updated group list to the removed member
                    await SendUserGroupList(targetUsername);
                    
                    Console.WriteLine($"Admin {adminUsername} removed {targetUsername} from group '{groupInfo.Name}' (ID: {groupId})");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to remove member from group.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error removing group member: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to remove member: {ex.Message}");
            }
        }

        // Promote member to admin (admin only)
        public async Task PromoteGroupMember(int groupId, string targetUsername, string adminUsername)
        {
            try
            {
                // Verify admin privileges
                if (!DatabaseHelper.IsUserRoomAdmin(adminUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You don't have permission to promote members in this group.");
                    return;
                }
                
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                if (!DatabaseHelper.IsUserRoomMember(targetUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("User is not a member of this group.");
                    return;
                }
                
                if (DatabaseHelper.IsUserRoomAdmin(targetUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("User is already an admin of this group.");
                    return;
                }
                
                // Promote user to admin
                bool success = DatabaseHelper.UpdateUserAdminStatus(targetUsername, groupId, true);
                
                if (success)
                {
                    // Notify all group members
                    await Clients.Group($"group_{groupId}").MemberPromoted(new
                    {
                        GroupId = groupId,
                        GroupName = groupInfo.Name,
                        PromotedUsername = targetUsername,
                        PromotedBy = adminUsername,
                        PromotedAt = DateTime.Now
                    });
                    
                    Console.WriteLine($"Admin {adminUsername} promoted {targetUsername} to admin in group '{groupInfo.Name}' (ID: {groupId})");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to promote member.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error promoting group member: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to promote member: {ex.Message}");
            }
        }

        // Demote admin to regular member (admin only)
        public async Task DemoteGroupMember(int groupId, string targetUsername, string adminUsername)
        {
            try
            {
                // Verify admin privileges
                if (!DatabaseHelper.IsUserRoomAdmin(adminUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You don't have permission to demote members in this group.");
                    return;
                }
                
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                if (!DatabaseHelper.IsUserRoomMember(targetUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("User is not a member of this group.");
                    return;
                }
                
                if (!DatabaseHelper.IsUserRoomAdmin(targetUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("User is not an admin of this group.");
                    return;
                }
                
                // Don't allow demoting the group creator
                if (groupInfo.CreatedBy == targetUsername)
                {
                    await Clients.Caller.ErrorOccurred("Cannot demote the group creator.");
                    return;
                }
                
                // Demote user from admin
                bool success = DatabaseHelper.UpdateUserAdminStatus(targetUsername, groupId, false);
                
                if (success)
                {
                    // Notify all group members
                    await Clients.Group($"group_{groupId}").MemberDemoted(new
                    {
                        GroupId = groupId,
                        GroupName = groupInfo.Name,
                        DemotedUsername = targetUsername,
                        DemotedBy = adminUsername,
                        DemotedAt = DateTime.Now
                    });
                    
                    Console.WriteLine($"Admin {adminUsername} demoted {targetUsername} from admin in group '{groupInfo.Name}' (ID: {groupId})");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to demote member.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error demoting group member: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to demote member: {ex.Message}");
            }
        }

        // Update group information (admin only)
        public async Task UpdateGroupInfo(int groupId, string newName, string newDescription, bool? isPrivate, string adminUsername)
        {
            try
            {
                // Verify admin privileges
                if (!DatabaseHelper.IsUserRoomAdmin(adminUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You don't have permission to update this group.");
                    return;
                }
                
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                // Update group information
                bool success = DatabaseHelper.UpdateChatRoom(groupId, newName, newDescription, isPrivate);
                
                if (success)
                {
                    // Get updated group info
                    groupInfo = DatabaseHelper.GetChatRoom(groupId);
                    
                    // Notify all group members
                    await Clients.Group($"group_{groupId}").GroupInfoUpdated(new
                    {
                        GroupId = groupId,
                        Name = groupInfo.Name,
                        Description = groupInfo.Description,
                        IsPrivate = groupInfo.IsPrivate,
                        UpdatedBy = adminUsername,
                        UpdatedAt = DateTime.Now
                    });
                    
                    Console.WriteLine($"Admin {adminUsername} updated group '{groupInfo.Name}' (ID: {groupId})");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to update group information.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating group info: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to update group: {ex.Message}");
            }
        }

        // Get user's groups
        public async Task GetUserGroups(string username)
        {
            try
            {
                await SendUserGroupList(username);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting user groups: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to load groups: {ex.Message}");
            }
        }

        // Get available groups to join
        public async Task GetAvailableGroups(string username)
        {
            try
            {
                var availableGroups = DatabaseHelper.GetAvailableGroups(username);
                await Clients.Caller.ReceiveAvailableGroups(availableGroups.Select(g => new
                {
                    GroupId = g.Id,
                    Name = g.Name,
                    Description = g.Description,
                    IsPrivate = g.IsPrivate,
                    CreatedAt = g.CreatedAt,
                    CreatedBy = g.CreatedBy,
                    MemberCount = g.MemberCount,
                    LastMessageAt = g.LastMessageAt,
                    LastMessage = g.LastMessage
                }).ToList());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting available groups: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to load available groups: {ex.Message}");
            }
        }

        // Send user's group list
        private async Task SendUserGroupList(string username)
        {
            try
            {
                var userGroups = DatabaseHelper.GetUserChatRooms(username);
                await Clients.Caller.ReceiveUserGroups(userGroups.Select(g => new
                {
                    GroupId = g.Id,
                    Name = g.Name,
                    Description = g.Description,
                    IsPrivate = g.IsPrivate,
                    CreatedAt = g.CreatedAt,
                    CreatedBy = g.CreatedBy,
                    MemberCount = g.MemberCount,
                    IsAdmin = g.IsCurrentUserAdmin,
                    JoinedAt = g.UserJoinedAt,
                    LastMessageAt = g.LastMessageAt,
                    LastMessage = g.LastMessage,
                    Members = g.Members.Select(m => new
                    {
                        Username = m.Username,
                        IsAdmin = m.IsAdmin,
                        IsOnline = m.IsOnline,
                        JoinedAt = m.JoinedAt
                    }).ToList()
                }).ToList());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending user group list: {ex.Message}");
            }
        }

        // Delete group (admin only)
        public async Task DeleteGroup(int groupId, string adminUsername)
        {
            try
            {
                // Verify admin privileges
                if (!DatabaseHelper.IsUserRoomAdmin(adminUsername, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You don't have permission to delete this group.");
                    return;
                }
                
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                // Only group creator can delete the group
                if (groupInfo.CreatedBy != adminUsername)
                {
                    await Clients.Caller.ErrorOccurred("Only the group creator can delete the group.");
                    return;
                }
                
                // Get all members before deletion for notification
                var allMembers = groupInfo.Members;
                
                // Delete the group
                bool success = DatabaseHelper.DeleteChatRoom(groupId, adminUsername);
                
                if (success)
                {
                    // Notify all members about group deletion
                    await Clients.Group($"group_{groupId}").GroupDeleted(new
                    {
                        GroupId = groupId,
                        GroupName = groupInfo.Name,
                        DeletedBy = adminUsername,
                        DeletedAt = DateTime.Now
                    });
                    
                    // Send updated group lists to all members
                    foreach (var member in allMembers)
                    {
                        await SendUserGroupList(member.Username);
                    }
                    
                    Console.WriteLine($"Group '{groupInfo.Name}' (ID: {groupId}) deleted by {adminUsername}");
                }
                else
                {
                    await Clients.Caller.ErrorOccurred("Failed to delete group.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting group: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to delete group: {ex.Message}");
            }
        }

        // Get group information
        public async Task GetGroupInfo(int groupId, string username)
        {
            try
            {
                // Verify user is a member of the group
                if (!DatabaseHelper.IsUserRoomMember(username, groupId))
                {
                    await Clients.Caller.ErrorOccurred("You are not a member of this group.");
                    return;
                }
                
                var groupInfo = DatabaseHelper.GetChatRoom(groupId);
                if (groupInfo == null)
                {
                    await Clients.Caller.ErrorOccurred("Group not found.");
                    return;
                }
                
                await Clients.Caller.ReceiveGroupInfo(new
                {
                    GroupId = groupInfo.Id,
                    Name = groupInfo.Name,
                    Description = groupInfo.Description,
                    IsPrivate = groupInfo.IsPrivate,
                    CreatedAt = groupInfo.CreatedAt,
                    CreatedBy = groupInfo.CreatedBy,
                    MemberCount = groupInfo.MemberCount,
                    IsCurrentUserAdmin = DatabaseHelper.IsUserRoomAdmin(username, groupId),
                    Members = groupInfo.Members.Select(m => new
                    {
                        Username = m.Username,
                        Email = m.Email,
                        IsAdmin = m.IsAdmin,
                        IsOnline = m.IsOnline,
                        JoinedAt = m.JoinedAt,
                        LastSeen = m.LastSeen
                    }).ToList()
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting group info: {ex.Message}");
                await Clients.Caller.ErrorOccurred($"Failed to load group information: {ex.Message}");
            }
        }
    }
} 