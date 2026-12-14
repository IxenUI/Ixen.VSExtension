using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Diagnostics.Xnl
{
    [Export(typeof(IViewTaggerProvider))]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    [TagType(typeof(IErrorTag))]
    internal sealed class XnlErrorTaggerProvider : IViewTaggerProvider
    {
        private readonly XnlCatalogs _catalogs;
        private readonly IxenErrorList _errorList;

        [ImportingConstructor]
        public XnlErrorTaggerProvider(XnlCatalogs catalogs, IxenErrorList errorList)
        {
            _catalogs = catalogs;
            _errorList = errorList;
        }

        public ITagger<T> CreateTagger<T>(ITextView textView, ITextBuffer buffer) where T : ITag
        {
            if (textView.TextBuffer != buffer)
            {
                return null;
            }

            return textView.Properties.GetOrCreateSingletonProperty(() => new XnlErrorTagger(textView, buffer, _catalogs, _errorList)) as ITagger<T>;
        }
    }
}
