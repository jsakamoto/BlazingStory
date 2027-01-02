using BlazingStory.Internals.Components.Buttons;
using BlazingStory.ToolKit.Internals.Utils;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlazingStory.Internals.Pages;

/// <summary>
/// The base class of the components that MD2RazorGenerator generates from Markdown files.
/// </summary>
public class MarkdownPageBase : ComponentBase
{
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
            builder.OpenComponent<CopyButton>(5);
            builder.AddComponentParameter(6, nameof(CopyButton.Text), this.Code);
            builder.CloseComponent();
            builder.CloseElement();
        }
    }
}
