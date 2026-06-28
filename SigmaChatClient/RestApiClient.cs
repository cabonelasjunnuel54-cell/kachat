using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace SigmaChat
{
    public class RestApiClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;
        private string _token;

        public RestApiClient(string baseUrl = "http://localhost:8080")
        {
            _baseUrl = baseUrl;
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(10);
        }

        public void SetToken(string token)
        {
            _token = token;
            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);
        }

        public async Task<AuthResponse> LoginAsync(string username, string password)
        {
            try
            {
                var loginRequest = new
                {
                    Username = username,
                    Password = password
                };

                var json = JsonConvert.SerializeObject(loginRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_baseUrl}/api/auth/login", content);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return JsonConvert.DeserializeObject<AuthResponse>(responseJson);
                }
                else
                {
                    // Try to parse error response
                    try
                    {
                        var errorResponse = JsonConvert.DeserializeObject<AuthResponse>(responseJson);
                        return errorResponse ?? new AuthResponse { Success = false, Message = "Login failed" };
                    }
                    catch
                    {
                        return new AuthResponse { Success = false, Message = $"Server error: {response.StatusCode}" };
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                return new AuthResponse { Success = false, Message = $"Connection error: {ex.Message}" };
            }
            catch (TaskCanceledException)
            {
                return new AuthResponse { Success = false, Message = "Request timeout. Please check if the server is running." };
            }
            catch (Exception ex)
            {
                return new AuthResponse { Success = false, Message = $"Unexpected error: {ex.Message}" };
            }
        }

        public async Task<AuthResponse> RegisterAsync(string username, string email, string password)
        {
            try
            {
                var registerRequest = new
                {
                    Username = username,
                    Email = email,
                    Password = password
                };

                var json = JsonConvert.SerializeObject(registerRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_baseUrl}/api/auth/register", content);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return JsonConvert.DeserializeObject<AuthResponse>(responseJson);
                }
                else
                {
                    try
                    {
                        var errorResponse = JsonConvert.DeserializeObject<AuthResponse>(responseJson);
                        return errorResponse ?? new AuthResponse { Success = false, Message = "Registration failed" };
                    }
                    catch
                    {
                        return new AuthResponse { Success = false, Message = $"Server error: {response.StatusCode}" };
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                return new AuthResponse { Success = false, Message = $"Connection error: {ex.Message}" };
            }
            catch (TaskCanceledException)
            {
                return new AuthResponse { Success = false, Message = "Request timeout. Please check if the server is running." };
            }
            catch (Exception ex)
            {
                return new AuthResponse { Success = false, Message = $"Unexpected error: {ex.Message}" };
            }
        }

        public async Task<UploadResponse> UploadFileAsync(string fileName, byte[] fileContent)
        {
            try
            {
                var content = new ByteArrayContent(fileContent);
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");

                var response = await _httpClient.PostAsync($"{_baseUrl}/api/files/upload?fileName={Uri.EscapeDataString(fileName)}", content);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return JsonConvert.DeserializeObject<UploadResponse>(responseJson);
                }
                else
                {
                    try
                    {
                        var errorResponse = JsonConvert.DeserializeObject<UploadResponse>(responseJson);
                        return errorResponse ?? new UploadResponse { Success = false, Message = "File upload failed" };
                    }
                    catch
                    {
                        return new UploadResponse { Success = false, Message = $"Server error: {response.StatusCode}" };
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                return new UploadResponse { Success = false, Message = $"Connection error: {ex.Message}" };
            }
            catch (TaskCanceledException)
            {
                return new UploadResponse { Success = false, Message = "Request timeout. Please check if the server is running." };
            }
            catch (Exception ex)
            {
                return new UploadResponse { Success = false, Message = $"Unexpected error: {ex.Message}" };
            }
        }

        public async Task<SearchResponse> SearchMessagesAsync(string keyword = null, string user = null, DateTime? startDate = null, DateTime? endDate = null, int limit = 50)
        {
            try
            {
                var searchRequest = new
                {
                    Keyword = keyword,
                    User = user,
                    StartDate = startDate,
                    EndDate = endDate,
                    Limit = limit
                };

                var json = JsonConvert.SerializeObject(searchRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_baseUrl}/api/messages/search", content);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return JsonConvert.DeserializeObject<SearchResponse>(responseJson);
                }
                else
                {
                    try
                    {
                        var errorResponse = JsonConvert.DeserializeObject<SearchResponse>(responseJson);
                        return errorResponse ?? new SearchResponse { Success = false, Message = "Search failed" };
                    }
                    catch
                    {
                        return new SearchResponse { Success = false, Message = $"Server error: {response.StatusCode}" };
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                return new SearchResponse { Success = false, Message = $"Connection error: {ex.Message}" };
            }
            catch (TaskCanceledException)
            {
                return new SearchResponse { Success = false, Message = "Request timeout. Please check if the server is running." };
            }
            catch (Exception ex)
            {
                return new SearchResponse { Success = false, Message = $"Unexpected error: {ex.Message}" };
            }
        }

        private bool _disposed = false;

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _httpClient?.Dispose();
                }
                _disposed = true;
            }
        }
    }

    // API Response Models (matching server-side)
    public class AuthResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string Token { get; set; }
        public UserDto User { get; set; }
    }

    public class UploadResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public UploadData Data { get; set; }
    }

    public class UploadData
    {
        public string fileUrl { get; set; }
    }

    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
        public bool IsOnline { get; set; }
    }

    public class SearchResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public System.Collections.Generic.List<MessageDto> Results { get; set; } = new System.Collections.Generic.List<MessageDto>();
        public int TotalResults { get; set; }
    }

    public class MessageDto
    {
        public int Id { get; set; }
        public string Content { get; set; }
        public string SenderUsername { get; set; }
        public string ReceiverUsername { get; set; }
        public DateTime SentAt { get; set; }
        public string MessageType { get; set; }
        public bool IsEdited { get; set; }
        public DateTime? EditedAt { get; set; }
    }
} 