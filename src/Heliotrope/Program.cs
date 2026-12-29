using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Heliotrope;
using Heliotrope.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(10) });
builder.Services.AddSingleton<Browser>();
builder.Services.AddSingleton<AppState>();
builder.Services.AddSingleton<PlaceLookup>();
builder.Services.AddSingleton<AlertService>();

await builder.Build().RunAsync();
