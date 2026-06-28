using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Data.SQLite;
using System.Collections.Generic;
using System.Linq;

namespace SigmaChatServer
{
    public class DatabaseHelper
    {
        private static readonly string DatabasePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sigmachat.db");
        private static readonly string ConnectionString = $"Data Source={DatabasePath};Version=3;";

        // Initialize the database and create tables if they don't exist
        public static void InitializeDatabase()
        {
            try
            {
                // Create database file if it doesn't exist
                if (!File.Exists(DatabasePath))
                {
                    SQLiteConnection.CreateFile(DatabasePath);
                }

                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();
                    CreateTables(connection);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to initialize database: {ex.Message}");
            }
        }

        // Create necessary tables
        private static void CreateTables(SQLiteConnection connection)
        {
            string createUsersTable = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT UNIQUE NOT NULL,
                    Email TEXT UNIQUE NOT NULL,
                    PasswordHash TEXT NOT NULL,
                    Salt TEXT NOT NULL,
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                    LastLogin DATETIME,
                    IsOnline BOOLEAN DEFAULT 0
                );";

            string createChatRoomsTable = @"
                CREATE TABLE IF NOT EXISTS ChatRooms (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT,
                    IsPrivate BOOLEAN DEFAULT 0,
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                    CreatedBy INTEGER REFERENCES Users(Id)
                );";

            string createMessagesTable = @"
                CREATE TABLE IF NOT EXISTS Messages (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ChatRoomId INTEGER REFERENCES ChatRooms(Id),
                    SenderId INTEGER REFERENCES Users(Id),
                    Content TEXT NOT NULL,
                    MessageType TEXT DEFAULT 'private',
                    ReceiverUsername TEXT,
                    SentAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                    IsEdited BOOLEAN DEFAULT 0,
                    EditedAt DATETIME,
                    IsDelivered BOOLEAN DEFAULT 0,
                    DeliveredAt DATETIME,
                    IsRead BOOLEAN DEFAULT 0,
                    ReadAt DATETIME,
                    IsPinned BOOLEAN DEFAULT 0,
                    PinnedAt DATETIME,
                    PinnedBy TEXT
                );";

            string createUserChatRoomsTable = @"
                CREATE TABLE IF NOT EXISTS UserChatRooms (
                    UserId INTEGER REFERENCES Users(Id),
                    ChatRoomId INTEGER REFERENCES ChatRooms(Id),
                    JoinedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                    LastReadMessageId INTEGER,
                    PRIMARY KEY (UserId, ChatRoomId)
                );";

            string createReactionsTable = @"
                CREATE TABLE IF NOT EXISTS Reactions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    MessageId INTEGER REFERENCES Messages(Id) ON DELETE CASCADE,
                    Username TEXT NOT NULL,
                    Emoji TEXT NOT NULL,
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                    UNIQUE(MessageId, Username, Emoji)
                );";

            using (var command = new SQLiteCommand(createUsersTable, connection))
            {
                command.ExecuteNonQuery();
            }

            using (var command = new SQLiteCommand(createChatRoomsTable, connection))
            {
                command.ExecuteNonQuery();
            }

            using (var command = new SQLiteCommand(createMessagesTable, connection))
            {
                command.ExecuteNonQuery();
            }

            using (var command = new SQLiteCommand(createUserChatRoomsTable, connection))
            {
                command.ExecuteNonQuery();
            }

            using (var command = new SQLiteCommand(createReactionsTable, connection))
            {
                command.ExecuteNonQuery();
            }

            // Add pinned message columns to existing Messages table if they don't exist
            AddPinnedMessageColumns(connection);
            
            // Add group admin columns if they don't exist
            AddGroupAdminColumns();
        }

        // Add pinned message columns to existing Messages table if they don't exist
        private static void AddPinnedMessageColumns(SQLiteConnection connection)
        {
            try
            {
                // Check if IsPinned column exists
                string checkColumnQuery = "PRAGMA table_info(Messages)";
                bool isPinnedExists = false;
                bool pinnedAtExists = false;
                bool pinnedByExists = false;

                using (var command = new SQLiteCommand(checkColumnQuery, connection))
                {
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string columnName = reader["name"].ToString();
                            if (columnName == "IsPinned") isPinnedExists = true;
                            if (columnName == "PinnedAt") pinnedAtExists = true;
                            if (columnName == "PinnedBy") pinnedByExists = true;
                        }
                    }
                }

                // Add missing columns
                if (!isPinnedExists)
                {
                    using (var command = new SQLiteCommand("ALTER TABLE Messages ADD COLUMN IsPinned BOOLEAN DEFAULT 0", connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }

                if (!pinnedAtExists)
                {
                    using (var command = new SQLiteCommand("ALTER TABLE Messages ADD COLUMN PinnedAt DATETIME", connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }

                if (!pinnedByExists)
                {
                    using (var command = new SQLiteCommand("ALTER TABLE Messages ADD COLUMN PinnedBy TEXT", connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding pinned message columns: {ex.Message}");
            }
        }

        // Register a new user
        public static bool RegisterUser(string username, string email, string password)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    // Check if username or email already exists
                    if (UserExists(connection, username, email))
                    {
                        return false;
                    }

                    // Generate salt and hash password
                    string salt = GenerateSalt();
                    string passwordHash = HashPassword(password, salt);

                    string insertQuery = @"
                        INSERT INTO Users (Username, Email, PasswordHash, Salt, CreatedAt) 
                        VALUES (@username, @email, @passwordHash, @salt, @createdAt)";

                    using (var command = new SQLiteCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        command.Parameters.AddWithValue("@email", email);
                        command.Parameters.AddWithValue("@passwordHash", passwordHash);
                        command.Parameters.AddWithValue("@salt", salt);
                        command.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Authenticate user login
        public static bool AuthenticateUser(string username, string password)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT PasswordHash, Salt 
                        FROM Users 
                        WHERE Username = @username COLLATE NOCASE OR Email = @username COLLATE NOCASE";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string storedHash = reader["PasswordHash"].ToString();
                                string salt = reader["Salt"].ToString();
                                string inputHash = HashPassword(password, salt);

                                bool isValid = storedHash == inputHash;

                                if (isValid)
                                {
                                    reader.Close();
                                    UpdateLastLogin(connection, username);
                                }

                                return isValid;
                            }
                        }
                    }
                }
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Get user information
        public static UserInfo GetUserInfo(string username)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT Id, Username, Email, CreatedAt, LastLogin 
                        FROM Users 
                        WHERE Username = @username COLLATE NOCASE OR Email = @username COLLATE NOCASE";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new UserInfo
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Username = reader["Username"].ToString(),
                                    Email = reader["Email"].ToString(),
                                    CreatedAt = DateTime.Parse(reader["CreatedAt"].ToString()),
                                    LastLogin = reader["LastLogin"] != DBNull.Value ? 
                                               DateTime.Parse(reader["LastLogin"].ToString()) : (DateTime?)null
                                };
                            }
                        }
                    }
                }
                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Check if user exists
        private static bool UserExists(SQLiteConnection connection, string username, string email)
        {
            try
            {
                string selectQuery = @"
                    SELECT COUNT(*) 
                    FROM Users 
                    WHERE Username = @username COLLATE NOCASE OR Email = @email COLLATE NOCASE";

                using (var command = new SQLiteCommand(selectQuery, connection))
                {
                    command.Parameters.AddWithValue("@username", username);
                    command.Parameters.AddWithValue("@email", email);

                    int count = Convert.ToInt32(command.ExecuteScalar());
                    return count > 0;
                }
            }
            catch (Exception)
            {
                return true; // Assume exists on error to prevent duplicates
            }
        }

        // Update last login time
        private static void UpdateLastLogin(SQLiteConnection connection, string username)
        {
            try
            {
                string updateQuery = @"
                    UPDATE Users 
                    SET LastLogin = @lastLogin 
                    WHERE Username = @username COLLATE NOCASE OR Email = @username COLLATE NOCASE";

                using (var command = new SQLiteCommand(updateQuery, connection))
                {
                    command.Parameters.AddWithValue("@lastLogin", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    command.Parameters.AddWithValue("@username", username);
                    command.ExecuteNonQuery();
                }
            }
            catch (Exception)
            {
                // Ignore errors for login time update
            }
        }

        // Update user online status
        public static void UpdateUserOnlineStatus(string username, bool isOnline)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string updateQuery = @"
                        UPDATE Users 
                        SET IsOnline = @isOnline 
                        WHERE Username = @username COLLATE NOCASE OR Email = @username COLLATE NOCASE";

                    using (var command = new SQLiteCommand(updateQuery, connection))
                    {
                        command.Parameters.AddWithValue("@isOnline", isOnline ? 1 : 0);
                        command.Parameters.AddWithValue("@username", username);
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception)
            {
                // Ignore errors for status update
            }
        }

        // Get all online users
        public static List<UserInfo> GetOnlineUsers()
        {
            var onlineUsers = new List<UserInfo>();
            
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT Id, Username, Email, CreatedAt, LastLogin 
                        FROM Users 
                        WHERE IsOnline = 1";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                onlineUsers.Add(new UserInfo
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Username = reader["Username"].ToString(),
                                    Email = reader["Email"].ToString(),
                                    CreatedAt = DateTime.Parse(reader["CreatedAt"].ToString()),
                                    LastLogin = reader["LastLogin"] != DBNull.Value ? 
                                               DateTime.Parse(reader["LastLogin"].ToString()) : (DateTime?)null
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return empty list on error
            }

            return onlineUsers;
        }

        // Get all users (both online and offline)
        public static List<UserInfo> GetAllUsers()
        {
            var allUsers = new List<UserInfo>();
            
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT Id, Username, Email, CreatedAt, LastLogin 
                        FROM Users 
                        ORDER BY Username";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                allUsers.Add(new UserInfo
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Username = reader["Username"].ToString(),
                                    Email = reader["Email"].ToString(),
                                    CreatedAt = DateTime.Parse(reader["CreatedAt"].ToString()),
                                    LastLogin = reader["LastLogin"] != DBNull.Value ? 
                                               DateTime.Parse(reader["LastLogin"].ToString()) : (DateTime?)null
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return empty list on error
            }

            return allUsers;
        }

        // Save a message to the database
        public static int SaveMessage(string fromUser, string toUser, string content, string messageType)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    // Get sender and receiver user IDs
                    int senderId = GetUserId(connection, fromUser);
                    int receiverId = messageType == "group" ? -1 : GetUserId(connection, toUser); // -1 for group messages

                    if (senderId == -1 || (messageType == "private" && receiverId == -1))
                    {
                        return -1; // User not found
                    }

                    // Insert message
                    string insertQuery = @"
                        INSERT INTO Messages (SenderId, Content, MessageType, SentAt, ReceiverUsername, IsDelivered, IsRead) 
                        VALUES (@senderId, @content, @messageType, @sentAt, @receiverUsername, 0, 0);
                        SELECT last_insert_rowid();";

                    using (var command = new SQLiteCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@senderId", senderId);
                        command.Parameters.AddWithValue("@content", content);
                        command.Parameters.AddWithValue("@messageType", messageType);
                        command.Parameters.AddWithValue("@sentAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.Parameters.AddWithValue("@receiverUsername", toUser);

                        return Convert.ToInt32(command.ExecuteScalar());
                    }
                }
            }
            catch (Exception)
            {
                return -1;
            }
        }

        // Get a specific message by ID
        public static ChatMessage GetMessage(int messageId)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT m.*, u.Username as SenderUsername
                        FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE m.Id = @messageId";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@messageId", messageId);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new ChatMessage
                                {
                                    Id = messageId,
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"].ToString(),
                                    ChatRoomId = reader["ChatRoomId"] != DBNull.Value ? Convert.ToInt32(reader["ChatRoomId"]) : (int?)null,
                                    IsDelivered = Convert.ToBoolean(reader["IsDelivered"]),
                                    IsRead = Convert.ToBoolean(reader["IsRead"]),
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                    EditedAt = reader["EditedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null,
                                    IsPinned = reader["IsPinned"] != DBNull.Value ? Convert.ToBoolean(reader["IsPinned"]) : false,
                                    PinnedAt = reader["PinnedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["PinnedAt"].ToString()) : (DateTime?)null,
                                    PinnedBy = reader["PinnedBy"] != DBNull.Value ? reader["PinnedBy"].ToString() : null
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return null on error
            }
            return null;
        }

        // Update message delivery status
        public static bool UpdateMessageDeliveryStatus(int messageId, bool isDelivered)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string updateQuery = @"
                        UPDATE Messages 
                        SET IsDelivered = @isDelivered,
                            DeliveredAt = @deliveredAt
                        WHERE Id = @messageId";

                    using (var command = new SQLiteCommand(updateQuery, connection))
                    {
                        command.Parameters.AddWithValue("@isDelivered", isDelivered);
                        command.Parameters.AddWithValue("@deliveredAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.Parameters.AddWithValue("@messageId", messageId);

                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Update message read status
        public static bool UpdateMessageReadStatus(int messageId, bool isRead)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string updateQuery = @"
                        UPDATE Messages 
                        SET IsRead = @isRead,
                            ReadAt = @readAt
                        WHERE Id = @messageId";

                    using (var command = new SQLiteCommand(updateQuery, connection))
                    {
                        command.Parameters.AddWithValue("@isRead", isRead);
                        command.Parameters.AddWithValue("@readAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.Parameters.AddWithValue("@messageId", messageId);

                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Get unread messages between two users
        public static List<ChatMessage> GetUnreadMessages(string currentUser, string otherUser)
        {
            var messages = new List<ChatMessage>();
            
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT m.*, u.Username as SenderUsername
                        FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE m.ReceiverUsername = @currentUser 
                        AND u.Username = @otherUser
                        AND m.IsRead = 0
                        ORDER BY m.SentAt ASC";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@currentUser", currentUser);
                        command.Parameters.AddWithValue("@otherUser", otherUser);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int messageId = Convert.ToInt32(reader["Id"]);
                                var message = new ChatMessage
                                {
                                    Id = messageId,
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"].ToString(),
                                    IsDelivered = Convert.ToBoolean(reader["IsDelivered"]),
                                    IsRead = Convert.ToBoolean(reader["IsRead"]),
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                    EditedAt = reader["EditedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null,
                                    IsPinned = reader["IsPinned"] != DBNull.Value ? Convert.ToBoolean(reader["IsPinned"]) : false,
                                    PinnedAt = reader["PinnedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["PinnedAt"].ToString()) : (DateTime?)null,
                                    PinnedBy = reader["PinnedBy"] != DBNull.Value ? reader["PinnedBy"].ToString() : null
                                };
                                
                                // Load reactions for this message
                                message.Reactions = GetReactions(messageId);
                                
                                messages.Add(message);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return empty list on error
            }

            return messages;
        }

        // Get chat history between two users
        public static List<ChatMessage> GetChatHistory(string user1, string user2)
        {
            var messages = new List<ChatMessage>();
            
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT m.Id, m.Content, m.SentAt, m.MessageType, u.Username as SenderUsername, m.ReceiverUsername,
                               m.IsDelivered, m.IsRead, m.IsEdited, m.EditedAt, m.IsPinned, m.PinnedAt, m.PinnedBy
                        FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE (u.Username = @user1 AND m.ReceiverUsername = @user2) 
                           OR (u.Username = @user2 AND m.ReceiverUsername = @user1)
                        ORDER BY m.SentAt ASC";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@user1", user1);
                        command.Parameters.AddWithValue("@user2", user2);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int messageId = Convert.ToInt32(reader["Id"]);
                                var message = new ChatMessage
                                {
                                    Id = messageId,
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"].ToString(),
                                    IsDelivered = Convert.ToBoolean(reader["IsDelivered"]),
                                    IsRead = Convert.ToBoolean(reader["IsRead"]),
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                    EditedAt = reader["EditedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null
                                };
                                
                                // Load reactions for this message
                                message.Reactions = GetReactions(messageId);
                                
                                messages.Add(message);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return empty list on error
            }

            return messages;
        }

        // Get user ID by username
        private static int GetUserId(SQLiteConnection connection, string username)
        {
            try
            {
                string selectQuery = "SELECT Id FROM Users WHERE Username = @username COLLATE NOCASE";
                
                using (var command = new SQLiteCommand(selectQuery, connection))
                {
                    command.Parameters.AddWithValue("@username", username);
                    var result = command.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : -1;
                }
            }
            catch (Exception)
            {
                return -1;
            }
        }

        // Generate a random salt
        private static string GenerateSalt()
        {
            byte[] saltBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }

        // Hash password with salt using SHA256
        private static string HashPassword(string password, string salt)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] saltedPassword = Encoding.UTF8.GetBytes(password + salt);
                byte[] hash = sha256.ComputeHash(saltedPassword);
                return Convert.ToBase64String(hash);
            }
        }

        // Get the most recent message between two users (either direction)
        public static ChatMessage GetLastMessage(string user1, string user2)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT m.Id, m.Content, m.SentAt, m.MessageType,
                               u.Username as SenderUsername, m.ReceiverUsername,
                               m.IsDelivered, m.IsRead
                        FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE (u.Username = @user1 AND m.ReceiverUsername = @user2)
                           OR (u.Username = @user2 AND m.ReceiverUsername = @user1)
                        ORDER BY m.SentAt DESC
                        LIMIT 1";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@user1", user1);
                        command.Parameters.AddWithValue("@user2", user2);
                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new ChatMessage
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"].ToString(),
                                    IsDelivered = Convert.ToBoolean(reader["IsDelivered"]),
                                    IsRead = Convert.ToBoolean(reader["IsRead"])
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // ignore errors and return null
            }
            return null;
        }

        // Edit a message (only text messages)
        public static bool EditMessage(int messageId, string newContent, string username)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    // First verify the message exists and belongs to the user
                    string selectQuery = @"
                        SELECT m.MessageType, u.Username
                        FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE m.Id = @messageId";

                    using (var selectCommand = new SQLiteCommand(selectQuery, connection))
                    {
                        selectCommand.Parameters.AddWithValue("@messageId", messageId);
                        using (var reader = selectCommand.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return false; // Message not found
                            }

                            string messageType = reader["MessageType"].ToString();
                            string senderUsername = reader["Username"].ToString();

                            // Only allow editing text messages (not file messages)
                            if (messageType == "file")
                            {
                                return false; // Cannot edit file messages
                            }

                            // Only allow the original sender to edit
                            if (!string.Equals(senderUsername, username, StringComparison.OrdinalIgnoreCase))
                            {
                                return false; // Not the sender
                            }
                        }
                    }

                    // Update the message
                    string updateQuery = @"
                        UPDATE Messages 
                        SET Content = @newContent,
                            IsEdited = 1,
                            EditedAt = @editedAt
                        WHERE Id = @messageId";

                    using (var updateCommand = new SQLiteCommand(updateQuery, connection))
                    {
                        updateCommand.Parameters.AddWithValue("@newContent", newContent);
                        updateCommand.Parameters.AddWithValue("@editedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        updateCommand.Parameters.AddWithValue("@messageId", messageId);

                        return updateCommand.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Delete a message
        public static bool DeleteMessage(int messageId, string username)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    // First, check if the user owns this message
                    string checkQuery = @"
                        SELECT m.Id FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE m.Id = @messageId AND u.Username = @username COLLATE NOCASE";

                    using (var checkCommand = new SQLiteCommand(checkQuery, connection))
                    {
                        checkCommand.Parameters.AddWithValue("@messageId", messageId);
                        checkCommand.Parameters.AddWithValue("@username", username);

                        var result = checkCommand.ExecuteScalar();
                        if (result == null)
                        {
                            return false; // User doesn't own this message
                        }
                    }

                    // Mark the message as deleted by updating its content
                    string updateQuery = @"
                        UPDATE Messages 
                        SET Content = 'Deleted message',
                            MessageType = 'deleted',
                            IsEdited = 0,
                            EditedAt = NULL
                        WHERE Id = @messageId";

                    using (var command = new SQLiteCommand(updateQuery, connection))
                    {
                        command.Parameters.AddWithValue("@messageId", messageId);

                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Add a reaction to a message
        public static bool AddReaction(int messageId, string emoji, string username)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string insertQuery = @"
                        INSERT OR IGNORE INTO Reactions (MessageId, Username, Emoji, CreatedAt) 
                        VALUES (@messageId, @username, @emoji, @createdAt)";

                    using (var command = new SQLiteCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@messageId", messageId);
                        command.Parameters.AddWithValue("@username", username);
                        command.Parameters.AddWithValue("@emoji", emoji);
                        command.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Remove a reaction from a message
        public static bool RemoveReaction(int messageId, string emoji, string username)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string deleteQuery = @"
                        DELETE FROM Reactions 
                        WHERE MessageId = @messageId AND Username = @username AND Emoji = @emoji";

                    using (var command = new SQLiteCommand(deleteQuery, connection))
                    {
                        command.Parameters.AddWithValue("@messageId", messageId);
                        command.Parameters.AddWithValue("@username", username);
                        command.Parameters.AddWithValue("@emoji", emoji);

                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Get reactions for a message
        public static Dictionary<string, List<string>> GetReactions(int messageId)
        {
            var reactions = new Dictionary<string, List<string>>();

            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT Emoji, Username 
                        FROM Reactions 
                        WHERE MessageId = @messageId 
                        ORDER BY Emoji, CreatedAt";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@messageId", messageId);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string emoji = reader["Emoji"].ToString();
                                string username = reader["Username"].ToString();

                                if (!reactions.ContainsKey(emoji))
                                {
                                    reactions[emoji] = new List<string>();
                                }
                                reactions[emoji].Add(username);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return empty dictionary on error
            }

            return reactions;
        }

        // Search messages by keyword for a specific user
        public static List<ChatMessage> SearchMessagesByKeyword(string currentUser, string keyword, int limit = 50)
        {
            var messages = new List<ChatMessage>();
            
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT m.Id, m.Content, m.SentAt, m.MessageType, u.Username as SenderUsername, m.ReceiverUsername,
                               m.IsDelivered, m.IsRead, m.IsEdited, m.EditedAt, m.IsPinned, m.PinnedAt, m.PinnedBy
                        FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE (u.Username = @currentUser OR m.ReceiverUsername = @currentUser) 
                        AND m.Content LIKE @keyword COLLATE NOCASE
                        AND m.MessageType != 'deleted'
                        ORDER BY m.SentAt DESC
                        LIMIT @limit";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@currentUser", currentUser);
                        command.Parameters.AddWithValue("@keyword", $"%{keyword}%");
                        command.Parameters.AddWithValue("@limit", limit);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int messageId = Convert.ToInt32(reader["Id"]);
                                var message = new ChatMessage
                                {
                                    Id = messageId,
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"].ToString(),
                                    IsDelivered = Convert.ToBoolean(reader["IsDelivered"]),
                                    IsRead = Convert.ToBoolean(reader["IsRead"]),
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                    EditedAt = reader["EditedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null,
                                    IsPinned = reader["IsPinned"] != DBNull.Value ? Convert.ToBoolean(reader["IsPinned"]) : false,
                                    PinnedAt = reader["PinnedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["PinnedAt"].ToString()) : (DateTime?)null,
                                    PinnedBy = reader["PinnedBy"] != DBNull.Value ? reader["PinnedBy"].ToString() : null
                                };
                                
                                // Load reactions for this message
                                message.Reactions = GetReactions(messageId);
                                
                                messages.Add(message);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return empty list on error
            }

            return messages;
        }

        // Search messages by sender/receiver username for a specific user
        public static List<ChatMessage> SearchMessagesByUser(string currentUser, string targetUser, int limit = 50)
        {
            var messages = new List<ChatMessage>();
            
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT m.Id, m.Content, m.SentAt, m.MessageType, u.Username as SenderUsername, m.ReceiverUsername,
                               m.IsDelivered, m.IsRead, m.IsEdited, m.EditedAt, m.IsPinned, m.PinnedAt, m.PinnedBy
                        FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE ((u.Username = @currentUser AND m.ReceiverUsername = @targetUser) 
                           OR (u.Username = @targetUser AND m.ReceiverUsername = @currentUser))
                        AND m.MessageType != 'deleted'
                        ORDER BY m.SentAt DESC
                        LIMIT @limit";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@currentUser", currentUser);
                        command.Parameters.AddWithValue("@targetUser", targetUser);
                        command.Parameters.AddWithValue("@limit", limit);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int messageId = Convert.ToInt32(reader["Id"]);
                                var message = new ChatMessage
                                {
                                    Id = messageId,
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"].ToString(),
                                    IsDelivered = Convert.ToBoolean(reader["IsDelivered"]),
                                    IsRead = Convert.ToBoolean(reader["IsRead"]),
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                    EditedAt = reader["EditedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null,
                                    IsPinned = reader["IsPinned"] != DBNull.Value ? Convert.ToBoolean(reader["IsPinned"]) : false,
                                    PinnedAt = reader["PinnedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["PinnedAt"].ToString()) : (DateTime?)null,
                                    PinnedBy = reader["PinnedBy"] != DBNull.Value ? reader["PinnedBy"].ToString() : null
                                };
                                
                                // Load reactions for this message
                                message.Reactions = GetReactions(messageId);
                                
                                messages.Add(message);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return empty list on error
            }

            return messages;
        }

        // Search messages by date range for a specific user
        public static List<ChatMessage> SearchMessagesByDateRange(string currentUser, DateTime startDate, DateTime endDate, int limit = 50)
        {
            var messages = new List<ChatMessage>();
            
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT m.Id, m.Content, m.SentAt, m.MessageType, u.Username as SenderUsername, m.ReceiverUsername,
                               m.IsDelivered, m.IsRead, m.IsEdited, m.EditedAt, m.IsPinned, m.PinnedAt, m.PinnedBy
                        FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE (u.Username = @currentUser OR m.ReceiverUsername = @currentUser) 
                        AND DATE(m.SentAt) BETWEEN DATE(@startDate) AND DATE(@endDate)
                        AND m.MessageType != 'deleted'
                        ORDER BY m.SentAt DESC
                        LIMIT @limit";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@currentUser", currentUser);
                        command.Parameters.AddWithValue("@startDate", startDate.ToString("yyyy-MM-dd"));
                        command.Parameters.AddWithValue("@endDate", endDate.ToString("yyyy-MM-dd"));
                        command.Parameters.AddWithValue("@limit", limit);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int messageId = Convert.ToInt32(reader["Id"]);
                                var message = new ChatMessage
                                {
                                    Id = messageId,
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"].ToString(),
                                    IsDelivered = Convert.ToBoolean(reader["IsDelivered"]),
                                    IsRead = Convert.ToBoolean(reader["IsRead"]),
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                    EditedAt = reader["EditedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null,
                                    IsPinned = reader["IsPinned"] != DBNull.Value ? Convert.ToBoolean(reader["IsPinned"]) : false,
                                    PinnedAt = reader["PinnedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["PinnedAt"].ToString()) : (DateTime?)null,
                                    PinnedBy = reader["PinnedBy"] != DBNull.Value ? reader["PinnedBy"].ToString() : null
                                };
                                
                                // Load reactions for this message
                                message.Reactions = GetReactions(messageId);
                                
                                messages.Add(message);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return empty list on error
            }

            return messages;
        }

        // Advanced search combining multiple criteria
        public static List<ChatMessage> SearchMessages(string currentUser, string keyword = null, string targetUser = null, DateTime? startDate = null, DateTime? endDate = null, int limit = 50)
        {
            var messages = new List<ChatMessage>();
            
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    var whereConditions = new List<string>();
                    whereConditions.Add("(u.Username = @currentUser OR m.ReceiverUsername = @currentUser)");
                    whereConditions.Add("m.MessageType != 'deleted'");

                    if (!string.IsNullOrWhiteSpace(keyword))
                    {
                        whereConditions.Add("m.Content LIKE @keyword COLLATE NOCASE");
                    }

                    if (!string.IsNullOrWhiteSpace(targetUser))
                    {
                        whereConditions.Add("(u.Username = @targetUser OR m.ReceiverUsername = @targetUser)");
                    }

                    if (startDate.HasValue)
                    {
                        whereConditions.Add("DATE(m.SentAt) >= DATE(@startDate)");
                    }

                    if (endDate.HasValue)
                    {
                        whereConditions.Add("DATE(m.SentAt) <= DATE(@endDate)");
                    }

                    string selectQuery = $@"
                        SELECT m.Id, m.Content, m.SentAt, m.MessageType, u.Username as SenderUsername, m.ReceiverUsername,
                               m.IsDelivered, m.IsRead, m.IsEdited, m.EditedAt, m.IsPinned, m.PinnedAt, m.PinnedBy
                        FROM Messages m
                        INNER JOIN Users u ON m.SenderId = u.Id
                        WHERE {string.Join(" AND ", whereConditions)}
                        ORDER BY m.SentAt DESC
                        LIMIT @limit";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@currentUser", currentUser);
                        command.Parameters.AddWithValue("@limit", limit);

                        if (!string.IsNullOrWhiteSpace(keyword))
                        {
                            command.Parameters.AddWithValue("@keyword", $"%{keyword}%");
                        }

                        if (!string.IsNullOrWhiteSpace(targetUser))
                        {
                            command.Parameters.AddWithValue("@targetUser", targetUser);
                        }

                        if (startDate.HasValue)
                        {
                            command.Parameters.AddWithValue("@startDate", startDate.Value.ToString("yyyy-MM-dd"));
                        }

                        if (endDate.HasValue)
                        {
                            command.Parameters.AddWithValue("@endDate", endDate.Value.ToString("yyyy-MM-dd"));
                        }

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int messageId = Convert.ToInt32(reader["Id"]);
                                var message = new ChatMessage
                                {
                                    Id = messageId,
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"].ToString(),
                                    IsDelivered = Convert.ToBoolean(reader["IsDelivered"]),
                                    IsRead = Convert.ToBoolean(reader["IsRead"]),
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                    EditedAt = reader["EditedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null,
                                    IsPinned = reader["IsPinned"] != DBNull.Value ? Convert.ToBoolean(reader["IsPinned"]) : false,
                                    PinnedAt = reader["PinnedAt"] != DBNull.Value ? 
                                               DateTime.Parse(reader["PinnedAt"].ToString()) : (DateTime?)null,
                                    PinnedBy = reader["PinnedBy"] != DBNull.Value ? reader["PinnedBy"].ToString() : null
                                };
                                
                                // Load reactions for this message
                                message.Reactions = GetReactions(messageId);
                                
                                messages.Add(message);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return empty list on error
            }

            return messages;
        }

        // Pin a message
        public static bool PinMessage(int messageId, string username)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    // First verify the message exists and the user has permission to pin it
                    var message = GetMessage(messageId);
                    if (message == null)
                        return false;

                    // Check permission based on message type
                    bool hasPermission = false;
                    
                    if (message.ChatRoomId.HasValue)
                    {
                        // Group message - check if user is a member of the group
                        hasPermission = IsUserRoomMember(username, message.ChatRoomId.Value);
                    }
                    else
                    {
                        // Private message - check if user is sender or receiver
                        hasPermission = (message.SenderUsername == username || message.ReceiverUsername == username);
                    }
                    
                    if (!hasPermission)
                        return false;

                    string updateQuery = @"
                        UPDATE Messages 
                        SET IsPinned = 1,
                            PinnedAt = @pinnedAt,
                            PinnedBy = @pinnedBy
                        WHERE Id = @messageId";

                    using (var command = new SQLiteCommand(updateQuery, connection))
                    {
                        command.Parameters.AddWithValue("@pinnedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.Parameters.AddWithValue("@pinnedBy", username);
                        command.Parameters.AddWithValue("@messageId", messageId);

                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Unpin a message
        public static bool UnpinMessage(int messageId, string username)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    // First verify the message exists and the user has permission to unpin it
                    var message = GetMessage(messageId);
                    if (message == null)
                        return false;

                    // Check permission based on message type
                    bool hasPermission = false;
                    
                    if (message.ChatRoomId.HasValue)
                    {
                        // Group message - check if user is a member of the group or the one who pinned it
                        hasPermission = IsUserRoomMember(username, message.ChatRoomId.Value) || message.PinnedBy == username;
                    }
                    else
                    {
                        // Private message - check if user is sender, receiver, or the one who pinned it
                        hasPermission = (message.SenderUsername == username || message.ReceiverUsername == username || message.PinnedBy == username);
                    }
                    
                    if (!hasPermission)
                        return false;

                    string updateQuery = @"
                        UPDATE Messages 
                        SET IsPinned = 0,
                            PinnedAt = NULL,
                            PinnedBy = NULL
                        WHERE Id = @messageId";

                    using (var command = new SQLiteCommand(updateQuery, connection))
                    {
                        command.Parameters.AddWithValue("@messageId", messageId);
                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Get pinned messages for a conversation
        public static List<ChatMessage> GetPinnedMessages(string user1, string user2)
        {
            var pinnedMessages = new List<ChatMessage>();
            
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT m.Id, m.Content, m.SentAt, m.MessageType, m.IsEdited, m.EditedAt, 
                               m.IsPinned, m.PinnedAt, m.PinnedBy,
                               sender.Username as SenderUsername, 
                               m.ReceiverUsername, m.ChatRoomId
                        FROM Messages m
                        INNER JOIN Users sender ON m.SenderId = sender.Id
                        WHERE m.IsPinned = 1 
                              AND m.MessageType = 'private'
                          AND ((sender.Username = @user1 AND m.ReceiverUsername = @user2) OR 
                               (sender.Username = @user2 AND m.ReceiverUsername = @user1))
                        ORDER BY m.PinnedAt DESC";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@user1", user1);
                        command.Parameters.AddWithValue("@user2", user2);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var message = new ChatMessage
                                {
                                        Id = Convert.ToInt32(reader["Id"]),
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"].ToString(),
                                        ChatRoomId = reader["ChatRoomId"] != DBNull.Value ? Convert.ToInt32(reader["ChatRoomId"]) : (int?)null,
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                        EditedAt = reader["EditedAt"] != DBNull.Value ? DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null,
                                        IsPinned = Convert.ToBoolean(reader["IsPinned"]),
                                        PinnedAt = reader["PinnedAt"] != DBNull.Value ? DateTime.Parse(reader["PinnedAt"].ToString()) : (DateTime?)null,
                                        PinnedBy = reader["PinnedBy"]?.ToString()
                                    };

                                    // Get reactions for this message
                                    message.Reactions = GetReactions(message.Id);

                                    pinnedMessages.Add(message);
                                }
                            }
                        }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting pinned messages: {ex.Message}");
            }

            return pinnedMessages;
        }

        // Get pinned messages for a group
        public static List<ChatMessage> GetGroupPinnedMessages(int groupId)
        {
            var pinnedMessages = new List<ChatMessage>();

            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT m.Id, m.Content, m.SentAt, m.MessageType, m.IsEdited, m.EditedAt, 
                               m.IsPinned, m.PinnedAt, m.PinnedBy,
                               sender.Username as SenderUsername, 
                               m.ReceiverUsername, m.ChatRoomId
                        FROM Messages m
                        INNER JOIN Users sender ON m.SenderId = sender.Id
                        WHERE m.IsPinned = 1 
                          AND m.ChatRoomId = @groupId
                        ORDER BY m.PinnedAt DESC";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@groupId", groupId);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var message = new ChatMessage
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["ReceiverUsername"]?.ToString(),
                                    ChatRoomId = reader["ChatRoomId"] != DBNull.Value ? Convert.ToInt32(reader["ChatRoomId"]) : (int?)null,
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                    EditedAt = reader["EditedAt"] != DBNull.Value ? DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null,
                                    IsPinned = Convert.ToBoolean(reader["IsPinned"]),
                                    PinnedAt = reader["PinnedAt"] != DBNull.Value ? DateTime.Parse(reader["PinnedAt"].ToString()) : (DateTime?)null,
                                    PinnedBy = reader["PinnedBy"]?.ToString()
                                };

                                // Get reactions for this message
                                message.Reactions = GetReactions(message.Id);

                                pinnedMessages.Add(message);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting group pinned messages: {ex.Message}");
            }

            return pinnedMessages;
        }

        // ==================== GROUP CHAT MANAGEMENT METHODS ====================

        // Create a new chat room/group
        public static int CreateChatRoom(string name, string description, bool isPrivate, string createdBy)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    // Check if room name already exists
                    string checkQuery = "SELECT COUNT(*) FROM ChatRooms WHERE Name = @name COLLATE NOCASE";
                    using (var checkCommand = new SQLiteCommand(checkQuery, connection))
                    {
                        checkCommand.Parameters.AddWithValue("@name", name);
                        int count = Convert.ToInt32(checkCommand.ExecuteScalar());
                        if (count > 0)
                        {
                            return -1; // Room name already exists
                        }
                    }

                    // Get creator user ID
                    int creatorId = GetUserId(connection, createdBy);
                    if (creatorId == -1) return -1;

                    // Create the room
                    string insertQuery = @"
                        INSERT INTO ChatRooms (Name, Description, IsPrivate, CreatedAt, CreatedBy) 
                        VALUES (@name, @description, @isPrivate, @createdAt, @createdBy);
                        SELECT last_insert_rowid();";

                    using (var command = new SQLiteCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@name", name);
                        command.Parameters.AddWithValue("@description", description ?? "");
                        command.Parameters.AddWithValue("@isPrivate", isPrivate ? 1 : 0);
                        command.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.Parameters.AddWithValue("@createdBy", creatorId);

                        int roomId = Convert.ToInt32(command.ExecuteScalar());

                        // Add creator as admin member
                        if (roomId > 0)
                        {
                            AddUserToRoom(connection, creatorId, roomId, true);
                        }

                        return roomId;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating chat room: {ex.Message}");
                return -1;
            }
        }

        // Add user to chat room
        private static bool AddUserToRoom(SQLiteConnection connection, int userId, int roomId, bool isAdmin = false)
        {
            try
            {
                string insertQuery = @"
                    INSERT OR REPLACE INTO UserChatRooms (UserId, ChatRoomId, JoinedAt, IsAdmin) 
                    VALUES (@userId, @roomId, @joinedAt, @isAdmin)";

                using (var command = new SQLiteCommand(insertQuery, connection))
                {
                    command.Parameters.AddWithValue("@userId", userId);
                    command.Parameters.AddWithValue("@roomId", roomId);
                    command.Parameters.AddWithValue("@joinedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    command.Parameters.AddWithValue("@isAdmin", isAdmin ? 1 : 0);

                    return command.ExecuteNonQuery() > 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding user to room: {ex.Message}");
                return false;
            }
        }

        // Add user to chat room (public method)
        public static bool AddUserToRoom(string username, int roomId, bool isAdmin = false)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    int userId = GetUserId(connection, username);
                    if (userId == -1) return false;

                    return AddUserToRoom(connection, userId, roomId, isAdmin);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding user to room: {ex.Message}");
                return false;
            }
        }

        // Remove user from chat room
        public static bool RemoveUserFromRoom(string username, int roomId)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    int userId = GetUserId(connection, username);
                    if (userId == -1) return false;

                    string deleteQuery = "DELETE FROM UserChatRooms WHERE UserId = @userId AND ChatRoomId = @roomId";

                    using (var command = new SQLiteCommand(deleteQuery, connection))
                    {
                        command.Parameters.AddWithValue("@userId", userId);
                        command.Parameters.AddWithValue("@roomId", roomId);

                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error removing user from room: {ex.Message}");
                return false;
            }
        }

        // Update user admin status in room
        public static bool UpdateUserAdminStatus(string username, int roomId, bool isAdmin)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    int userId = GetUserId(connection, username);
                    if (userId == -1) return false;

                    string updateQuery = "UPDATE UserChatRooms SET IsAdmin = @isAdmin WHERE UserId = @userId AND ChatRoomId = @roomId";

                    using (var command = new SQLiteCommand(updateQuery, connection))
                    {
                        command.Parameters.AddWithValue("@isAdmin", isAdmin ? 1 : 0);
                        command.Parameters.AddWithValue("@userId", userId);
                        command.Parameters.AddWithValue("@roomId", roomId);

                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating user admin status: {ex.Message}");
                return false;
            }
        }

        // Get chat room information
        public static ChatRoomInfo GetChatRoom(int roomId)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT cr.Id, cr.Name, cr.Description, cr.IsPrivate, cr.CreatedAt, 
                               creator.Username as CreatedBy
                        FROM ChatRooms cr
                        INNER JOIN Users creator ON cr.CreatedBy = creator.Id
                        WHERE cr.Id = @roomId";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@roomId", roomId);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var room = new ChatRoomInfo
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Name = reader["Name"].ToString(),
                                    Description = reader["Description"]?.ToString(),
                                    IsPrivate = Convert.ToBoolean(reader["IsPrivate"]),
                                    CreatedAt = DateTime.Parse(reader["CreatedAt"].ToString()),
                                    CreatedBy = reader["CreatedBy"].ToString()
                                };

                                reader.Close();

                                // Get members
                                room.Members = GetChatRoomMembers(connection, roomId);
                                room.MemberCount = room.Members.Count;

                                return room;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting chat room: {ex.Message}");
            }

            return null;
        }

        // Get chat room by name
        public static ChatRoomInfo GetChatRoomByName(string roomName)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT cr.Id, cr.Name, cr.Description, cr.IsPrivate, cr.CreatedAt, 
                               creator.Username as CreatedBy
                        FROM ChatRooms cr
                        INNER JOIN Users creator ON cr.CreatedBy = creator.Id
                        WHERE cr.Name = @roomName COLLATE NOCASE";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@roomName", roomName);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var room = new ChatRoomInfo
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Name = reader["Name"].ToString(),
                                    Description = reader["Description"]?.ToString(),
                                    IsPrivate = Convert.ToBoolean(reader["IsPrivate"]),
                                    CreatedAt = DateTime.Parse(reader["CreatedAt"].ToString()),
                                    CreatedBy = reader["CreatedBy"].ToString()
                                };

                                reader.Close();

                                // Get members
                                room.Members = GetChatRoomMembers(connection, room.Id);
                                room.MemberCount = room.Members.Count;

                                return room;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting chat room by name: {ex.Message}");
            }

            return null;
        }

        // Get chat room members
        private static List<ChatRoomMember> GetChatRoomMembers(SQLiteConnection connection, int roomId)
        {
            var members = new List<ChatRoomMember>();

            try
            {
                string selectQuery = @"
                    SELECT u.Username, u.Email, ucr.JoinedAt, ucr.IsAdmin, u.IsOnline, u.LastLogin
                    FROM UserChatRooms ucr
                    INNER JOIN Users u ON ucr.UserId = u.Id
                    WHERE ucr.ChatRoomId = @roomId
                    ORDER BY ucr.IsAdmin DESC, ucr.JoinedAt ASC";

                using (var command = new SQLiteCommand(selectQuery, connection))
                {
                    command.Parameters.AddWithValue("@roomId", roomId);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            members.Add(new ChatRoomMember
                            {
                                Username = reader["Username"].ToString(),
                                Email = reader["Email"].ToString(),
                                JoinedAt = DateTime.Parse(reader["JoinedAt"].ToString()),
                                IsAdmin = Convert.ToBoolean(reader["IsAdmin"]),
                                IsOnline = Convert.ToBoolean(reader["IsOnline"]),
                                LastSeen = reader["LastLogin"] != DBNull.Value ? 
                                          DateTime.Parse(reader["LastLogin"].ToString()) : (DateTime?)null
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting chat room members: {ex.Message}");
            }

            return members;
        }

        // Get available groups for user to join (public groups user is not a member of)
        public static List<ChatRoomInfo> GetAvailableGroups(string username)
        {
            var rooms = new List<ChatRoomInfo>();

            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    int userId = GetUserId(connection, username);
                    if (userId == -1) return rooms;

                    string selectQuery = @"
                        SELECT cr.Id, cr.Name, cr.Description, cr.IsPrivate, cr.CreatedAt, 
                               creator.Username as CreatedBy
                        FROM ChatRooms cr
                        INNER JOIN Users creator ON cr.CreatedBy = creator.Id
                        WHERE cr.IsPrivate = 0 
                          AND cr.Id NOT IN (
                              SELECT ChatRoomId FROM UserChatRooms WHERE UserId = @userId
                          )
                        ORDER BY cr.CreatedAt DESC";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@userId", userId);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var room = new ChatRoomInfo
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Name = reader["Name"].ToString(),
                                    Description = reader["Description"]?.ToString(),
                                    IsPrivate = Convert.ToBoolean(reader["IsPrivate"]),
                                    CreatedAt = DateTime.Parse(reader["CreatedAt"].ToString()),
                                    CreatedBy = reader["CreatedBy"].ToString()
                                };

                                rooms.Add(room);
                            }
                        }
                    }

                    // Get member count for each room
                    foreach (var room in rooms)
                    {
                        room.Members = GetChatRoomMembers(connection, room.Id);
                        room.MemberCount = room.Members.Count;
                        
                        // Get last message info
                        var lastMessage = GetLastGroupMessage(connection, room.Id);
                        if (lastMessage != null)
                        {
                            room.LastMessageAt = lastMessage.SentAt;
                            room.LastMessage = $"{lastMessage.SenderUsername}: {(lastMessage.Content.Length > 50 ? lastMessage.Content.Substring(0, 50) + "..." : lastMessage.Content)}";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting available groups: {ex.Message}");
            }

            return rooms;
        }

        // Get all chat rooms for a user
        public static List<ChatRoomInfo> GetUserChatRooms(string username)
        {
            var rooms = new List<ChatRoomInfo>();

            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    int userId = GetUserId(connection, username);
                    if (userId == -1) return rooms;

                    string selectQuery = @"
                        SELECT cr.Id, cr.Name, cr.Description, cr.IsPrivate, cr.CreatedAt, 
                               creator.Username as CreatedBy, ucr.IsAdmin, ucr.JoinedAt
                        FROM ChatRooms cr
                        INNER JOIN UserChatRooms ucr ON cr.Id = ucr.ChatRoomId
                        INNER JOIN Users creator ON cr.CreatedBy = creator.Id
                        WHERE ucr.UserId = @userId
                        ORDER BY cr.Name";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@userId", userId);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var room = new ChatRoomInfo
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Name = reader["Name"].ToString(),
                                    Description = reader["Description"]?.ToString(),
                                    IsPrivate = Convert.ToBoolean(reader["IsPrivate"]),
                                    CreatedAt = DateTime.Parse(reader["CreatedAt"].ToString()),
                                    CreatedBy = reader["CreatedBy"].ToString(),
                                    IsCurrentUserAdmin = Convert.ToBoolean(reader["IsAdmin"]),
                                    UserJoinedAt = DateTime.Parse(reader["JoinedAt"].ToString())
                                };

                                rooms.Add(room);
                            }
                        }
                    }

                    // Get members and last message for each room
                    foreach (var room in rooms)
                    {
                        room.Members = GetChatRoomMembers(connection, room.Id);
                        room.MemberCount = room.Members.Count;
                        
                        // Get last message info
                        var lastMessage = GetLastGroupMessage(connection, room.Id);
                        if (lastMessage != null)
                        {
                            room.LastMessageAt = lastMessage.SentAt;
                            room.LastMessage = $"{lastMessage.SenderUsername}: {(lastMessage.Content.Length > 50 ? lastMessage.Content.Substring(0, 50) + "..." : lastMessage.Content)}";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting user chat rooms: {ex.Message}");
            }

            return rooms;
        }

        // Get last message in a group
        private static ChatMessage GetLastGroupMessage(SQLiteConnection connection, int roomId)
        {
            try
            {
                string selectQuery = @"
                    SELECT m.Id, m.Content, m.SentAt, m.MessageType,
                           sender.Username as SenderUsername
                    FROM Messages m
                    INNER JOIN Users sender ON m.SenderId = sender.Id
                    WHERE m.ChatRoomId = @roomId
                    ORDER BY m.SentAt DESC
                    LIMIT 1";

                using (var command = new SQLiteCommand(selectQuery, connection))
                {
                    command.Parameters.AddWithValue("@roomId", roomId);

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new ChatMessage
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Content = reader["Content"].ToString(),
                                SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                MessageType = reader["MessageType"].ToString(),
                                SenderUsername = reader["SenderUsername"].ToString()
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting last group message: {ex.Message}");
            }

            return null;
        }

        // Update chat room info
        public static bool UpdateChatRoom(int roomId, string name, string description, bool? isPrivate)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    var updates = new List<string>();
                    var parameters = new List<SQLiteParameter>();

                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        updates.Add("Name = @name");
                        parameters.Add(new SQLiteParameter("@name", name));
                    }

                    if (description != null)
                    {
                        updates.Add("Description = @description");
                        parameters.Add(new SQLiteParameter("@description", description));
                    }

                    if (isPrivate.HasValue)
                    {
                        updates.Add("IsPrivate = @isPrivate");
                        parameters.Add(new SQLiteParameter("@isPrivate", isPrivate.Value ? 1 : 0));
                    }

                    if (updates.Count == 0) return false;

                    string updateQuery = $"UPDATE ChatRooms SET {string.Join(", ", updates)} WHERE Id = @roomId";
                    parameters.Add(new SQLiteParameter("@roomId", roomId));

                    using (var command = new SQLiteCommand(updateQuery, connection))
                    {
                        command.Parameters.AddRange(parameters.ToArray());
                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating chat room: {ex.Message}");
                return false;
            }
        }

        // Check if user is admin of a room
        public static bool IsUserRoomAdmin(string username, int roomId)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    int userId = GetUserId(connection, username);
                    if (userId == -1) return false;

                    string selectQuery = "SELECT IsAdmin FROM UserChatRooms WHERE UserId = @userId AND ChatRoomId = @roomId";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@userId", userId);
                        command.Parameters.AddWithValue("@roomId", roomId);

                        var result = command.ExecuteScalar();
                        return result != null && Convert.ToBoolean(result);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking user admin status: {ex.Message}");
                return false;
            }
        }

        // Check if user is member of a room
        public static bool IsUserRoomMember(string username, int roomId)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    int userId = GetUserId(connection, username);
                    if (userId == -1) return false;

                    string selectQuery = "SELECT COUNT(*) FROM UserChatRooms WHERE UserId = @userId AND ChatRoomId = @roomId";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@userId", userId);
                        command.Parameters.AddWithValue("@roomId", roomId);

                        return Convert.ToInt32(command.ExecuteScalar()) > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking user membership: {ex.Message}");
                return false;
            }
        }

        // Save group message
        public static int SaveGroupMessage(string fromUser, int roomId, string content, string messageType = "group")
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    int senderId = GetUserId(connection, fromUser);
                    if (senderId == -1) return -1;

                    string insertQuery = @"
                        INSERT INTO Messages (ChatRoomId, SenderId, Content, MessageType, SentAt) 
                        VALUES (@chatRoomId, @senderId, @content, @messageType, @sentAt);
                        SELECT last_insert_rowid();";

                    using (var command = new SQLiteCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@chatRoomId", roomId);
                        command.Parameters.AddWithValue("@senderId", senderId);
                        command.Parameters.AddWithValue("@content", content);
                        command.Parameters.AddWithValue("@messageType", messageType);
                        command.Parameters.AddWithValue("@sentAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                        return Convert.ToInt32(command.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving group message: {ex.Message}");
                return -1;
            }
        }

        // Get group chat history
        public static List<ChatMessage> GetGroupChatHistory(int roomId, int limit = 50)
        {
            var messages = new List<ChatMessage>();

            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    string selectQuery = @"
                        SELECT m.Id, m.Content, m.SentAt, m.MessageType, m.IsEdited, m.EditedAt,
                               m.IsPinned, m.PinnedAt, m.PinnedBy,
                               sender.Username as SenderUsername, cr.Name as GroupName
                        FROM Messages m
                        INNER JOIN Users sender ON m.SenderId = sender.Id
                        INNER JOIN ChatRooms cr ON m.ChatRoomId = cr.Id
                        WHERE m.ChatRoomId = @roomId
                        ORDER BY m.SentAt DESC
                        LIMIT @limit";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@roomId", roomId);
                        command.Parameters.AddWithValue("@limit", limit);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var message = new ChatMessage
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Content = reader["Content"].ToString(),
                                    SentAt = DateTime.Parse(reader["SentAt"].ToString()),
                                    MessageType = reader["MessageType"].ToString(),
                                    SenderUsername = reader["SenderUsername"].ToString(),
                                    ReceiverUsername = reader["GroupName"].ToString(), // Use group name as receiver
                                    IsEdited = Convert.ToBoolean(reader["IsEdited"]),
                                    EditedAt = reader["EditedAt"] != DBNull.Value ? DateTime.Parse(reader["EditedAt"].ToString()) : (DateTime?)null,
                                    IsPinned = Convert.ToBoolean(reader["IsPinned"]),
                                    PinnedAt = reader["PinnedAt"] != DBNull.Value ? DateTime.Parse(reader["PinnedAt"].ToString()) : (DateTime?)null,
                                    PinnedBy = reader["PinnedBy"]?.ToString()
                                };

                                // Get reactions for this message
                                message.Reactions = GetReactions(message.Id);
                                
                                messages.Add(message);
                            }
                        }
                    }
                }

                // Reverse to get chronological order (oldest first)
                messages.Reverse();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting group chat history: {ex.Message}");
            }

            return messages;
        }

        // Delete chat room (only by admin/creator)
        public static bool DeleteChatRoom(int roomId, string username)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    // Check if user is admin or creator
                    if (!IsUserRoomAdmin(username, roomId))
                    {
                        return false;
                    }

                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            // Delete all messages in the room
                            string deleteMessagesQuery = "DELETE FROM Messages WHERE ChatRoomId = @roomId";
                            using (var command = new SQLiteCommand(deleteMessagesQuery, connection))
                            {
                                command.Parameters.AddWithValue("@roomId", roomId);
                                command.ExecuteNonQuery();
                            }

                            // Delete all user-room relationships
                            string deleteUsersQuery = "DELETE FROM UserChatRooms WHERE ChatRoomId = @roomId";
                            using (var command = new SQLiteCommand(deleteUsersQuery, connection))
                            {
                                command.Parameters.AddWithValue("@roomId", roomId);
                                command.ExecuteNonQuery();
                            }

                            // Delete the room itself
                            string deleteRoomQuery = "DELETE FROM ChatRooms WHERE Id = @roomId";
                            using (var command = new SQLiteCommand(deleteRoomQuery, connection))
                            {
                                command.Parameters.AddWithValue("@roomId", roomId);
                                int result = command.ExecuteNonQuery();
                                
                                transaction.Commit();
                                return result > 0;
                            }
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting chat room: {ex.Message}");
                return false;
            }
        }

        // Add missing table columns for group admin feature
        private static void AddGroupAdminColumns()
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();

                    // Check if IsAdmin column exists in UserChatRooms table
                    string checkColumnQuery = "PRAGMA table_info(UserChatRooms)";
                    bool isAdminExists = false;
                    bool descriptionExists = false;

                    using (var command = new SQLiteCommand(checkColumnQuery, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string columnName = reader["name"].ToString();
                                if (columnName == "IsAdmin") isAdminExists = true;
                            }
                        }
                    }

                    // Add missing IsAdmin column to UserChatRooms
                    if (!isAdminExists)
                    {
                        using (var command = new SQLiteCommand("ALTER TABLE UserChatRooms ADD COLUMN IsAdmin BOOLEAN DEFAULT 0", connection))
                        {
                            command.ExecuteNonQuery();
                        }
                    }

                    // Check if Description column exists in ChatRooms table
                    string checkRoomColumnQuery = "PRAGMA table_info(ChatRooms)";
                    using (var command = new SQLiteCommand(checkRoomColumnQuery, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string columnName = reader["name"].ToString();
                                if (columnName == "Description") descriptionExists = true;
                            }
                        }
                    }

                    // Add missing Description column to ChatRooms
                    if (!descriptionExists)
                    {
                        using (var command = new SQLiteCommand("ALTER TABLE ChatRooms ADD COLUMN Description TEXT", connection))
                        {
                            command.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding group admin columns: {ex.Message}");
            }
        }
    }

    // ==================== ADDITIONAL DATA CLASSES ====================

    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string Salt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
        public bool IsOnline { get; set; }
    }

    public class UserInfo
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
    }

    public class ChatMessage
    {
        public int Id { get; set; }
        public string Content { get; set; }
        public DateTime SentAt { get; set; }
        public string MessageType { get; set; }
        public string SenderUsername { get; set; }
        public string ReceiverUsername { get; set; }
        public int? ChatRoomId { get; set; }
        public bool IsDelivered { get; set; }
        public bool IsRead { get; set; }
        public bool IsEdited { get; set; }
        public DateTime? EditedAt { get; set; }
        public Dictionary<string, List<string>> Reactions { get; set; } = new Dictionary<string, List<string>>();
        public bool IsPinned { get; set; }
        public DateTime? PinnedAt { get; set; }
        public string PinnedBy { get; set; }
    }

    public class ChatRoomInfo
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsPrivate { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public int MemberCount { get; set; }
        public List<ChatRoomMember> Members { get; set; } = new List<ChatRoomMember>();
        public bool IsCurrentUserAdmin { get; set; }
        public DateTime? UserJoinedAt { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public string LastMessage { get; set; }
    }

    public class ChatRoomMember
    {
        public string Username { get; set; }
        public string Email { get; set; }
        public DateTime JoinedAt { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsOnline { get; set; }
        public DateTime? LastSeen { get; set; }
    }
} 