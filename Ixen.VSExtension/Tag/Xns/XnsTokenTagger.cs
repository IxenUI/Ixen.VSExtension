using Ixen.Core.Language.Xns;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Tagging;
using System;
using System.Collections.Generic;

namespace Ixen.VSExtension.Tag.Xns
{
    internal sealed class XnsTokenTagger : ITagger<XnsTokenTag>
    {
        private ITextBuffer _buffer;
        private XnsSource _source;

        public XnsTokenTagger(ITextBuffer buffer)
        {
            _buffer = buffer;
            _buffer.Changed += Buffer_Changed;
            _source = new XnsSource(_buffer.CurrentSnapshot.GetText());

            _source.Tokenize();
        }

        private void Buffer_Changed(object sender, TextContentChangedEventArgs e)
        {
            var snapshot = e.After;

            _source.UpdateSource(snapshot.GetText());
            _source.Tokenize();
        }

        public event EventHandler<SnapshotSpanEventArgs> TagsChanged;

        public IEnumerable<ITagSpan<XnsTokenTag>> GetTags(NormalizedSnapshotSpanCollection spans)
        {
            SnapshotSpan tokenSpan;
            int startPosition;
            int endPosition;
            int spanPosition;
            int spanLength;

            foreach (var span in spans)
            {
                startPosition = span.Start.Position;
                endPosition = span.End.Position;

                foreach (var token in _source.GetTokens(startPosition, endPosition))
                {
                    spanPosition = Math.Max(token.Index, startPosition);
                    spanLength = Math.Min(token.Length - (spanPosition - token.Index),
                        endPosition - spanPosition);

                    if (spanLength <= 0)
                    {
                        continue;
                    }

                    tokenSpan = new SnapshotSpan(span.Snapshot, new Span(spanPosition, spanLength));

                    if (tokenSpan.IntersectsWith(span))
                    {
                        yield return new TagSpan<XnsTokenTag>(tokenSpan, new XnsTokenTag(token));
                    }
                }
            }
        }
    }
}
