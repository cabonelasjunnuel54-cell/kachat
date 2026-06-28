using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SigmaChatServer.ApiModels;
using Microsoft.AspNet.SignalR;
using Microsoft.Owin;

namespace SigmaChatServer
{
    public class SimpleRestApi
    {
        public SimpleRestApi()
        {
            // Constructor for OWIN integration
        }

        public async Task HandleOwinRequest(IOwinContext context)
        {
            var request = context.Request;
            var response = context.Response;

            // Add CORS headers
            response.Headers.Add("Access-Control-Allow-Origin", new[] { "*" });
            response.Headers.Add("Access-Control-Allow-Methods", new[] { "GET, POST, PUT, DELETE, OPTIONS" });
            response.Headers.Add("Access-Control-Allow-Headers", new[] { "Content-Type, Authorization" });

            try
            {
                // Handle preflight OPTIONS request
                if (request.Method == "OPTIONS")
                {
                    response.StatusCode = 200;
                    return;
                }

                string path = request.Path.Value.ToLower();
                string method = request.Method.ToUpper();

                object result = null;
                int statusCode = 200;

                // Route the request
                if (path.StartsWith("/api/auth/"))
                {
                    result = await HandleAuthRequest(path, method, request);
                }
                else if (path.StartsWith("/api/messages/"))
                {
                    result = await HandleMessagesRequest(path, method, request);
                }
                else if (path.StartsWith("/api/users/"))
                {
                    result = await HandleUsersRequest(path, method, request);
                }
                else if (path.StartsWith("/api/files/"))
                {
                    result = await HandleFilesRequest(path, method, request);
                }
                else if (path.StartsWith("/uploads/"))
                {
                    var fileName = path.Substring("/uploads/".Length);
                    var decodedFileName = WebUtility.UrlDecode(fileName);
                    await FileUploader.ServeFileAsync(context, decodedFileName);
                    return; // Return here as ServeFileAsync handles the response directly
                }
                else
                {
                    result = new { success = false, message = "Endpoint not found" };
                    statusCode = 404;
                }

                // Send response
                await SendOwinJsonResponse(response, result, statusCode);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing request: {ex.Message}");
                await SendOwinJsonResponse(response, new { success = false, message = "Internal server error" }, 500);
            }
        }

        private async Task<object> HandleAuthRequest(string path, string method, IOwinRequest request)
        {
            if (method != "POST") return new { success = false, message = "Method not allowed" };

            if (path == "/api/auth/login")
            {
                var loginRequest = await ReadJsonBody<LoginRequest>(request);
                if (loginRequest == null) return new { success = false, message = "Invalid request data" };

                bool isAuthenticated = DatabaseHelper.AuthenticateUser(loginRequest.Username, loginRequest.Password);
                if (!isAuthenticated)
                    return new AuthResponse { Success = false, Message = "Invalid username or password" };

                var userInfo = DatabaseHelper.GetUserInfo(loginRequest.Username);
                if (userInfo == null)
                    return new AuthResponse { Success = false, Message = "User not found" };

                string token = JwtHelper.GenerateToken(userInfo.Username, userInfo.Id);
                DatabaseHelper.UpdateUserOnlineStatus(userInfo.Username, true);

                return new AuthResponse
                {
                    Success = true,
                    Message = "Login successful",
                    Token = token,
                    User = new UserDto
                    {
                        Id = userInfo.Id,
                        Username = userInfo.Username,
                        Email = userInfo.Email,
                        CreatedAt = userInfo.CreatedAt,
                        LastLogin = userInfo.LastLogin,
                        IsOnline = true
                    }
                };
            }
            else if (path == "/api/auth/register")
            {
                var registerRequest = await ReadJsonBody<RegisterRequest>(request);
                if (registerRequest == null) return new { success = false, message = "Invalid request data" };

                bool registrationSuccess = DatabaseHelper.RegisterUser(registerRequest.Username, registerRequest.Email, registerRequest.Password);
                if (!registrationSuccess)
                    return new AuthResponse { Success = false, Message = "Username or email already exists" };

                var userInfo = DatabaseHelper.GetUserInfo(registerRequest.Username);
                if (userInfo == null)
                    return new AuthResponse { Success = false, Message = "Registration failed" };

                string token = JwtHelper.GenerateToken(userInfo.Username, userInfo.Id);
                DatabaseHelper.UpdateUserOnlineStatus(userInfo.Username, true);

                return new AuthResponse
                {
                    Success = true,
                    Message = "Registration successful",
                    Token = token,
                    User = new UserDto
                    {
                        Id = userInfo.Id,
                        Username = userInfo.Username,
                        Email = userInfo.Email,
                        CreatedAt = userInfo.CreatedAt,
                        LastLogin = userInfo.LastLogin,
                        IsOnline = true
                    }
                };
            }
            else if (path == "/api/auth/logout")
            {
                string username = GetUsernameFromToken(request);
                if (!string.IsNullOrEmpty(username))
                    DatabaseHelper.UpdateUserOnlineStatus(username, false);

                return new ApiResponse { Success = true, Message = "Logout successful" };
            }
            else if (path == "/api/auth/validate")
            {
                string token = GetTokenFromRequest(request);
                if (string.IsNullOrEmpty(token))
                    return new ApiResponse { Success = false, Message = "No token provided" };

                bool isValid = JwtHelper.IsTokenValid(token);
                if (!isValid)
                    return new ApiResponse { Success = false, Message = "Invalid or expired token" };

                string username = JwtHelper.GetUsernameFromToken(token);
                var userInfo = DatabaseHelper.GetUserInfo(username);

                return new AuthResponse
                {
                    Success = true,
                    Message = "Token is valid",
                    User = userInfo != null ? new UserDto
                    {
                        Id = userInfo.Id,
                        Username = userInfo.Username,
                        Email = userInfo.Email,
                        CreatedAt = userInfo.CreatedAt,
                        LastLogin = userInfo.LastLogin,
                        IsOnline = true
                    } : null
                };
            }

            return new { success = false, message = "Unknown auth endpoint" };
        }

        private async Task<object> HandleMessagesRequest(string path, string method, IOwinRequest request)
        {
            string username = GetUsernameFromToken(request);
            if (string.IsNullOrEmpty(username))
                return new { success = false, message = "Unauthorized" };

            if (path == "/api/messages/send" && method == "POST")
            {
                var sendRequest = await ReadJsonBody<SendMessageRequest>(request);
                if (sendRequest == null) return new { success = false, message = "Invalid request data" };

                int messageId = DatabaseHelper.SaveMessage(username, sendRequest.ToUser, sendRequest.Content, sendRequest.MessageType);
                if (messageId == -1)
                    return new ApiResponse { Success = false, Message = "Failed to save message" };

                // Send via SignalR
                var hubContext = GlobalHost.ConnectionManager.GetHubContext<ChatHub>();
                var messageData = new
                {
                    MessageId = messageId,
                    From = username,
                    To = sendRequest.ToUser,
                    Message = sendRequest.Content,
                    Timestamp = DateTime.Now,
                    MessageType = sendRequest.MessageType,
                    IsDelivered = false,
                    IsRead = false
                };

                if (sendRequest.MessageType == "group")
                    hubContext.Clients.Group(sendRequest.ToUser).ReceiveMessage(messageData);
                else
                    hubContext.Clients.All.ReceiveMessage(messageData);

                return new ApiResponse<object>
                {
                    Success = true,
                    Message = "Message sent successfully",
                    Data = messageData
                };
            }
            else if (path.StartsWith("/api/messages/history/") && method == "GET")
            {
                string withUser = path.Substring("/api/messages/history/".Length);
                var messages = DatabaseHelper.GetChatHistory(username, withUser);

                var messageDtos = messages.Select(m => new MessageDto
                {
                    Content = m.Content,
                    SenderUsername = m.SenderUsername,
                    ReceiverUsername = m.ReceiverUsername,
                    SentAt = m.SentAt,
                    MessageType = m.MessageType,
                    IsEdited = false
                }).ToList();

                return new ApiResponse<ChatHistoryResponse>
                {
                    Success = true,
                    Message = "Chat history retrieved successfully",
                    Data = new ChatHistoryResponse
                    {
                        Messages = messageDtos,
                        TotalCount = messageDtos.Count,
                        Page = 1,
                        PageSize = 50,
                        HasMore = false
                    }
                };
            }
            else if (path == "/api/messages/conversations" && method == "GET")
            {
                var onlineUsers = DatabaseHelper.GetOnlineUsers();
                var conversations = onlineUsers
                    .Where(u => u.Username != username)
                    .Select(u => new
                    {
                        Username = u.Username,
                        IsOnline = true,
                        LastSeen = u.LastLogin
                    })
                    .ToList();

                return new ApiResponse<object>
                {
                    Success = true,
                    Message = "Conversations retrieved successfully",
                    Data = conversations
                };
            }
            else if (path == "/api/messages/search" && method == "POST")
            {
                var searchRequest = await ReadJsonBody<SearchRequest>(request);
                if (searchRequest == null) return new { success = false, message = "Invalid request data" };

                List<ChatMessage> searchResults;

                // Use the advanced search method that combines all criteria
                searchResults = DatabaseHelper.SearchMessages(
                    username, 
                    searchRequest.Keyword, 
                    searchRequest.User, 
                    searchRequest.StartDate, 
                    searchRequest.EndDate, 
                    searchRequest.Limit
                );

                var messageDtos = searchResults.Select(m => new MessageDto
                {
                    Id = m.Id,
                    Content = m.Content,
                    SenderUsername = m.SenderUsername,
                    ReceiverUsername = m.ReceiverUsername,
                    SentAt = m.SentAt,
                    MessageType = m.MessageType,
                    IsEdited = m.IsEdited,
                    EditedAt = m.EditedAt
                }).ToList();

                return new SearchResponse
                {
                    Success = true,
                    Message = $"Search completed. Found {messageDtos.Count} results.",
                    Results = messageDtos,
                    TotalResults = messageDtos.Count
                };
            }
            else if (path == "/api/messages/pin" && method == "POST")
            {
                var pinRequest = await ReadJsonBody<PinMessageRequest>(request);
                if (pinRequest == null) return new { success = false, message = "Invalid request data" };

                bool success = DatabaseHelper.PinMessage(pinRequest.MessageId, username);
                
                if (success)
                {
                    // Send via SignalR
                    var hubContext = GlobalHost.ConnectionManager.GetHubContext<ChatHub>();
                    await hubContext.Clients.All.PinMessage(pinRequest.MessageId, username);

                    return new ApiResponse { Success = true, Message = "Message pinned successfully" };
                }
                else
                {
                    return new ApiResponse { Success = false, Message = "Failed to pin message. You can only pin messages from conversations you're part of." };
                }
            }
            else if (path == "/api/messages/unpin" && method == "POST")
            {
                var pinRequest = await ReadJsonBody<PinMessageRequest>(request);
                if (pinRequest == null) return new { success = false, message = "Invalid request data" };

                bool success = DatabaseHelper.UnpinMessage(pinRequest.MessageId, username);
                
                if (success)
                {
                    // Send via SignalR
                    var hubContext = GlobalHost.ConnectionManager.GetHubContext<ChatHub>();
                    await hubContext.Clients.All.UnpinMessage(pinRequest.MessageId, username);

                    return new ApiResponse { Success = true, Message = "Message unpinned successfully" };
                }
                else
                {
                    return new ApiResponse { Success = false, Message = "Failed to unpin message. You can only unpin messages you pinned or from conversations you're part of." };
                }
            }
            else if (path.StartsWith("/api/messages/pinned/") && method == "GET")
            {
                string withUser = path.Substring("/api/messages/pinned/".Length);
                var pinnedMessages = DatabaseHelper.GetPinnedMessages(username, withUser);

                var messageDtos = pinnedMessages.Select(m => new MessageDto
                {
                    Id = m.Id,
                    Content = m.Content,
                    SenderUsername = m.SenderUsername,
                    ReceiverUsername = m.ReceiverUsername,
                    SentAt = m.SentAt,
                    MessageType = m.MessageType,
                    IsEdited = m.IsEdited,
                    EditedAt = m.EditedAt,
                    IsPinned = m.IsPinned,
                    PinnedAt = m.PinnedAt,
                    PinnedBy = m.PinnedBy
                }).ToList();

                return new PinnedMessagesResponse
                {
                    Success = true,
                    Message = $"Found {messageDtos.Count} pinned messages",
                    PinnedMessages = messageDtos
                };
            }

            return new { success = false, message = "Unknown messages endpoint" };
        }

        private Task<object> HandleUsersRequest(string path, string method, IOwinRequest request)
        {
            string username = GetUsernameFromToken(request);
            if (string.IsNullOrEmpty(username))
                return Task.FromResult<object>(new { success = false, message = "Unauthorized" });

            if (path == "/api/users/online" && method == "GET")
            {
                var onlineUsers = DatabaseHelper.GetOnlineUsers();
                var userDtos = onlineUsers.Select(u => new UserDto
                {
                    Id = u.Id,
                    Username = u.Username,
                    Email = u.Email,
                    CreatedAt = u.CreatedAt,
                    LastLogin = u.LastLogin,
                    IsOnline = true
                }).ToList();

                return Task.FromResult<object>(new ApiResponse<OnlineUsersResponse>
                {
                    Success = true,
                    Message = "Online users retrieved successfully",
                    Data = new OnlineUsersResponse
                    {
                        OnlineUsers = userDtos,
                        Count = userDtos.Count
                    }
                });
            }
            else if (path == "/api/users/profile" && method == "GET")
            {
                var userInfo = DatabaseHelper.GetUserInfo(username);
                if (userInfo == null)
                    return Task.FromResult<object>(new { success = false, message = "User not found" });

                return Task.FromResult<object>(new ApiResponse<UserDto>
                {
                    Success = true,
                    Message = "Profile retrieved successfully",
                    Data = new UserDto
                    {
                        Id = userInfo.Id,
                        Username = userInfo.Username,
                        Email = userInfo.Email,
                        CreatedAt = userInfo.CreatedAt,
                        LastLogin = userInfo.LastLogin,
                        IsOnline = true
                    }
                });
            }

            return Task.FromResult<object>(new { success = false, message = "Unknown users endpoint" });
        }

        private async Task<object> HandleFilesRequest(string path, string method, IOwinRequest request)
        {
            string username = GetUsernameFromToken(request);
            if (string.IsNullOrEmpty(username))
                return new { success = false, message = "Unauthorized" };

            if (path == "/api/files/upload" && method == "POST")
            {
                try
                {
                    var (fileUrl, _) = await FileUploader.SaveFileAsync(request);
                    return new ApiResponse<object>
                    {
                        Success = true,
                        Message = "File uploaded successfully",
                        Data = new { fileUrl }
                    };
                }
                catch (Exception ex)
                {
                    return new ApiResponse { Success = false, Message = ex.Message };
                }
            }

            return new { success = false, message = "Unknown files endpoint" };
        }

        private string GetTokenFromRequest(IOwinRequest request)
        {
            string authHeader = request.Headers["Authorization"];
            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
                return authHeader.Substring(7);
            return null;
        }

        private string GetUsernameFromToken(IOwinRequest request)
        {
            string token = GetTokenFromRequest(request);
            return !string.IsNullOrEmpty(token) ? JwtHelper.GetUsernameFromToken(token) : null;
        }

        private async Task<T> ReadJsonBody<T>(IOwinRequest request) where T : class
        {
            try
            {
                using (var reader = new StreamReader(request.Body))
                {
                    string json = await reader.ReadToEndAsync();
                    return JsonConvert.DeserializeObject<T>(json);
                }
            }
            catch
            {
                return null;
            }
        }

        private async Task SendOwinJsonResponse(IOwinResponse response, object data, int statusCode = 200)
        {
            try
            {
                response.StatusCode = statusCode;
                response.ContentType = "application/json";

                string json = JsonConvert.SerializeObject(data);
                byte[] buffer = Encoding.UTF8.GetBytes(json);

                response.ContentLength = buffer.Length;
                await response.WriteAsync(buffer);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending response: {ex.Message}");
            }
        }
    }

    // Extension method for LINQ
    public static class EnumerableExtensions
    {
        public static IEnumerable<TResult> Select<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, TResult> selector)
        {
            foreach (var item in source)
                yield return selector(item);
        }

        public static IEnumerable<T> Where<T>(this IEnumerable<T> source, Func<T, bool> predicate)
        {
            foreach (var item in source)
                if (predicate(item))
                    yield return item;
        }

        public static List<T> ToList<T>(this IEnumerable<T> source)
        {
            return new List<T>(source);
        }
    }
} 