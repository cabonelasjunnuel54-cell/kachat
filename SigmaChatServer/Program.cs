using System;
using System.Threading;
using Microsoft.Owin.Hosting;

namespace SigmaChatServer
{
    class Program
    {
        private static IDisposable _signalRServer;
        private static readonly string ServerUrl = "http://localhost:8080";
        private static readonly ManualResetEvent ExitEvent = new ManualResetEvent(false);

        static void Main(string[] args)
        {
            Console.WriteLine("=== SigmaChat Dedicated Server ===");
            Console.WriteLine("Starting server components...");

            try
            {
                // Initialize the database
                Console.WriteLine("Initializing database...");
                DatabaseHelper.InitializeDatabase();
                Console.WriteLine("Database initialized successfully.");

                // Start OWIN server (includes both SignalR and REST API)
                Console.WriteLine($"Starting server on {ServerUrl}...");
                _signalRServer = WebApp.Start<Startup>(ServerUrl);
                Console.WriteLine($"Server started successfully on {ServerUrl}");

                Console.WriteLine("\n=== Server Status ===");
                Console.WriteLine($"SignalR Hub: {ServerUrl}/signalr");
                Console.WriteLine($"REST API: {ServerUrl}/api/");
                Console.WriteLine($"Combined server running on: {ServerUrl}");
                Console.WriteLine("\nServer is running. Press Ctrl+C to stop.");

                // Handle graceful shutdown
                Console.CancelKeyPress += (sender, e) =>
                {
                    e.Cancel = true;
                    Console.WriteLine("\nShutdown signal received. Stopping server...");
                    ExitEvent.Set();
                };

                // Keep the server running
                ExitEvent.WaitOne();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to start server: {ex.Message}");
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                return;
            }
            finally
            {
                // Cleanup
                StopServer();
            }
        }

        private static void StopServer()
        {
            try
            {
                Console.WriteLine("Stopping server...");
                _signalRServer?.Dispose();
                
                Console.WriteLine("Server stopped successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during server shutdown: {ex.Message}");
            }
        }
    }
} 