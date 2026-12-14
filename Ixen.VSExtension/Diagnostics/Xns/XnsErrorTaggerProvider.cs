using Ixen.Core.Language.Xns;
using Ixen.VSExtension.Diagnostics;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Diagnostics.Xns
{
    [Export(typeof(IViewTaggerProvider))]
    [ContentType(XnsInfos.CONTENT_TYPE)]
    [TagType(typeof(IErrorTag))]
    internal sealed class XnsErrorTaggerProvider : IViewTaggerProvider
    {
        private readonly IxenErrorList _errorList;

        [ImportingConstructor]
        public XnsErrorTaggerProvider(IxenErrorList errorList)
        {
            _errorList = errorList;
        }

        public ITagger<T> CreateTagger<T>(ITextView textView, ITextBuffer buffer) where T : ITag
        {
            if (textView.TextBuffer != buffer)
            {
                return null;
            }

            return textView.Properties.GetOrCreateSingletonProperty(() => new XnsErrorTagger(textView, buffer, _errorList)) as ITagger<T>;
        }
    }
}
