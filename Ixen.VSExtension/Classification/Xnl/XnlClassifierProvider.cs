using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Tag.Xnl;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xnl
{
    [Export(typeof(ITaggerProvider))]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    [TagType(typeof(ClassificationTag))]
    internal sealed class XnlClassifierProvider : ITaggerProvider
    {
        [Import]
        internal IClassificationTypeRegistryService ClassificationTypeRegistry = null;

        [Import]
        internal IBufferTagAggregatorFactoryService AggregatorFactory = null;

        public ITagger<T> CreateTagger<T>(ITextBuffer buffer) where T : ITag
        {
            var tagAggregator = AggregatorFactory.CreateTagAggregator<XnlTokenTag>(buffer);
            return new XnlClassifier(buffer, tagAggregator, ClassificationTypeRegistry) as ITagger<T>;
        }
    }
}
