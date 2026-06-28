using System;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;
using Microsoft.Owin;
using Owin;

[assembly: OwinStartup(typeof(SigmaChatServer.Startup))]

namespace SigmaChatServer
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            // Configure CORS for cross-origin requests
            app.UseCors(Microsoft.Owin.Cors.CorsOptions.AllowAll);
            
            // Configure SignalR
            var hubConfiguration = new HubConfiguration()
            {
                EnableDetailedErrors = true,
                EnableJSONP = true
            };
            
            app.MapSignalR(hubConfiguration);
            
            // Configure REST API middleware
            app.Use<RestApiMiddleware>();
            
            Console.WriteLine("SignalR Hub and REST API configured and started");
        }
    }

    public class RestApiMiddleware : OwinMiddleware
    {
        private readonly SimpleRestApi _restApi;

        public RestApiMiddleware(OwinMiddleware next) : base(next)
        {
            _restApi = new SimpleRestApi();
        }

        public override async Task Invoke(IOwinContext context)
        {
            string path = context.Request.Path.Value.ToLower();
            
            // Handle API and File Upload requests
            if (path.StartsWith("/api/") || path.StartsWith("/uploads/"))
            {
                await _restApi.HandleOwinRequest(context);
                return;
            }
            
            // Pass through to next middleware (SignalR)
            await Next.Invoke(context);
        }
    }
} 