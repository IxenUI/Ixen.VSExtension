using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Diagnostics.Xnl
{
    [Export(typeof(ISuggestedActionsSourceProvider))]
    [Name("Xnl suggested actions")]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    internal sealed class XnlSuggestedActionsSourceProvider : ISuggestedActionsSourceProvider
    {
        private readonly XnlCatalogs _catalogs;

        [ImportingConstructor]
        public XnlSuggestedActionsSourceProvider(XnlCatalogs catalogs)
        {
            _catalogs = catalogs;
        }

        public ISuggestedActionsSource CreateSuggestedActionsSource(ITextView textView, ITextBuffer textBuffer)
            => textBuffer == textView.TextBuffer ? new XnlSuggestedActionsSource(textView, textBuffer, _catalogs) : null;
    }
}
