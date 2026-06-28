using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SigmaChat
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            
            try
            {
                // Check if the server is running
                if (!IsServerRunning())
                {
                    var result = System.Windows.Forms.MessageBox.Show(
                        "Unable to connect to SigmaChat server. Please ensure the server is running on localhost:8080.\n\nDo you want to continue anyway?", 
                        "Server Connection Warning", 
                        System.Windows.Forms.MessageBoxButtons.YesNo, 
                        System.Windows.Forms.MessageBoxIcon.Warning);
                    
                    if (result == System.Windows.Forms.DialogResult.No)
                    {
                        return;
                    }
                }
                else
                {
                    Console.WriteLine("Connected to SigmaChat server at localhost:8080");
                }
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show($"Failed to initialize application: {ex.Message}", 
                    "Initialization Error", System.Windows.Forms.MessageBoxButtons.OK, 
                    System.Windows.Forms.MessageBoxIcon.Error);
                return;
            }
            
            Application.Run(new Login());
        }

        private static bool IsServerRunning()
        {
            try
            {
                // Try a simple GET request to the server root first
                var request = System.Net.WebRequest.Create("http://localhost:8080/");
                request.Method = "GET";
                request.Timeout = 3000; // 3 seconds timeout
                
                using (var response = (System.Net.HttpWebResponse)request.GetResponse())
                {
                    return true; // Any response means server is running
                }
            }
            catch (System.Net.WebException webEx)
            {
                // Check if it's a 404 (server running but no endpoint) vs connection refused
                if (webEx.Response is System.Net.HttpWebResponse httpResponse)
                {
                    // Server is running, just returned an error (which is expected for root path)
                    return true;
                }
                
                // Try the SignalR negotiate endpoint as backup
                try
                {
                    var signalRRequest = System.Net.WebRequest.Create("http://localhost:8080/signalr/negotiate");
                    signalRRequest.Method = "GET";
                    signalRRequest.Timeout = 2000;
                    
                    using (var signalRResponse = signalRRequest.GetResponse())
                    {
                        return true;
                    }
                }
                catch
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
