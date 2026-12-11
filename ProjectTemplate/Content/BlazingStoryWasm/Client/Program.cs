#if (Hosted)
using StoryWasmApp._1.Client;
#else
using StoryWasmApp._1;
#endif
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
    // Blazing Story highlights HTML, CSS, JavaScript, Razor, and C# in the code blocks of Markdown pages by itself.
    // To highlight more languages, register them here. For example, registry.Register(PrismizorLanguages.Yaml, "yml");
});

await builder.Build().RunAsync();
