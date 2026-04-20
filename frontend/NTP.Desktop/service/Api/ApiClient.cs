using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using NTP.Desktop.model;

namespace NTP.Desktop.service.Api
{
    public class ApiClient
    {
        private readonly HttpClient _httpClient;
        private string? _token;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverterWithSnakeCase() }
        };

        public ApiClient(string baseUrl = "http://localhost:8080")
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(baseUrl),
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        public void SetToken(string token)
        {
            _token = token;
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        public void ClearToken()
        {
            _token = null;
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }

        public string? GetToken() => _token;
        public bool IsAuthenticated => !string.IsNullOrEmpty(_token);

        // ── GET ──

        public async Task<T> GetAsync<T>(string endpoint)
        {
            var response = await _httpClient.GetAsync(endpoint);
            return await HandleResponse<T>(response);
        }

        public async Task<T> GetAsync<T>(string endpoint, Dictionary<string, string?> queryParams)
        {
            var query = BuildQueryString(queryParams);
            var url = string.IsNullOrEmpty(query) ? endpoint : $"{endpoint}?{query}";
            return await GetAsync<T>(url);
        }

        // ── POST ──

        public async Task<T> PostAsync<T>(string endpoint, object? body = null)
        {
            var response = await _httpClient.PostAsJsonAsync(endpoint, body, JsonOptions);
            return await HandleResponse<T>(response);
        }

        public async Task PostAsync(string endpoint, object? body = null)
        {
            var response = await _httpClient.PostAsJsonAsync(endpoint, body, JsonOptions);
            await EnsureSuccess(response);
        }

        // ── PUT ──

        public async Task<T> PutAsync<T>(string endpoint, object? body = null)
        {
            var response = await _httpClient.PutAsJsonAsync(endpoint, body, JsonOptions);
            return await HandleResponse<T>(response);
        }

        public async Task PutAsync(string endpoint, object? body = null)
        {
            var response = await _httpClient.PutAsJsonAsync(endpoint, body, JsonOptions);
            await EnsureSuccess(response);
        }

        // ── DELETE ──

        public async Task DeleteAsync(string endpoint)
        {
            var response = await _httpClient.DeleteAsync(endpoint);
            await EnsureSuccess(response);
        }

        public async Task<T> DeleteAsync<T>(string endpoint)
        {
            var response = await _httpClient.DeleteAsync(endpoint);
            return await HandleResponse<T>(response);
        }

        // ── Raw bytes (for PDF download) ──

        public async Task<byte[]> GetBytesAsync(string endpoint)
        {
            var response = await _httpClient.GetAsync(endpoint);
            if (!response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                throw new ApiException(response.StatusCode, TryParseError(json));
            }
            return await response.Content.ReadAsByteArrayAsync();
        }

        // ── Multipart (for PDF upload) ──

        public async Task<T> PostMultipartAsync<T>(string endpoint, MultipartFormDataContent content)
        {
            var response = await _httpClient.PostAsync(endpoint, content);
            return await HandleResponse<T>(response);
        }

        // ── Response handling ──

        private async Task<T> HandleResponse<T>(HttpResponseMessage response)
        {
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                var error = TryParseError(json);
                throw new ApiException(response.StatusCode, error);
            }

            var apiResponse = JsonSerializer.Deserialize<ApiResponse<T>>(json, JsonOptions);

            if (apiResponse == null)
                throw new ApiException(response.StatusCode, "Failed to deserialize response");

            return apiResponse.Data!;
        }

        private async Task EnsureSuccess(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var error = TryParseError(json);
                throw new ApiException(response.StatusCode, error);
            }
        }

        private static string TryParseError(string json)
        {
            try
            {
                var errorResponse = JsonSerializer.Deserialize<ApiResponse<object>>(json, JsonOptions);
                return errorResponse?.Message ?? "Unknown error";
            }
            catch
            {
                return string.IsNullOrWhiteSpace(json) ? "Unknown error" : json;
            }
        }

        private static string BuildQueryString(Dictionary<string, string?> parameters)
        {
            var parts = new List<string>();
            foreach (var (key, value) in parameters)
            {
                if (!string.IsNullOrEmpty(value))
                    parts.Add($"{Uri.EscapeDataString(key)}={Uri.EscapeDataString(value)}");
            }
            return string.Join("&", parts);
        }
    }

    // ── Custom JSON converter for snake_case enums ──

    public class JsonStringEnumConverterWithSnakeCase : JsonConverterFactory
    {
        private readonly JsonStringEnumConverter _inner = new(JsonNamingPolicy.SnakeCaseLower);

        public override bool CanConvert(Type typeToConvert) => _inner.CanConvert(typeToConvert);
        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
            => _inner.CreateConverter(typeToConvert, options);
    }
}
