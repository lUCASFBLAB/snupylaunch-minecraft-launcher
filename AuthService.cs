using Microsoft.Identity.Client;
using System.Linq;
using System.Threading.Tasks;

namespace SnupyLaunch
{
    public class AuthService
    {
        private readonly IPublicClientApplication _publicClientApp;
        private readonly string[] _scopes = new[] { "User.Read" };

        public AuthService(string clientId)
        {
            _publicClientApp = PublicClientApplicationBuilder
                .Create(clientId)
                .WithAuthority(AadAuthorityAudience.AzureAdAndPersonalMicrosoftAccount)
                .WithRedirectUri("http://localhost")
                .Build();
        }

        public static string DefaultClientId => "1950a258-227b-4e31-a9cf-717495945fc2";

        public async Task<string?> SignInAsync(Action<string>? deviceCodeMessage = null)
        {
            try
            {
                var accounts = await _publicClientApp.GetAccountsAsync();
                var result = await _publicClientApp
                    .AcquireTokenSilent(_scopes, accounts.FirstOrDefault())
                    .ExecuteAsync();

                return result.Account.Username;
            }
            catch (MsalUiRequiredException)
            {
                var result = await _publicClientApp.AcquireTokenWithDeviceCode(_scopes, callback =>
                {
                    deviceCodeMessage?.Invoke(callback.Message);
                    return Task.CompletedTask;
                }).ExecuteAsync();

                return result.Account.Username;
            }
        }

        public async Task SignOutAsync()
        {
            var accounts = await _publicClientApp.GetAccountsAsync();
            foreach (var account in accounts)
            {
                await _publicClientApp.RemoveAsync(account);
            }
        }
    }
}
