using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.QuickInfo.Xns
{
    internal sealed class XnsQuickInfoSource : IAsyncQuickInfoSource
    {
        private const int MAX_USAGES = 6;

        private readonly ITextBuffer _buffer;
        private readonly XnlCatalogs _catalogs;

        internal XnsQuickInfoSource(ITextBuffer buffer, XnlCatalogs catalogs)
        {
            _buffer = buffer;
            _catalogs = catalogs;
        }

        public async Task<QuickInfoItem> GetQuickInfoItemAsync(IAsyncQuickInfoSession session, CancellationToken cancellationToken)
        {
            SnapshotPoint? point = session.GetTriggerPoint(_buffer.CurrentSnapshot);

            if (point == null)
            {
                return null;
            }

            ITextSnapshot snapshot = point.Value.Snapshot;
            XnlLocation selector = XnlUsages.SelectorAt(snapshot.GetText(), point.Value.Position);

            if (selector.Kind == XnlLocationKind.None)
            {
                return null;
            }

            IReadOnlyList<XnlRule> usages = await XnlRules.UsagesAsync(_catalogs.Workspace.CurrentSolution, selector, cancellationToken)
                .ConfigureAwait(false);
            ITrackingSpan span = snapshot.CreateTrackingSpan(selector.SpanStart, selector.SpanLength, SpanTrackingMode.EdgeInclusive);

            return new QuickInfoItem(span, Describe(selector, usages));
        }

        private static string Describe(XnlLocation selector, IReadOnlyList<XnlRule> usages)
        {
            string what = selector.Kind == XnlLocationKind.ClassName
                ? "class"
                : selector.Kind == XnlLocationKind.ElementType ? "type" : "element";

            if (usages.Count == 0)
            {
                return $"{what} {selector.Name}: used by no view of the solution";
            }

            var sb = new StringBuilder($"{what} {selector.Name}: {usages.Count} use{(usages.Count > 1 ? "s" : string.Empty)}");

            foreach (XnlRule usage in usages.Take(MAX_USAGES))
            {
                sb.Append('\n').Append(Path.GetFileName(usage.Path)).Append('(').Append(usage.Line + 1).Append("): ").Append(usage.Selector);
            }

            if (usages.Count > MAX_USAGES)
            {
                sb.Append("\n…");
            }

            return sb.ToString();
        }

        public void Dispose()
        {
        }
    }
}
