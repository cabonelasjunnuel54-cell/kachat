# SigmaChat - Dedicated Server Architecture

## Overview

SigmaChat has been converted from a hybrid client-server approach to a dedicated server architecture. This provides better separation of concerns, scalability, and deployment flexibility.

## Architecture Components

### 1. SigmaChatServer (Console Application)
- **Dedicated server** that runs independently
- Hosts **SignalR Hub** for real-time messaging
- Hosts **REST API** for authentication and messaging
- Manages **SQLite database** for user data and messages
- Runs on `http://localhost:8080`

### 2. SigmaChat (Windows Forms Client)
- **Pure client application** with Windows Forms UI
- Connects to the dedicated server via SignalR and REST API
- No longer hosts any server components
- Can run multiple instances that all connect to the same server

## Getting Started

### Step 1: Start the Server
1. Open the solution in Visual Studio
2. Set `SigmaChatServer` as the startup project (right-click → Set as Startup Project)
3. Build and run the server
4. You should see output like:
   ```
   === SigmaChat Dedicated Server ===
   Starting server components...
   Initializing database...
   Database initialized successfully.
   Starting SignalR server on http://localhost:8080...
   SignalR server started successfully on http://localhost:8080
   Starting REST API...
   REST API started successfully.
   
   === Server Status ===
   SignalR Hub: http://localhost:8080/signalr
   REST API: http://localhost:8080/api/
   
   Server is running. Press Ctrl+C to stop.
   ```

### Step 2: Start the Client(s)
1. Set `SigmaChat` as the startup project
2. Build and run the client
3. The client will check if the server is running and connect automatically
4. You can run multiple client instances that will all connect to the same server

## Benefits of the New Architecture

### ✅ Better Separation of Concerns
- Server only handles backend logic
- Client only handles UI and user interaction
- Clear boundaries between server and client responsibilities

### ✅ Improved Scalability
- Single server can handle multiple clients
- Server runs independently and can be deployed separately
- Database is managed centrally by the server

### ✅ Better Development Experience
- Easier debugging (server logs are centralized)
- Can develop and test server independently
- Client can be restarted without affecting other users

### ✅ Production Ready
- Server can run as a Windows Service
- Better error handling and logging
- Proper CORS support for web clients

### ✅ Multi-Client Support
- Multiple desktop clients can connect simultaneously
- Foundation for future web/mobile clients
- Shared state managed by server

## API Endpoints

The server exposes these REST API endpoints:

### Authentication
- `POST /api/auth/login` - User login
- `POST /api/auth/register` - User registration
- `POST /api/auth/logout` - User logout
- `POST /api/auth/validate` - Token validation

### Messaging
- `POST /api/messages/send` - Send message
- `GET /api/messages/history/{username}` - Get chat history
- `GET /api/messages/conversations` - Get conversations list

### Users
- `GET /api/users/online` - Get online users
- `GET /api/users/profile` - Get user profile

### SignalR Hub
- **Hub URL**: `/signalr`
- **Methods**: JoinChat, SendPrivateMessage, SendGroupMessage, etc.

## Configuration

### Server Configuration
- **Port**: 8080 (configurable in `SimpleRestApi.cs`)
- **Database**: SQLite file created in server directory
- **JWT Secret**: Configurable in `JwtHelper.cs`

### Client Configuration
- **Server URL**: `http://localhost:8080` (hardcoded in `SignalRClient.cs`)
- Can be made configurable via app.config

## Deployment

### Development
1. Run server first, then clients
2. Both can be debugged simultaneously in Visual Studio

### Production
1. Build server in Release mode
2. Deploy server to target machine
3. Optionally install as Windows Service
4. Distribute client executable to users

## Migration from Hybrid Architecture

The conversion involved:

1. **Created `SigmaChatServer` project** with all server components
2. **Removed server components** from client project:
   - SignalRServer.cs
   - Startup.cs  
   - SimpleRestApi.cs
   - DatabaseHelper.cs
   - JwtHelper.cs
   - ApiModels.cs
   - ChatHub.cs

3. **Updated client** to connect to external server
4. **Updated solution** to include both projects

## Troubleshooting

### Server Won't Start
- Check if port 8080 is already in use
- Run as Administrator if needed
- Check firewall settings

### Client Can't Connect
- Ensure server is running first
- Check server URL in client configuration
- Verify no firewall blocking connections

### Database Issues
- SQLite database is created automatically
- Database file location: Server executable directory
- Delete `sigmachat.db` to reset database

## Future Enhancements

- **Configuration files** for server/client settings
- **Windows Service** deployment for server
- **Web client** using same REST API
- **Mobile app** support
- **Load balancing** for multiple server instances
- **SSL/HTTPS** support
- **Database migrations** for schema updates

This architecture provides a solid foundation for scaling SigmaChat to support many users and different client types. 