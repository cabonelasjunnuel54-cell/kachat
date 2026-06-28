# SigmaChat Feature Implementation Documentation

This document provides detailed information about how each feature in SigmaChat was implemented, including the location of relevant code and implementation details.

## 1. User Authentication (Signup, Login, Logout)

### Implementation Location:
- **Server**: `SigmaChatServer/SimpleRestApi.cs` (Authentication endpoints), `SigmaChatServer/DatabaseHelper.cs` (User management), `SigmaChatServer/JwtHelper.cs` (JWT token handling)
- **Client**: `SigmaChatClient/Login.cs`, `SigmaChatClient/SignUp.cs`, `SigmaChatClient/RestApiClient.cs`
- **Models**: `SigmaChatServer/ApiModels.cs` (LoginRequest, RegisterRequest, AuthResponse)

### How it works:
- **Registration**: Users register with username, email, and password. Passwords are hashed with salt using `DatabaseHelper.HashPassword()` before storage in SQLite database.
- **Login**: Authentication via REST API (`/api/auth/login`) validates credentials against hashed passwords and returns JWT token.
- **JWT Tokens**: `JwtHelper.cs` generates and validates JWT tokens with claims for username and user ID. Tokens expire after 7 days by default.
- **Logout**: Updates user online status to offline via `/api/auth/logout` endpoint.
- **Security**: Passwords are salted and hashed, JWT tokens are validated for API access.

## 2. Real-time Messaging using SignalR with Asynchronous Message Handling

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (SignalR Hub), `SigmaChatServer/Program.cs` (SignalR configuration)
- **Client**: `SigmaChatClient/SignalRClient.cs` (SignalR client wrapper), `SigmaChatClient/Dashboard.cs` (message handling)
- **Database**: `SigmaChatServer/DatabaseHelper.cs` (message persistence)

### How it works:
- **SignalR Hub**: `ChatHub.cs` manages real-time connections and message routing between users.
- **Asynchronous Operations**: All SignalR methods use `async/await` pattern for non-blocking operations.
- **Message Flow**: Messages are sent via `SendPrivateMessage()`, stored in database, and broadcast to recipients through SignalR.
- **Connection Management**: Users join chat system with `JoinChat()`, maintaining connection mapping in `ConnectedUsers` dictionary.
- **Message Persistence**: Messages are stored in SQLite database via `DatabaseHelper.SaveMessage()` for offline retrieval.

## 3. Online and Offline User Status in Chat List

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (status tracking), `SigmaChatServer/DatabaseHelper.cs` (status persistence)
- **Client**: `SigmaChatClient/Dashboard.cs` (status display), `SigmaChatClient/UserComponent.cs` (status indicators)
- **Resources**: `SigmaChatClient/Resources/online.png`, `SigmaChatClient/Resources/offline.png`

### How it works:
- **Status Tracking**: `OnConnected()` and `OnDisconnected()` events in ChatHub update user online status.
- **Database Updates**: `UpdateUserOnlineStatus()` persists status changes to database.
- **Real-time Updates**: `UserStatusChanged` events broadcast status changes to all connected clients.
- **Visual Indicators**: `UserComponent.cs` displays green/gray status icons based on `IsOnline` property.
- **Status Display**: Chat headers show "Active now" or "Last seen" based on user status.

## 4. Message Delivery and Read Status (One Tick for Sent, Two for Read)

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (`MarkMessageAsDelivered`, `MarkMessageAsRead`), `SigmaChatServer/DatabaseHelper.cs` (status updates)
- **Client**: `SigmaChatClient/MessageBubble.cs` (status indicators), `SigmaChatClient/Dashboard.cs` (status handling)
- **Resources**: `SigmaChatClient/Resources/sent.png`, `SigmaChatClient/Resources/double-check.png`

### How it works:
- **Delivery Status**: Messages marked as delivered when recipient is online via `MarkMessageAsDelivered()`.
- **Read Status**: Messages marked as read when user views the chat via `MarkMessageAsRead()`.
- **Visual Indicators**: `MessageBubble.GetStatusIndicator()` returns "•" (sent), "✓" (delivered), "✓✓" (read).
- **Database Fields**: `IsDelivered` and `IsRead` boolean fields track message status.
- **Real-time Updates**: Status changes broadcast via `MessageStatusUpdated` SignalR events.

## 5. In-app Notifications for New Messages using Balloon Tips or Custom Forms

### Implementation Location:
- **Client**: `SigmaChatClient/Notification.cs`, `SigmaChatClient/Notification.Designer.cs`, `SigmaChatClient/Dashboard.cs` (notification triggering)

### How it works:
- **Custom Notification Form**: `Notification.cs` creates sliding notification windows positioned at bottom-right of screen.
- **Animation**: Notifications slide in with ease-out animation and auto-close after 4 seconds.
- **Click Interaction**: Clicking notification opens the relevant chat conversation.
- **Hover Behavior**: Auto-close pauses when user hovers over notification.
- **Triggering**: `ShowNotification()` called when receiving messages from non-active chats.
- **Content**: Shows sender name, message preview (truncated), and message type indicators.

## 6. Create and Manage Chat Rooms that Users Can Join or Leave

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (room management methods), `SigmaChatServer/DatabaseHelper.cs` (room persistence)
- **Client**: `SigmaChatClient/GroupManagementForm.cs`, `SigmaChatClient/Dashboard.cs` (room UI)
- **Database**: `ChatRooms`, `UserChatRooms` tables in SQLite

### How it works:
- **Room Creation**: `CreateGroup()` method creates new chat rooms with name, description, and privacy settings.
- **Joining/Leaving**: `JoinGroupById()` and `LeaveGroup()` methods manage membership.
- **Database Schema**: `ChatRooms` table stores room info, `UserChatRooms` tracks user membership.
- **SignalR Groups**: Users automatically joined to SignalR groups for real-time messaging.
- **Permissions**: Room creators have admin privileges for management operations.

## 7. Private (One-on-One) and Group Messaging

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (`SendPrivateMessage`, `SendGroupMessage`)
- **Client**: `SigmaChatClient/Dashboard.cs` (message sending logic), `SigmaChatClient/SignalRClient.cs` (messaging methods)
- **Database**: `Messages` table with `MessageType` field distinguishing private/group messages

### How it works:
- **Private Messages**: `SendPrivateMessage()` routes messages between two users directly.
- **Group Messages**: `SendGroupMessage()` broadcasts to all group members via SignalR groups.
- **Message Types**: Database `MessageType` field differentiates "private" vs "group" messages.
- **Routing**: Private messages sent to specific connection IDs, group messages to SignalR group channels.
- **UI Distinction**: Different UI flows in Dashboard for selecting contacts vs groups.

## 8. Create, Join, and Manage Group Chats with Member Management

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (group admin methods), `SigmaChatServer/DatabaseHelper.cs` (admin operations)
- **Client**: `SigmaChatClient/GroupManagementForm.cs` (management UI), `SigmaChatClient/SignalRClient.cs` (admin operations)
- **Database**: `UserChatRooms` table with `IsAdmin` field

### How it works:
- **Group Creation**: `GroupManagementForm.cs` provides UI for creating groups with initial members.
- **Admin Operations**: `AddGroupMember()`, `RemoveGroupMember()`, `PromoteGroupMember()`, `DemoteGroupMember()`.
- **Permission Checks**: `IsUserRoomAdmin()` verifies admin privileges before operations.
- **Member Management**: UI lists all members with admin status and online indicators.
- **Group Settings**: Admins can update group name, description, and privacy settings.

## 9. File Sharing (Images, PDFs, Documents) within the Chat

### Implementation Location:
- **Server**: `SigmaChatServer/FileUploader.cs`, `SigmaChatServer/MimeTypes.cs`, `SigmaChatServer/SimpleRestApi.cs` (upload endpoint)
- **Client**: `SigmaChatClient/Dashboard.cs` (file handling), `SigmaChatClient/RestApiClient.cs` (upload client)
- **Storage**: Local file system in `Uploads` directory

### How it works:
- **File Upload**: REST API endpoint `/api/files/upload` handles file uploads via `FileUploader.cs`.
- **File Storage**: Files stored locally with GUID prefixes to prevent name collisions.
- **MIME Type Detection**: `MimeTypes.cs` determines content types for proper serving.
- **File Messages**: Files sent as special message type with format "file:filename|url".
- **Supported Types**: Images (jpg, png, gif), PDFs, Office documents (doc, xls, ppt), text files.
- **Image Display**: Images shown inline with download fallback, other files as clickable attachments.

## 10. Message Reactions using Emojis or Icons

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (`AddReaction`, `RemoveReaction`), `SigmaChatServer/DatabaseHelper.cs` (reaction persistence)
- **Client**: `SigmaChatClient/MessageBubble.cs` (reaction UI), `SigmaChatClient/Dashboard.cs` (reaction handling)
- **Database**: `Reactions` table with MessageId, Username, Emoji fields

### How it works:
- **Reaction System**: Context menu on messages allows adding predefined emoji reactions (👍, ❤️, 😂, 😮, 😢).
- **Database Storage**: `Reactions` table tracks which users reacted with which emojis to each message.
- **Real-time Updates**: `ReactionAdded`/`ReactionRemoved` events broadcast changes to all participants.
- **Visual Display**: Reactions shown below messages with emoji and count (e.g., "👍 3").
- **Toggle Behavior**: Users can add/remove their own reactions by clicking same emoji again.

## 11. Typing Indicators when a User is Composing a Message

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (`UserTyping` method)
- **Client**: `SigmaChatClient/Dashboard.cs` (typing detection), `SigmaChatClient/SignalRClient.cs` (typing signals)

### How it works:
- **Typing Detection**: `textBoxMessage_TextChanged` event triggers typing indicator when user starts typing.
- **Auto-Reset Timer**: `typingResetTimer` stops typing indicator after pause in typing or when message sent.
- **SignalR Communication**: `UserTyping()` method sends real-time typing status between users.
- **Visual Feedback**: Chat status shows "typing..." and contact previews update to show typing status.
- **State Management**: `isCurrentlyTyping` flag prevents spam and ensures proper start/stop events.

## 12. Users to Edit or Delete Their Messages

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (`EditMessage`, `DeleteMessage`), `SigmaChatServer/DatabaseHelper.cs` (message modifications)
- **Client**: `SigmaChatClient/MessageBubble.cs` (context menu), `SigmaChatClient/MessageEditDialog.cs`, `SigmaChatClient/Dashboard.cs` (edit handling)

### How it works:
- **Context Menu**: Right-click on own messages shows Edit/Delete options in `MessageBubble.cs`.
- **Edit Dialog**: `MessageEditDialog.cs` provides simple text editing interface.
- **Permission Checks**: Server verifies user owns the message before allowing modifications.
- **Database Updates**: `EditMessage()` updates content and sets `IsEdited` flag, `DeleteMessage()` marks as deleted.
- **Real-time Sync**: `MessageEdited`/`MessageDeleted` events update message across all clients.
- **Visual Indicators**: Edited messages show "• edited" timestamp, deleted messages show "Deleted message".

## 13. Searchable Chat History by Keyword, User, or Date

### Implementation Location:
- **Server**: `SigmaChatServer/DatabaseHelper.cs` (search methods), `SigmaChatServer/SimpleRestApi.cs` (search endpoint)
- **Client**: `SigmaChatClient/SearchForm.cs`, `SigmaChatClient/SearchResultsForm.cs`, `SigmaChatClient/Dashboard.cs` (search UI)

### How it works:
- **Search Interface**: `SearchForm.cs` provides filters for keyword, user, and date range.
- **Database Queries**: `SearchMessages()` method uses SQL LIKE queries with multiple criteria.
- **REST API**: `/api/messages/search` endpoint processes search requests.
- **Results Display**: `SearchResultsForm.cs` shows paginated results with message details.
- **Search Types**: Supports keyword search, user filtering, and date range queries.
- **Keyboard Shortcut**: Ctrl+F opens advanced search from main interface.

## 14. Pinned Messages to Highlight Important Content in Conversations

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (`PinMessage`, `UnpinMessage`), `SigmaChatServer/DatabaseHelper.cs` (pin persistence)
- **Client**: `SigmaChatClient/MessageBubble.cs` (pin UI), `SigmaChatClient/PinnedMessagesForm.cs`, `SigmaChatClient/Dashboard.cs` (pin handling)
- **Database**: Messages table with `IsPinned`, `PinnedAt`, `PinnedBy` fields

### How it works:
- **Pin/Unpin**: Context menu on messages allows pinning important content.
- **Database Fields**: `IsPinned` boolean with `PinnedAt` timestamp and `PinnedBy` username tracking.
- **Visual Indicators**: Pinned messages show 📌 icon and special styling (gold border).
- **Pinned Messages View**: `PinnedMessagesForm.cs` shows all pinned messages for a conversation.
- **Permissions**: All conversation participants can pin messages, not just admins.
- **Real-time Updates**: Pin status synchronized across all clients via SignalR events.

## 15. Customizable Chat Themes and Dark/Light Mode Toggling

### Implementation Location:
- **Client**: `SigmaChatClient/Dashboard.cs` (`ApplyTheme()`, `ApplyDarkTheme()`, `ApplyLightTheme()` methods)
- **UI**: Theme toggle button in user info panel

### How it works:
- **Theme Toggle**: Button in top-right (🌙/☀️) switches between light and dark modes.
- **Color Schemes**: 
  - Light: Warm palette (#FFF2E0, #C0C9EE, #A2AADB)
  - Dark: Cool palette (#333446, #7F8CAA, #B8CFCE)
- **Component Updates**: `UpdateUserComponentsTheme()`, `UpdateGroupComponentsTheme()`, `UpdateMessageBubblesTheme()` apply theme to all UI elements.
- **Message Bubbles**: `MessageBubble.IsDarkMode` property controls individual bubble theming.
- **Persistent State**: Theme preference maintained during session (not persisted between sessions).

## 16. Group Admin Features (Remove Users, Change Group Info)

### Implementation Location:
- **Server**: `SigmaChatServer/ChatHub.cs` (admin methods), `SigmaChatServer/DatabaseHelper.cs` (admin operations)
- **Client**: `SigmaChatClient/GroupManagementForm.cs` (admin UI), `SigmaChatClient/Dashboard.cs` (admin actions)

### How it works:
- **Admin Privileges**: Group creators automatically get admin status, can promote other members.
- **Member Management**: Admins can add, remove, promote, and demote group members.
- **Group Settings**: Admins can change group name, description, and privacy settings.
- **Permission System**: `IsUserRoomAdmin()` checks prevent unauthorized actions.
- **Group Deletion**: Only group creators can delete entire groups via `DeleteGroup()`.
- **Admin UI**: `GroupManagementForm.cs` provides comprehensive member and settings management.

## 17. End-to-End Encryption for Message Security

### Implementation Status:
❌ **Not Implemented** - While the application uses JWT tokens for authentication and HTTPS for transport security, end-to-end encryption for message content is not currently implemented.

### Potential Implementation:
Would require:
- Client-side key generation and exchange
- Message encryption/decryption before sending/after receiving
- Secure key storage and management
- Key rotation and recovery mechanisms

## 18. Message Backup and Export Options (Save Chat History to File)

### Implementation Location:
- **Client**: `SigmaChatClient/Dashboard.cs` (`ExportChatToFile()` method, export UI in context menu)

### How it works:
- **Export Formats**: Supports Text (.txt), HTML (.html), and JSON (.json) formats.
- **Export Process**: `ExportChatToFile()` extracts messages from UI and formats for export.
- **File Dialog**: Standard save dialog allows user to choose location and format.
- **Content Structure**:
  - Text: Simple timestamp + sender + message format
  - HTML: Styled webpage with CSS formatting
  - JSON: Structured data with metadata
- **Metadata**: Exports include chat title, export date, and message count.
- **Access**: Available via chat menu (📤 Export Chat) for both private and group chats.

---

## Architecture Overview

### Server Architecture:
- **SignalR Hub**: Real-time communication hub for instant messaging
- **REST API**: Authentication and file upload endpoints
- **SQLite Database**: Message and user data persistence
- **OWIN Hosting**: Self-hosted server using OWIN middleware

### Client Architecture:
- **Windows Forms**: Desktop application with custom controls
- **SignalR Client**: Real-time communication with server
- **REST Client**: HTTP communication for authentication and file uploads
- **SQLite**: Not used on client side - all data comes from server

### Key Technologies:
- **SignalR 2.4.3**: Real-time web communication
- **Entity Framework 6.5.1**: Database ORM (server-side)
- **JWT Tokens**: Stateless authentication
- **OWIN 4.2.2**: Web server hosting
- **SQLite 1.0.119**: Lightweight database

This implementation provides a comprehensive chat application with most modern messaging features, suitable for both personal and business communication needs.
