using Ixen.Core.Language.Xns;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.QuickInfo.Xns
{
    [Export(typeof(IAsyncQuickInfoSourceProvider))]
    [Name("Xns quick info")]
    [ContentType(XnsInfos.CONTENT_TYPE)]
    internal sealed class XnsQuickInfoSourceProvider : IAsyncQuickInfoSourceProvider
    {
        private readonly XnlCatalogs _catalogs;

        [ImportingConstructor]
        public XnsQuickInfoSourceProvider(XnlCatalogs catalogs)
        {
            _catalogs = catalogs;
        }

        public IAsyncQuickInfoSource TryCreateQuickInfoSource(ITextBuffer textBuffer)
            => textBuffer.Properties.GetOrCreateSingletonProperty(() => new XnsQuickInfoSource(textBuffer, _catalogs));
    }
}
