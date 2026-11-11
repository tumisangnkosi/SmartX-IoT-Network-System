using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SmartX.Client;
using SmartX.Client.Services;


var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");


var apiBaseUrl = builder.Configuration["ApiBaseUrl"]
    ?? throw new InvalidOperationException("ApiBaseUrl is not configured in appsettings.json");


builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });

builder.Services.AddScoped<SmartXApiClient>(sp =>
{
    var firebaseAuth =
        sp.GetRequiredService<FirebaseAuthService>();

    var handler = new FirebaseTokenHandler(firebaseAuth)
    {
        InnerHandler = new HttpClientHandler()
    };

    var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri(apiBaseUrl)
    };

    return new SmartXApiClient(httpClient);
});


builder.Services.Configure<SmartX.Client.Configuration.FirebaseSettings>(
builder.Configuration.GetSection("Firebase"));

builder.Services.AddScoped<FirebaseAuthService>();



await builder.Build().RunAsync();

