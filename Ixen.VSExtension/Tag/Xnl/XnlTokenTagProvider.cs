using Ixen.Core.Language.Xnl;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Tag.Xnl
{
    [Export(typeof(ITaggerProvider))]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    [TagType(typeof(XnlTokenTag))]
    internal sealed class XnlTokenTagProvider : ITaggerProvider
    {
        public ITagger<T> CreateTagger<T>(ITextBuffer buffer) where T : ITag
        {
            return new XnlTokenTagger(buffer) as ITagger<T>;
        }
    }
}
