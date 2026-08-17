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
                { XnlTokenType.Comment, typeService.GetClassificationType(XnlClassificationsTypes.COMMENT) },
                { XnlTokenType.ElementName, typeService.GetClassificationType(XnlClassificationsTypes.ELEMENT_NAME) },
                { XnlTokenType.ElementTypeName, typeService.GetClassificationType(XnlClassificationsTypes.ELEMENT_TYPE_NAME) },
                { XnlTokenType.PropertyName, typeService.GetClassificationType(XnlClassificationsTypes.PROPERTY_NAME) },
                { XnlTokenType.PropertyValue, typeService.GetClassificationType(XnlClassificationsTypes.PROPERTY_VALUE) },
                { XnlTokenType.PropertyValueBegin, typeService.GetClassificationType(XnlClassificationsTypes.PROPERTY_VALUE_DELIMITER) },
                { XnlTokenType.PropertyValueEnd, typeService.GetClassificationType(XnlClassificationsTypes.PROPERTY_VALUE_DELIMITER) },
                { XnlTokenType.CodeRegionBegin, typeService.GetClassificationType(XnlClassificationsTypes.CODE_REGION) },
                { XnlTokenType.CodeRegionEnd, typeService.GetClassificationType(XnlClassificationsTypes.CODE_REGION) },
                { XnlTokenType.CodeStatement, typeService.GetClassificationType(XnlClassificationsTypes.CODE_REGION) }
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

                if (tagSpans.Count == 0)
                {
                    continue;
                }

                type = tagSpan.Tag.Token.Type;
                if (_tokenTypes.ContainsKey(type))
                {
                    yield return new TagSpan<ClassificationTag>(tagSpans[0], new ClassificationTag(_tokenTypes[type]));
                }
            }
        }
    }
}
