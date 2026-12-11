using BlazingStory.ToolKit.Internals.Utils;
using Microsoft.Extensions.DependencyInjection;
using Toolbelt.Blazor.Extensions.DependencyInjection;
using Toolbelt.Blazor.Prismizor;

namespace BlazingStory.Test.ToolKit.Utils;

public class CompositeLanguageRegistryTest
{
    private static IServiceProvider CreateServices(Action<PrismizorLanguageRegistryBuilder>? configure)
    {
        var services = new ServiceCollection();
        if (configure is not null) services.AddPrismizorLanguageRegistry(configure);
        return services.BuildServiceProvider();
    }

    [Test]
    public void TryGet_FromAppRegistry_Test()
    {
        // Given
        var appServices = CreateServices(registry => registry.Register(PrismizorLanguages.Yaml, "yml"));
        var blazingStoryServices = CreateServices(registry => registry.Register(PrismizorLanguages.Markup, "html"));
        var compositeRegistry = new CompositeLanguageRegistry(appServices, blazingStoryServices);

        // When
        var found = compositeRegistry.TryGet("yml", out var grammar);

        // Then
        found.IsTrue();
        grammar.IsSameReferenceAs(PrismizorLanguages.Yaml);
    }

    [Test]
    public void TryGet_AppRegistryOverridesBlazingStoryRegistry_Test()
    {
        // Given
        var appServices = CreateServices(registry => registry.Register(PrismizorLanguages.Cshtml, "html"));
        var blazingStoryServices = CreateServices(registry => registry.Register(PrismizorLanguages.Markup, "html"));
        var compositeRegistry = new CompositeLanguageRegistry(appServices, blazingStoryServices);

        // When
        var found = compositeRegistry.TryGet("html", out var grammar);

        // Then
        found.IsTrue();
        grammar.IsSameReferenceAs(PrismizorLanguages.Cshtml);
    }

    [Test]
    public void TryGet_FallBackToBlazingStoryRegistry_Test()
    {
        // Given
        var appServices = CreateServices(registry => registry.Register(PrismizorLanguages.Yaml, "yml"));
        var blazingStoryServices = CreateServices(registry => registry.Register(PrismizorLanguages.Markup, "html"));
        var compositeRegistry = new CompositeLanguageRegistry(appServices, blazingStoryServices);

        // When
        var found = compositeRegistry.TryGet("html", out var grammar);

        // Then
        found.IsTrue();
        grammar.IsSameReferenceAs(PrismizorLanguages.Markup);
    }

    [Test]
    public void TryGet_NoAppRegistry_Test()
    {
        // Given
        var appServices = CreateServices(configure: null);
        var blazingStoryServices = CreateServices(registry => registry.Register(PrismizorLanguages.Markup, "html"));
        var compositeRegistry = new CompositeLanguageRegistry(appServices, blazingStoryServices);

        // When
        var found = compositeRegistry.TryGet("html", out var grammar);

        // Then
        found.IsTrue();
        grammar.IsSameReferenceAs(PrismizorLanguages.Markup);
    }

    [Test]
    public void TryGet_NotFound_Test()
    {
        // Given: no Blazing Story app, so no cascaded service provider.
        var appServices = CreateServices(registry => registry.Register(PrismizorLanguages.Yaml, "yml"));
        var compositeRegistry = new CompositeLanguageRegistry(appServices, blazingStoryServices: null);

        // When
        var found = compositeRegistry.TryGet("html", out var grammar);

        // Then
        found.IsFalse();
        grammar.IsNull();
    }

    [Test]
    public void Highlight_UnknownLanguage_StaysPlain_Test()
    {
        // Given
        var compositeRegistry = new CompositeLanguageRegistry(CreateServices(configure: null), blazingStoryServices: null);

        // When
        var html = compositeRegistry.Highlight("<b>&</b>", "unknown").Value;

        // Then
        html.Is("&lt;b>&amp;&lt;/b>");
    }
}
