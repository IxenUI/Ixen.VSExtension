using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.SignatureHelp.Xnl
{
    [Export(typeof(ISignatureHelpSourceProvider))]
    [Name("Xnl signature help")]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    internal sealed class XnlSignatureHelpSourceProvider : ISignatureHelpSourceProvider
    {
        private readonly XnlCatalogs _catalogs;

        [ImportingConstructor]
        public XnlSignatureHelpSourceProvider(XnlCatalogs catalogs)
        {
            _catalogs = catalogs;
        }

        public ISignatureHelpSource TryCreateSignatureHelpSource(ITextBuffer textBuffer)
            => textBuffer.Properties.GetOrCreateSingletonProperty(() => new XnlSignatureHelpSource(textBuffer, _catalogs));
    }
}
