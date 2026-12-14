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
        private Dictionary<XnlValueSpanKind, IClassificationType> _valueTypes;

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

            IClassificationType identifier = typeService.GetClassificationType(XnlClassificationsTypes.STANDARD_IDENTIFIER);

            _valueTypes = new()
            {
                { XnlValueSpanKind.Text, _tokenTypes[XnlTokenType.PropertyValue] },
                { XnlValueSpanKind.Delimiter, typeService.GetClassificationType(XnlClassificationsTypes.BINDING_DELIMITER) },
                { XnlValueSpanKind.Identifier, identifier },
                { XnlValueSpanKind.Method, typeService.GetClassificationType(XnlClassificationsTypes.ROSLYN_METHOD) ?? identifier },
                { XnlValueSpanKind.String, typeService.GetClassificationType(XnlClassificationsTypes.STANDARD_STRING) },
                { XnlValueSpanKind.Number, typeService.GetClassificationType(XnlClassificationsTypes.STANDARD_NUMBER) },
                { XnlValueSpanKind.Keyword, typeService.GetClassificationType(XnlClassificationsTypes.STANDARD_KEYWORD) }
            };
        }

        private IEnumerable<ITagSpan<ClassificationTag>> ValueTags(XnlToken token, SnapshotSpan visible)
        {
            ITextSnapshot snapshot = visible.Snapshot;

            if (token.Index < 0 || token.Index + token.Length > snapshot.Length)
            {
                yield break;
            }

            string text = snapshot.GetText(token.Index, token.Length);

            foreach (XnlValueSpan part in XnlExpressions.Spans(text, 0, text.Length))
            {
                IClassificationType type = _valueTypes[part.Kind];
                SnapshotSpan? overlap = new SnapshotSpan(snapshot, token.Index + part.Index, part.Length).Overlap(visible);

                if (type != null && overlap.HasValue)
                {
                    yield return new TagSpan<ClassificationTag>(overlap.Value, new ClassificationTag(type));
                }
            }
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

                if (type == XnlTokenType.PropertyValue && !tagSpan.Tag.Token.IsError)
                {
                    foreach (var valueTag in ValueTags(tagSpan.Tag.Token, tagSpans[0]))
                    {
                        yield return valueTag;
                    }

                    continue;
                }

                if (_tokenTypes.ContainsKey(type))
                {
                    yield return new TagSpan<ClassificationTag>(tagSpans[0], new ClassificationTag(_tokenTypes[type]));
                }
            }
        }
    }
}
