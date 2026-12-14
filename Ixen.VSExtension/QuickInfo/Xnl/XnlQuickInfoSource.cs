using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.QuickInfo.Xnl
{
    internal sealed class XnlQuickInfoSource : IAsyncQuickInfoSource
    {
        private const int MAX_RULES = 6;

        private readonly ITextBuffer _buffer;
        private readonly XnlCatalogs _catalogs;

        internal XnlQuickInfoSource(ITextBuffer buffer, XnlCatalogs catalogs)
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
            XnlLocation location = XnlLocations.At(snapshot.GetText(), point.Value.Position);

            if (location.Kind == XnlLocationKind.None)
            {
                return null;
            }

            string text = await DescribeAsync(location, cancellationToken).ConfigureAwait(false);

            if (text == null)
            {
                return null;
            }

            ITrackingSpan span = snapshot.CreateTrackingSpan(location.SpanStart, location.SpanLength, SpanTrackingMode.EdgeInclusive);

            return new QuickInfoItem(span, text);
        }

        private async Task<string> DescribeAsync(XnlLocation location, CancellationToken token)
        {
            if (location.Kind == XnlLocationKind.ElementName || location.Kind == XnlLocationKind.ClassName)
            {
                Project project = _catalogs.ProjectFor(_buffer);

                if (project == null)
                {
                    return null;
                }

                IReadOnlyList<XnlRule> rules = await XnlRules.FindAsync(project.Solution, location, token).ConfigureAwait(false);

                return Rules(location, rules);
            }

            if (!(await _catalogs.ForAsync(_buffer, token).ConfigureAwait(false) is RoslynXnlCatalog catalog))
            {
                return null;
            }

            ISymbol symbol = RoslynXnlSymbols.At(catalog, XnlCatalogs.ViewNameOf(_buffer), location);

            return symbol == null ? null : RoslynXnlSymbols.Describe(symbol);
        }

        private static string Rules(XnlLocation location, IReadOnlyList<XnlRule> rules)
        {
            string what = location.Kind == XnlLocationKind.ClassName ? "class" : "element";

            if (rules.Count == 0)
            {
                return $"{what} {location.Name}: no rule in the solution's stylesheets";
            }

            var sb = new StringBuilder($"{what} {location.Name}: {rules.Count} rule{(rules.Count > 1 ? "s" : string.Empty)}");

            foreach (XnlRule rule in rules.Take(MAX_RULES))
            {
                string selector = rule.Selector.Split('\n')[0].Trim();

                sb.Append('\n').Append(Path.GetFileName(rule.Path)).Append('(').Append(rule.Line + 1).Append("): ").Append(selector);
            }

            if (rules.Count > MAX_RULES)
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
