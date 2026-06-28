using System.Collections.Generic;
using System.IO;

namespace SigmaChatServer
{
    public static class MimeTypes
    {
        private static readonly Dictionary<string, string> MimeTypeMappings = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
        {
            { ".png", "image/png" },
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" },
            { ".gif", "image/gif" },
            { ".pdf", "application/pdf" },
            { ".doc", "application/msword" },
            { ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
            { ".xls", "application/vnd.ms-excel" },
            { ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
            { ".ppt", "application/vnd.ms-powerpoint" },
            { ".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation" },
            { ".txt", "text/plain" },
        };

        public static string GetMimeType(string fileName)
        {
            var extension = Path.GetExtension(fileName);
            if (extension != null && MimeTypeMappings.TryGetValue(extension, out var mimeType))
            {
                return mimeType;
            }
            return "application/octet-stream"; // Default MIME type
        }
    }
} 