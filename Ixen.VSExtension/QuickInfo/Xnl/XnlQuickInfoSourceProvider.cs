using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.QuickInfo.Xnl
{
    [Export(typeof(IAsyncQuickInfoSourceProvider))]
    [Name("Xnl quick info")]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    internal sealed class XnlQuickInfoSourceProvider : IAsyncQuickInfoSourceProvider
    {
        private readonly XnlCatalogs _catalogs;

        [ImportingConstructor]
        public XnlQuickInfoSourceProvider(XnlCatalogs catalogs)
        {
            _catalogs = catalogs;
        }

        public IAsyncQuickInfoSource TryCreateQuickInfoSource(ITextBuffer textBuffer)
            => textBuffer.Properties.GetOrCreateSingletonProperty(() => new XnlQuickInfoSource(textBuffer, _catalogs));
    }
}
