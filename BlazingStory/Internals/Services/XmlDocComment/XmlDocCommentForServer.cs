using System.Xml.Linq;
using Microsoft.Extensions.Logging;

namespace BlazingStory.Internals.Services.XmlDocComment;

/// <summary>
/// Provides XML document comment of types for Blazor Server apps.
/// </summary>
internal class XmlDocCommentForServer : XmlDocCommentBase
{
    private readonly ILogger<XmlDocCommentForServer> _Logger;

    public XmlDocCommentForServer(ILogger<XmlDocCommentForServer> logger)
    {
        this._Logger = logger;
    }

    protected override ValueTask<XDocument?> GetXmlDocCommentXDocAsync(Type type)
    {
        try
        {
            var xdocPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, type.Assembly.GetName().Name + ".xml");
            return ValueTask.FromResult<XDocument?>(XDocument.Load(xdocPath));
        }
        catch (Exception ex)
        {
            this._Logger.LogError(ex, ex.Message);
            return ValueTask.FromResult(default(XDocument));
        }
    }
}
