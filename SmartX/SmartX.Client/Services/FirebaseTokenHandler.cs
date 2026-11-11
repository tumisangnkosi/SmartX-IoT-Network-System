
using System.Net.Http.Headers;

namespace SmartX.Client.Services
{
    public class FirebaseTokenHandler : DelegatingHandler
    {
        private readonly FirebaseAuthService _firebaseAuth;

        public FirebaseTokenHandler(FirebaseAuthService firebaseAuth)
        {
            _firebaseAuth = firebaseAuth;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(_firebaseAuth.IdToken))
            {
                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        _firebaseAuth.IdToken);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
