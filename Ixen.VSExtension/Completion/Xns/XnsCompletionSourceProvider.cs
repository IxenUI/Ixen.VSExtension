using Ixen.Core.Language.Xns;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Completion.Xns
{
    [Export(typeof(IAsyncCompletionSourceProvider))]
    [Name("Xns completion")]
    [ContentType(XnsInfos.CONTENT_TYPE)]
    internal sealed class XnsCompletionSourceProvider : IAsyncCompletionSourceProvider
    {
        private readonly XnsCompletionSource _source = new XnsCompletionSource();

        public IAsyncCompletionSource GetOrCreate(ITextView textView) => _source;
    }
}
