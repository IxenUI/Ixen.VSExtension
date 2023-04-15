using Ixen.Core.Language.Xns;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xns
{
    [Export(typeof(ITaggerProvider))]
    [ContentType(XnsInfos.ContentType)]
    [TagType(typeof(XnsTokenTag))]
    internal sealed class XnsTokenTagProvider : ITaggerProvider
    {
        public ITagger<T> CreateTagger<T>(ITextBuffer buffer) where T : ITag
        {
            return new XnsTokenTagger(buffer) as ITagger<T>;
        }
    }
}
