using Ixen.Core.Language.Base;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Diagnostics.Xnl
{
    internal sealed class XnlSuggestedActionsSource : ISuggestedActionsSource
    {
        private readonly ITextView _view;
        private readonly ITextBuffer _buffer;
        private readonly XnlCatalogs _catalogs;
        private readonly object _gate = new object();
        private XnlErrorTagger _tagger;
        private ITextSnapshot _lastSnapshot;
        private Span _lastRange;
        private IReadOnlyList<ISuggestedAction> _lastActions;

        public event EventHandler<EventArgs> SuggestedActionsChanged;

        internal XnlSuggestedActionsSource(ITextView view, ITextBuffer buffer, XnlCatalogs catalogs)
        {
            _view = view;
            _buffer = buffer;
            _catalogs = catalogs;
        }

        public async Task<bool> HasSuggestedActionsAsync(ISuggestedActionCategorySet requestedActionCategories,
            SnapshotSpan range, CancellationToken cancellationToken)
            => (await ActionsAsync(range, cancellationToken).ConfigureAwait(false)).Count > 0;

        public IEnumerable<SuggestedActionSet> GetSuggestedActions(ISuggestedActionCategorySet requestedActionCategories,
            SnapshotSpan range, CancellationToken cancellationToken)
        {
            IReadOnlyList<ISuggestedAction> actions = ThreadHelper.JoinableTaskFactory.Run(() => ActionsAsync(range, cancellationToken));

            if (actions.Count == 0)
            {
                return Enumerable.Empty<SuggestedActionSet>();
            }

            return new[]
            {
                new SuggestedActionSet(PredefinedSuggestedActionCategoryNames.ErrorFix, actions, null,
                    SuggestedActionSetPriority.High)
            };
        }

        public bool TryGetTelemetryId(out Guid telemetryId)
        {
            telemetryId = Guid.Empty;
            return false;
        }

        public void Dispose()
        {
            if (_tagger != null)
            {
                _tagger.TagsChanged -= OnTagsChanged;
            }
        }

        private async Task<IReadOnlyList<ISuggestedAction>> ActionsAsync(SnapshotSpan range, CancellationToken token)
        {
            lock (_gate)
            {
                if (_lastActions != null && _lastSnapshot == range.Snapshot && _lastRange == range.Span)
                {
                    return _lastActions;
                }
            }

            XnlErrorTagger tagger = Tagger();
            LanguageErrorTagger.Result result = tagger?.Current;

            if (result == null)
            {
                return new ISuggestedAction[0];
            }

            var actions = new List<ISuggestedAction>();
            Project project = _catalogs.ProjectFor(_buffer);
            RoslynXnlCatalog catalog = project == null ? null : await _catalogs.CompiledAsync(project, token).ConfigureAwait(false);

            if (catalog != null)
            {
                string content = result.Snapshot.GetText();
                ICollection<string> views = XnlCatalogs.ViewsOf(project);
                string viewName = XnlCatalogs.ViewNameOf(_buffer);

                foreach (LanguageError error in result.Errors)
                {
                    if (error.Length <= 0 || error.Index + error.Length > result.Snapshot.Length)
                    {
                        continue;
                    }

                    SnapshotSpan span = new SnapshotSpan(result.Snapshot, error.Index, error.Length)
                        .TranslateTo(range.Snapshot, SpanTrackingMode.EdgeExclusive);

                    if (!span.IntersectsWith(range) && !span.Contains(range.Start) && span.End != range.Start)
                    {
                        continue;
                    }

                    ITrackingSpan tracking = range.Snapshot.CreateTrackingSpan(span, SpanTrackingMode.EdgeExclusive);

                    foreach (string fix in RoslynXnlFixes.For(catalog, viewName, content, error, views))
                    {
                        actions.Add(new XnlReplaceAction(tracking, fix));
                    }
                }
            }

            lock (_gate)
            {
                _lastSnapshot = range.Snapshot;
                _lastRange = range.Span;
                _lastActions = actions;
            }

            return actions;
        }

        private XnlErrorTagger Tagger()
        {
            if (_tagger == null && _view.Properties.TryGetProperty(typeof(XnlErrorTagger), out XnlErrorTagger tagger))
            {
                _tagger = tagger;
                _tagger.TagsChanged += OnTagsChanged;
            }

            return _tagger;
        }

        private void OnTagsChanged(object sender, SnapshotSpanEventArgs e)
        {
            lock (_gate)
            {
                _lastActions = null;
            }

            SuggestedActionsChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
