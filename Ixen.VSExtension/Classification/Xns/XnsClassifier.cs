using Ixen.Core.Language.Xns;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Text.Tagging;
using System;
using System.Collections.Generic;

namespace Ixen.VSExtension.Classification.Xns
{
    internal sealed class XnsClassifier : ITagger<ClassificationTag>
    {
        private ITextBuffer _buffer;
        private ITagAggregator<XnsTokenTag> _aggregator;
        private Dictionary<XnsTokenType, IClassificationType> _tokenTypes;

        public XnsClassifier(ITextBuffer buffer, ITagAggregator<XnsTokenTag> tagAggregator, IClassificationTypeRegistryService typeService)
        {
            _buffer = buffer;
            _aggregator = tagAggregator;

            _tokenTypes = new()
            {
                { XnsTokenType.ClassIdentifier, typeService.GetClassificationType(XnsClassificationsTypes.ClassIdentifier) },
                { XnsTokenType.StyleName, typeService.GetClassificationType(XnsClassificationsTypes.StyleName) },
                { XnsTokenType.StyleValue, typeService.GetClassificationType(XnsClassificationsTypes.StyleValue) }
            };
        }

        public event EventHandler<SnapshotSpanEventArgs> TagsChanged
        {
            add {}
            remove {}
        }

        public IEnumerable<ITagSpan<ClassificationTag>> GetTags(NormalizedSnapshotSpanCollection spans)
        {
            XnsTokenType type;
            foreach (var tagSpan in _aggregator.GetTags(spans))
            {
                var tagSpans = tagSpan.Span.GetSpans(spans[0].Snapshot);
                type = tagSpan.Tag.Token.Type;
                if (_tokenTypes.ContainsKey(type))
                {
                    yield return new TagSpan<ClassificationTag>(tagSpans[0], new ClassificationTag(_tokenTypes[type]));
                }
            }
        }
    }
}
