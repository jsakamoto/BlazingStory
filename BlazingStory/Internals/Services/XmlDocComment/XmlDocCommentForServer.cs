using System.Collections.Concurrent;
using System.Reflection;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;

namespace BlazingStory.Internals.Services.XmlDocComment;

/// <summary>
/// Provides XML document comment of types for Blazor Server apps.
/// </summary>
internal class XmlDocCommentForServer : XmlDocCommentBase
{
    private readonly ILogger<XmlDocCommentForServer> _Logger;

    // The Docs pages and the MCP server read many members of the same assembly, so parse its file only once.
    private readonly ConcurrentDictionary<Assembly, Lazy<XDocument?>> _XDocs = new();

    public XmlDocCommentForServer(ILogger<XmlDocCommentForServer> logger)
    {
        this._Logger = logger;
    }

    protected override ValueTask<XDocument?> GetXmlDocCommentXDocAsync(Type type) =>
        new(this._XDocs.GetOrAdd(type.Assembly, assembly => new(() => this.LoadXDoc(assembly))).Value);

    private XDocument? LoadXDoc(Assembly assembly)
    {
        try
        {
            return XDocument.Load(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, assembly.GetName().Name + ".xml"));
        }
        catch (Exception ex)
        {
            this._Logger.LogError(ex, ex.Message);
            return null;
        }
    }
}
