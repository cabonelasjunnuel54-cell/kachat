using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Owin;

namespace SigmaChatServer
{
    public static class FileUploader
    {
        private static readonly string UploadsDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads");

        static FileUploader()
        {
            if (!Directory.Exists(UploadsDirectory))
            {
                Directory.CreateDirectory(UploadsDirectory);
            }
        }

        public static async Task<(string fileUrl, string filePath)> SaveFileAsync(IOwinRequest request)
        {
            var fileName = request.Query["fileName"];
            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentException("fileName query parameter is required.");
            }

            var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(fileName)}";
            var filePath = Path.Combine(UploadsDirectory, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await request.Body.CopyToAsync(fileStream);
            }

            var fileUrl = $"/uploads/{uniqueFileName}";
            return (fileUrl, filePath);
        }

        public static async Task ServeFileAsync(IOwinContext context, string fileName)
        {
            var filePath = Path.Combine(UploadsDirectory, fileName);
            if (!File.Exists(filePath))
            {
                context.Response.StatusCode = 404;
                await context.Response.WriteAsync("File not found.");
                return;
            }

            var mimeType = MimeTypes.GetMimeType(fileName);
            context.Response.ContentType = mimeType;
            context.Response.ContentLength = new FileInfo(filePath).Length;
            await context.Response.WriteAsync(File.ReadAllBytes(filePath));
        }
    }
} 