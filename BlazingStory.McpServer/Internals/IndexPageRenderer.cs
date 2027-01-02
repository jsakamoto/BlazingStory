using BlazingStory.Components;
using BlazingStory.ToolKit.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BlazingStory.McpServer.Internals;

/// <summary>
/// Renders the index page of the Blazing Story app on the server.
/// </summary>
internal static class IndexPageRenderer
{
    /// <summary>
    /// Renders the index page, so that its components register the stories and the custom pages to the stores of the scope, and returns one of these stores.
    /// </summary>
    /// <typeparam name="TStore">The type of the store to return, such as <see cref="BlazingStory.Internals.Services.StoriesStore"/>.</typeparam>
    /// <param name="scope">The service scope that has the stores.</param>
    internal static async ValueTask<TStore> RenderAndGetStoreAsync<TStore>(IServiceScope scope) where TStore : notnull
    {
        var services = scope.ServiceProvider;
        var rootComponentType = services.GetRequiredService<EndpointDataSource>().Endpoints
            .SelectMany(endpoint => endpoint.Metadata)
            .OfType<RootComponentMetadata>()
            .Select(metaData => metaData.Type)
            .FirstOrDefault(type => type.IsGenericTypeOf(typeof(BlazingStoryServerComponent<,>)));

        if (rootComponentType is not null)
        {
            await CustomStaticHtmlRenderer.RenderToHtmlStringAsync(rootComponentType.GenericTypeArguments[0], services, ParameterView.Empty);
        }

        return services.GetRequiredService<TStore>();
    }
}
