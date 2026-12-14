using Ixen.Core.Language.Xnl;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Completion.Xnl
{
    [Export(typeof(IAsyncCompletionSourceProvider))]
    [Name("Xnl completion")]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    internal sealed class XnlCompletionSourceProvider : IAsyncCompletionSourceProvider
    {
        private readonly XnlCompletionSource _source;

        [ImportingConstructor]
        public XnlCompletionSourceProvider(XnlCatalogs catalogs)
        {
            _source = new XnlCompletionSource(catalogs);
        }

        public IAsyncCompletionSource GetOrCreate(ITextView textView) => _source;
    }
}
