using System.Text.Json.Serialization;
using BlazingStory.Internals.Pages.TableOfContents;
using BlazingStory.Internals.Services;
using BlazingStory.ToolKit.Buttons;
using BlazingStory.ToolKit.Internals.Utils;
using BlazingStory.ToolKit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace BlazingStory.Internals.Pages;

/// <summary>
/// The base class of the components that MD2RazorGenerator generates from Markdown files.
/// </summary>
public class MarkdownPageBase : ComponentBase, IAsyncDisposable
{
    [Inject]
    public IJSRuntime JSRuntime { get; set; } = default!;

    /// <summary>
    /// Gets or sets the table-of-contents state supplied by the parent page.
    /// </summary>
    [CascadingParameter]
    internal CustomPageTableOfContentsState TableOfContentsState { get; set; } = new();

    private JSModule JSModule;

    /// <summary>
    /// Gets collected heading source entries from rendered markdown content.
    /// </summary>
    internal IReadOnlyList<TableOfContentsSourceHeading> TableOfContentsSourceHeadings { get; private set; } = [];

    /// <summary>
    /// Gets built table-of-contents items for rendered markdown content.
    /// </summary>
    internal IReadOnlyList<TableOfContentsItem> TableOfContentsItems { get; private set; } = [];

    public MarkdownPageBase()
    {
        this.JSModule = Utils.JSModuleFactory.Create(() => this.JSRuntime, "js/markdown-page.js");
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var headings = await this.JSModule.InvokeAsync<JSImportHeading[]>("collectHeadings", ".custom-page-contents");
        this.TableOfContentsSourceHeadings = (headings ?? [])
            .Select(heading => new TableOfContentsSourceHeading(
                Text: heading.Text,
                Level: heading.Level,
                Id: heading.Id))
            .ToArray();

        this.TableOfContentsItems = TableOfContentsModelFactory.Create(
            this.TableOfContentsSourceHeadings,
            this.TableOfContentsState.MinHeadingLevel,
            this.TableOfContentsState.MaxHeadingLevel);
        this.TableOfContentsState.SetItems(this.TableOfContentsItems);
    }

    public ValueTask DisposeAsync() => this.JSModule.DisposeAsync();

    /// <summary>
    /// Represents heading data collected from JavaScript.
    /// </summary>
    private sealed class JSImportHeading
    {
        /// <summary>
        /// Gets or sets the heading id.
        /// </summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        /// <summary>
        /// Gets or sets the heading text.
        /// </summary>
        [JsonPropertyName("text")]
        public string Text { get; set; } = "";

        /// <summary>
        /// Gets or sets the heading level.
        /// </summary>
        [JsonPropertyName("level")]
        public int Level { get; set; }
    }

    /// <summary>
    /// Renders a code block of a Markdown page with syntax highlighting and a copy button.<br/>
    /// The "MD2RazorCodeBlockComponent" MSBuild property in BlazingStory.targets points to this component.
    /// </summary>
    public class CodeBlock : ComponentBase
    {
        [Inject]
        private IServiceProvider AppServices { get; set; } = default!;

        [CascadingParameter]
        internal IServiceProvider? BlazingStoryServices { get; init; }

        /// <summary>
        /// The text in the code block.
        /// </summary>
        [Parameter]
        public string Code { get; set; } = "";

        /// <summary>
        /// The language name after the opening fence, such as "csharp". It is empty when there is no language name.
        /// </summary>
        [Parameter]
        public string Language { get; set; } = "";

        /// <summary>
        /// The rest of the opening fence line after the language name. It is not used, but a Markdown file fails to build without it.
        /// </summary>
        [Parameter]
        public string? Arguments { get; set; }

        /// <summary>
        /// The attributes in braces on the opening fence line, such as <c>{.my-class}</c>. They go to the <c>pre</c> element.
        /// </summary>
        [Parameter(CaptureUnmatchedValues = true)]
        public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

        private CompositeLanguageRegistry _LanguageRegistry = default!;

        private (string Code, string Language)? _HighlightedFor;

        private MarkupString _HighlightedCode;

        private bool _Copied = false;

        protected override void OnInitialized()
        {
            this._LanguageRegistry = new(this.AppServices, this.BlazingStoryServices);
        }

        protected override void OnParametersSet()
        {
            if (this._HighlightedFor == (this.Code, this.Language)) return;
            this._HighlightedFor = (this.Code, this.Language);
            this._HighlightedCode = this._LanguageRegistry.Highlight(this.Code, this.Language);
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "pre");
            builder.AddMultipleAttributes(1, this.AdditionalAttributes);
            builder.OpenElement(2, "code");
            if (this.Language != "") builder.AddAttribute(3, "class", "language-" + this.Language);
            builder.AddContent(4, this._HighlightedCode);
            builder.CloseElement();
            builder.OpenComponent<CornerButton>(5);
            builder.AddComponentParameter(6, nameof(CornerButton.OnClick), EventCallback.Factory.Create(this, this.OnClickCopyButtonAsync));
            builder.AddComponentParameter(7, nameof(CornerButton.ChildContent), (RenderFragment)(b => b.AddContent(0, this._Copied ? "Copied" : "Copy")));
            builder.CloseComponent();
            builder.CloseElement();
        }

        private async Task OnClickCopyButtonAsync()
        {
            var helperScript = this.BlazingStoryServices?.GetService<HelperScript>();
            if (helperScript is null) return;

            // The browser rejects it when the page has no clipboard permission, and that must not crash the app.
            try { await helperScript.CopyTextToClipboardAsync(this.Code); }
            catch (JSException) { return; }
            this._Copied = true;
            this.StateHasChanged();

            await Task.Delay(1500);
            this._Copied = false;
        }
    }
}
