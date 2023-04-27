using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Tag.Xnl;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Text.Tagging;
using System;
using System.Collections.Generic;

namespace Ixen.VSExtension.Classification.Xnl
{
    internal sealed class XnlClassifier : ITagger<ClassificationTag>
    {
        private ITextBuffer _buffer;
        private ITagAggregator<XnlTokenTag> _aggregator;
        private Dictionary<XnlTokenType, IClassificationType> _tokenTypes;

        public XnlClassifier(ITextBuffer buffer, ITagAggregator<XnlTokenTag> tagAggregator, IClassificationTypeRegistryService typeService)
        {
            _buffer = buffer;
            _buffer.Changed += Buffer_Changed;
            _aggregator = tagAggregator;

            _tokenTypes = new()
            {
                { XnlTokenType.Comment, typeService.GetClassificationType(XnlClassificationsTypes.Comment) },
                { XnlTokenType.ElementName, typeService.GetClassificationType(XnlClassificationsTypes.ElementName) },
                { XnlTokenType.ElementTypeName, typeService.GetClassificationType(XnlClassificationsTypes.ElementTypeName) },
                { XnlTokenType.PropertyName, typeService.GetClassificationType(XnlClassificationsTypes.PropertyName) },
                { XnlTokenType.PropertyValue, typeService.GetClassificationType(XnlClassificationsTypes.PropertyValue) },
                { XnlTokenType.PropertyValueBegin, typeService.GetClassificationType(XnlClassificationsTypes.PropertyValueDelimiter) },
                { XnlTokenType.PropertyValueEnd, typeService.GetClassificationType(XnlClassificationsTypes.PropertyValueDelimiter) }
            };
        }

        private void Buffer_Changed(object sender, TextContentChangedEventArgs e)
        {
            TagsChanged?.Invoke(this, new SnapshotSpanEventArgs(new SnapshotSpan(e.After, 0, e.After.Length)));
        }

        public event EventHandler<SnapshotSpanEventArgs> TagsChanged;

        public IEnumerable<ITagSpan<ClassificationTag>> GetTags(NormalizedSnapshotSpanCollection spans)
        {
            if (spans.Count == 0)
            {
                yield break;
            }

            XnlTokenType type;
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
