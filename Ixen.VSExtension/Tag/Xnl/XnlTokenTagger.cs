using Ixen.Core.Language.Xnl;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Tagging;
using System;
using System.Collections.Generic;

namespace Ixen.VSExtension.Tag.Xnl
{
    internal sealed class XnlTokenTagger : ITagger<XnlTokenTag>
    {
        private ITextBuffer _buffer;
        private XnlSource _source;

        public XnlTokenTagger(ITextBuffer buffer)
        {
            _buffer = buffer;
            _buffer.Changed += Buffer_Changed;
            _source = new XnlSource(_buffer.CurrentSnapshot.GetText());

            _source.Tokenize();
        }

        private void Buffer_Changed(object sender, TextContentChangedEventArgs e)
        {
            var snapshot = e.After;

            _source.UpdateSource(snapshot.GetText());
            _source.Tokenize();
        }

        public event EventHandler<SnapshotSpanEventArgs> TagsChanged;

        public IEnumerable<ITagSpan<XnlTokenTag>> GetTags(NormalizedSnapshotSpanCollection spans)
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
                        yield return new TagSpan<XnlTokenTag>(tokenSpan, new XnlTokenTag(token));
                    }
                }
            }
        }
    }
}
