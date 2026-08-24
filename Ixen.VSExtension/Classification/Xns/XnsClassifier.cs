using Ixen.Core.Language.Xns;
using Ixen.VSExtension.Tag.Xns;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Text.Tagging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Documents;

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
            _buffer.Changed += Buffer_Changed;
            _aggregator = tagAggregator;

            _tokenTypes = new()
            {
                { XnsTokenType.ClassName, typeService.GetClassificationType(XnsClassificationsTypes.CLASS_NAME) },
                { XnsTokenType.MediaQuery, typeService.GetClassificationType(XnsClassificationsTypes.CLASS_NAME) },
                { XnsTokenType.VariableName, typeService.GetClassificationType(XnsClassificationsTypes.STYLE_NAME) },
                { XnsTokenType.MixinName, typeService.GetClassificationType(XnsClassificationsTypes.CLASS_NAME) },
                { XnsTokenType.IncludeName, typeService.GetClassificationType(XnsClassificationsTypes.STYLE_NAME) },
                { XnsTokenType.VariableValue, typeService.GetClassificationType(XnsClassificationsTypes.STYLE_VALUE) },
                { XnsTokenType.Comment, typeService.GetClassificationType(XnsClassificationsTypes.COMMENT) },
                { XnsTokenType.StyleName, typeService.GetClassificationType(XnsClassificationsTypes.STYLE_NAME) },
                { XnsTokenType.StyleValue, typeService.GetClassificationType(XnsClassificationsTypes.STYLE_VALUE) }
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

            XnsTokenType type;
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
