using Ixen.Core.Language.Xns;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Tagging;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ixen.VSExtension.Classification.Xns
{
    internal sealed class XnsTokenTagger : ITagger<XnsTokenTag>
    {
        private ITextBuffer _buffer;
        private XnsSource _source;

        public XnsTokenTagger(ITextBuffer buffer)
        {
            _buffer = buffer;

            var lines = _buffer.CurrentSnapshot.Lines.Select(l => l.GetText()).ToArray();
            _source = XnsSource.FromSourceLines(lines);
            _source.Tokenize();
        }

        public event EventHandler<SnapshotSpanEventArgs> TagsChanged
        {
            add { }
            remove { }
        }

        public IEnumerable<ITagSpan<XnsTokenTag>> GetTags(NormalizedSnapshotSpanCollection spans)
        {
            List<XnsToken> tokens;
            SnapshotSpan tokenSpan;

            foreach (var span in spans)
            {
                tokens = _source.GetTokensOfLine(span.Start.GetContainingLineNumber());

                foreach (var token in tokens)
                {
                    tokenSpan = new SnapshotSpan(span.Snapshot, new Span(span.Start.Position + token.LineIndex, token.Content.Length));
                    if (tokenSpan.IntersectsWith(span))
                    {
                        yield return new TagSpan<XnsTokenTag>(tokenSpan, new XnsTokenTag(token));
                    }
                }
            }
        }
    }
}
