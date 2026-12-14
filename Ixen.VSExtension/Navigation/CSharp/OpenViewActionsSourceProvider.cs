using Ixen.VSExtension.Completion.Xnl;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Navigation.CSharp
{
    [Export(typeof(ISuggestedActionsSourceProvider))]
    [Name("Ixen open view")]
    [ContentType(CSHARP)]
    internal sealed class OpenViewActionsSourceProvider : ISuggestedActionsSourceProvider
    {
        private const string CSHARP = "CSharp";

        private readonly XnlCatalogs _catalogs;

        [ImportingConstructor]
        public OpenViewActionsSourceProvider(XnlCatalogs catalogs)
        {
            _catalogs = catalogs;
        }

        public ISuggestedActionsSource CreateSuggestedActionsSource(ITextView textView, ITextBuffer textBuffer)
            => textBuffer == textView.TextBuffer ? new OpenViewActionsSource(textBuffer, _catalogs) : null;
    }
}
