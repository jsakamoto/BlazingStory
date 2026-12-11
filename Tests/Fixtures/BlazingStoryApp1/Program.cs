using BlazingStoryApp1;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Toolbelt.Blazor.Extensions.DependencyInjection;
using Toolbelt.Blazor.Prismizor;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddPrismizorLanguageRegistry(registry =>
{
    // Blazing Story highlights HTML, CSS, JavaScript, Razor, and C# by itself. Register the other languages of the Markdown pages here.
    registry.Register(PrismizorLanguages.Json);
    registry.Register(PrismizorLanguages.Typescript, "ts");
    registry.Register(PrismizorLanguages.Bash, "shell");
});

await builder.Build().RunAsync();
