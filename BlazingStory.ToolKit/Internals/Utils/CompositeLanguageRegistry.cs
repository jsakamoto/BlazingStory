using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Toolbelt.Blazor.Prismizor;

namespace BlazingStory.ToolKit.Internals.Utils;

/// <summary>
/// Finds a language first in the language registry of the app, and then in the language registry of the Blazing Story app.
/// </summary>
/// <param name="appServices">The service provider of the app, which the app configures in its Program.cs.</param>
/// <param name="blazingStoryServices">The service provider that the Blazing Story app builds and cascades, or <see langword="null"/> outside of it.</param>
internal class CompositeLanguageRegistry(IServiceProvider appServices, IServiceProvider? blazingStoryServices) : IPrismizorLanguageRegistry
{
    private readonly IPrismizorLanguageRegistry? _AppRegistry = appServices.GetService<IPrismizorLanguageRegistry>();

    private readonly IPrismizorLanguageRegistry? _BlazingStoryRegistry = blazingStoryServices?.GetService<IPrismizorLanguageRegistry>();

    public bool TryGet(string name, [MaybeNullWhen(false)] out Grammar grammar)
    {
        if (this._AppRegistry is { } appRegistry && appRegistry.TryGet(name, out grammar)) return true;
        if (this._BlazingStoryRegistry is { } blazingStoryRegistry && blazingStoryRegistry.TryGet(name, out grammar)) return true;
        grammar = null;
        return false;
    }

    /// <summary>
    /// Returns the HTML of the code highlighted in the given language. The code stays plain if the language is not found.
    /// </summary>
    /// <param name="code">The code to highlight.</param>
    /// <param name="language">The name of the language, such as "razor".</param>
    internal MarkupString Highlight(string code, string? language)
    {
        var grammar = language is not null && this.TryGet(language, out var found) ? found : PrismizorLanguages.Plain;
        return new(PrismizorHighlighter.Highlight(code, grammar, this));
    }
}
