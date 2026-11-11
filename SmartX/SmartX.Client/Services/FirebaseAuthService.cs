
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using SmartX.Client.Configuration;

namespace SmartX.Client.Services
{
    public class FirebaseAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly FirebaseSettings _settings;

        public string? IdToken { get; private set; }
        public string? UserEmail { get; private set; }
        public bool IsLoggedIn => !string.IsNullOrEmpty(IdToken);

        public FirebaseAuthService(IOptions<FirebaseSettings> options)
        {
            _settings = options.Value;
            _httpClient = new HttpClient();
        }

        public async Task<bool> LoginAsync(string email, string password)
        {
            var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={_settings.ApiKey}";

            var request = new
            {
                email,
                password,
                returnSecureToken = true
            };

            try
            {
                var response = await _httpClient.PostAsJsonAsync(url, request);

                if (!response.IsSuccessStatusCode)
                {
                    Logout();
                    return false;
                }

                var result = await response.Content.ReadFromJsonAsync<FirebaseLoginResponse>();

                if (string.IsNullOrWhiteSpace(result?.IdToken))
                {
                    Logout();
                    return false;
                }

                IdToken = result.IdToken;
                UserEmail = result.Email;

                return true;
            }
            catch (HttpRequestException)
            {
                Logout();
                return false;
            }
            catch (System.Text.Json.JsonException)
            {
                Logout();
                return false;
            }
        }

        public void Logout()
        {
            IdToken = null;
            UserEmail = null;
        }

        private class FirebaseLoginResponse
        {
            public string? IdToken { get; set; }
            public string? Email { get; set; }
        }
    }
}
