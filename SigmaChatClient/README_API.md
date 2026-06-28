# SigmaChat REST API Documentation

## Overview

The SigmaChat REST API provides HTTP endpoints for mobile and web clients to interact with the chat system. The API uses a custom HttpListener-based implementation that runs alongside the SignalR hub on `http://localhost:8080/api/`

**Note:** This implementation uses a simplified REST API approach with HttpListener instead of ASP.NET Web API to avoid complex package dependencies.

## Authentication

All API endpoints (except login and register) require JWT authentication. Include the token in the Authorization header:

```
Authorization: Bearer <your-jwt-token>
```

## Base URL

```
http://localhost:8080/api/
```

## Endpoints

### Authentication

#### POST /api/auth/login
Login with username/email and password.

**Request:**
```json
{
    "username": "your_username",
    "password": "your_password"
}
```

**Response:**
```json
{
    "success": true,
    "message": "Login successful",
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "user": {
        "id": 1,
        "username": "your_username",
        "email": "your@email.com",
        "createdAt": "2024-01-01T10:00:00Z",
        "lastLogin": "2024-01-01T10:00:00Z",
        "isOnline": true
    }
}
```

#### POST /api/auth/register
Register a new user account.

**Request:**
```json
{
    "username": "new_user",
    "email": "new@email.com",
    "password": "secure_password"
}
```

**Response:**
```json
{
    "success": true,
    "message": "Registration successful",
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "user": { ... }
}
```

#### POST /api/auth/logout
Logout the current user (sets offline status).

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
    "success": true,
    "message": "Logout successful"
}
```

#### POST /api/auth/validate
Validate if the current JWT token is still valid.

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
    "success": true,
    "message": "Token is valid",
    "user": { ... }
}
```

### Messages

#### POST /api/messages/send
Send a message to another user or group.

**Headers:** `Authorization: Bearer <token>`

**Request:**
```json
{
    "toUser": "recipient_username",
    "content": "Hello there!",
    "messageType": "private"
}
```

**Response:**
```json
{
    "success": true,
    "message": "Message sent successfully",
    "data": {
        "messageId": 637891234567890123,
        "sentAt": "2024-01-01T10:00:00Z",
        "from": "your_username",
        "to": "recipient_username",
        "content": "Hello there!",
        "messageType": "private"
    }
}
```

#### GET /api/messages/history/{username}
Get chat history with a specific user.

**Headers:** `Authorization: Bearer <token>`

**Query Parameters:**
- `page` (optional): Page number (default: 1)
- `pageSize` (optional): Messages per page (default: 50)

**Example:** `GET /api/messages/history/john_doe?page=1&pageSize=20`

**Response:**
```json
{
    "success": true,
    "message": "Chat history retrieved successfully",
    "data": {
        "messages": [
            {
                "content": "Hello!",
                "senderUsername": "your_username",
                "receiverUsername": "john_doe",
                "sentAt": "2024-01-01T10:00:00Z",
                "messageType": "private",
                "isEdited": false
            }
        ],
        "totalCount": 25,
        "page": 1,
        "pageSize": 20,
        "hasMore": true
    }
}
```

#### GET /api/messages/conversations
Get list of active conversations.

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
    "success": true,
    "message": "Conversations retrieved successfully",
    "data": [
        {
            "username": "john_doe",
            "isOnline": true,
            "lastSeen": "2024-01-01T10:00:00Z"
        }
    ]
}
```

#### POST /api/messages/typing
Send typing indicator to another user.

**Headers:** `Authorization: Bearer <token>`

**Request:**
```json
{
    "toUser": "recipient_username",
    "isTyping": true
}
```

### Users

#### GET /api/users/online
Get list of currently online users.

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
    "success": true,
    "message": "Online users retrieved successfully",
    "data": {
        "onlineUsers": [
            {
                "id": 1,
                "username": "user1",
                "email": "user1@email.com",
                "createdAt": "2024-01-01T10:00:00Z",
                "lastLogin": "2024-01-01T10:00:00Z",
                "isOnline": true
            }
        ],
        "count": 1
    }
}
```

#### GET /api/users/profile
Get current user's profile.

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
    "success": true,
    "message": "Profile retrieved successfully",
    "data": {
        "id": 1,
        "username": "your_username",
        "email": "your@email.com",
        "createdAt": "2024-01-01T10:00:00Z",
        "lastLogin": "2024-01-01T10:00:00Z",
        "isOnline": true
    }
}
```

#### GET /api/users/{username}
Get another user's profile.

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
    "success": true,
    "message": "User profile retrieved successfully",
    "data": {
        "id": 2,
        "username": "other_user",
        "email": "other@email.com",
        "createdAt": "2024-01-01T10:00:00Z",
        "lastLogin": "2024-01-01T10:00:00Z",
        "isOnline": false
    }
}
```

#### POST /api/users/status
Update online/offline status.

**Headers:** `Authorization: Bearer <token>`

**Request:**
```json
{
    "isOnline": true
}
```

#### GET /api/users/search/{query}
Search for users by username.

**Headers:** `Authorization: Bearer <token>`

**Example:** `GET /api/users/search/john`

## Integration with SignalR

The REST API works alongside SignalR for real-time communication:

1. **Mobile clients** can use REST API for standard operations (login, send messages, get history)
2. **SignalR** handles real-time features (receiving messages, typing indicators, online status)
3. Messages sent via REST API are automatically broadcast to SignalR clients (desktop app)

## Example Mobile Client Flow

1. **Login:** `POST /api/auth/login` to get JWT token
2. **Connect to SignalR:** Use the token for SignalR authentication
3. **Get online users:** `GET /api/users/online`
4. **Load chat history:** `GET /api/messages/history/{username}`
5. **Send messages:** `POST /api/messages/send`
6. **Receive real-time messages:** Listen to SignalR events

## Error Responses

All endpoints return error responses in this format:

```json
{
    "success": false,
    "message": "Error description"
}
```

Common HTTP status codes:
- `200`: Success
- `400`: Bad Request (validation errors)
- `401`: Unauthorized (invalid/missing token)
- `404`: Not Found
- `500`: Internal Server Error

## CORS Support

The API includes CORS support for cross-origin requests from web and mobile applications.

## Security Notes

1. **JWT Token Security:** Tokens expire after 7 days by default
2. **HTTPS:** Use HTTPS in production
3. **Secret Key:** Change the JWT secret key in `JwtHelper.cs` for production
4. **Rate Limiting:** Consider implementing rate limiting for production use 