using Ixen.Core.Language.Xns;
using Ixen.VSExtension.Tag.Xns;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xns
{
    [Export(typeof(ITaggerProvider))]
    [ContentType(XnsInfos.CONTENT_TYPE)]
    [TagType(typeof(ClassificationTag))]
    internal sealed class XnsClassifierProvider : ITaggerProvider
    {
        [Import]
        internal IClassificationTypeRegistryService ClassificationTypeRegistry = null;

        [Import]
        internal IBufferTagAggregatorFactoryService AggregatorFactory = null;

        public ITagger<T> CreateTagger<T>(ITextBuffer buffer) where T : ITag
        {
            var tagAggregator = AggregatorFactory.CreateTagAggregator<XnsTokenTag>(buffer);
            return new XnsClassifier(buffer, tagAggregator, ClassificationTypeRegistry) as ITagger<T>;
        }
    }
}
