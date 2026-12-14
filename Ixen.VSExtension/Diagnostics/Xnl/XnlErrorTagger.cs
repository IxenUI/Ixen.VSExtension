using Ixen.Core.Language.Base;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Adornments;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Diagnostics.Xnl
{
    internal sealed class XnlErrorTagger : ITagger<IErrorTag>
    {
        private const int DELAY = 400;

        private sealed class Result
        {
            internal ITextSnapshot Snapshot;
            internal IReadOnlyList<LanguageError> Errors;
        }

        private readonly ITextView _view;
        private readonly ITextBuffer _buffer;
        private readonly XnlCatalogs _catalogs;
        private readonly object _gate = new object();
        private CancellationTokenSource _pending;
        private Result _result;

        public event EventHandler<SnapshotSpanEventArgs> TagsChanged;

        internal XnlErrorTagger(ITextView view, ITextBuffer buffer, XnlCatalogs catalogs)
        {
            _view = view;
            _buffer = buffer;
            _catalogs = catalogs;

            _buffer.Changed += OnBufferChanged;
            _catalogs.Workspace.WorkspaceChanged += OnWorkspaceChanged;
            _view.Closed += OnViewClosed;

            Schedule(0);
        }

        public IEnumerable<ITagSpan<IErrorTag>> GetTags(NormalizedSnapshotSpanCollection spans)
        {
            Result result = _result;

            if (result == null || spans.Count == 0)
            {
                yield break;
            }

            ITextSnapshot target = spans[0].Snapshot;

            foreach (LanguageError error in result.Errors)
            {
                int start = Math.Min(error.Index, result.Snapshot.Length);
                int length = Math.Min(Math.Max(error.Length, 1), result.Snapshot.Length - start);

                if (length <= 0)
                {
                    continue;
                }

                SnapshotSpan span = new SnapshotSpan(result.Snapshot, start, length).TranslateTo(target, SpanTrackingMode.EdgeExclusive);

                if (!spans.IntersectsWith(new NormalizedSnapshotSpanCollection(span)))
                {
                    continue;
                }

                string type = error.Severity == LanguageErrorSeverity.Warning
                    ? PredefinedErrorTypeNames.Warning
                    : error.Code != null && error.Code.StartsWith("CS", StringComparison.Ordinal)
                        ? PredefinedErrorTypeNames.CompilerError
                        : PredefinedErrorTypeNames.SyntaxError;

                yield return new TagSpan<IErrorTag>(span, new ErrorTag(type, error.Code + ": " + error.Message));
            }
        }

        private void OnBufferChanged(object sender, TextContentChangedEventArgs e) => Schedule(DELAY);

        private void OnWorkspaceChanged(object sender, WorkspaceChangeEventArgs e)
        {
            Project project = _catalogs.ProjectFor(_buffer);

            if (project != null && (e.ProjectId == null || e.ProjectId == project.Id))
            {
                Schedule(DELAY);
            }
        }

        private void OnViewClosed(object sender, EventArgs e)
        {
            _buffer.Changed -= OnBufferChanged;
            _catalogs.Workspace.WorkspaceChanged -= OnWorkspaceChanged;
            _view.Closed -= OnViewClosed;

            lock (_gate)
            {
                _pending?.Cancel();
                _pending = null;
            }
        }

        private void Schedule(int delay)
        {
            CancellationToken token;

            lock (_gate)
            {
                _pending?.Cancel();
                _pending = new CancellationTokenSource();
                token = _pending.Token;
            }

            _ = Task.Run(() => RefreshAsync(delay, token));
        }

        private async Task RefreshAsync(int delay, CancellationToken token)
        {
            try
            {
                if (delay > 0)
                {
                    await Task.Delay(delay, token).ConfigureAwait(false);
                }

                ITextSnapshot snapshot = _buffer.CurrentSnapshot;
                Project project = _catalogs.ProjectFor(_buffer);
                RoslynXnlCatalog catalog = project == null ? null : await _catalogs.CompiledAsync(project, token).ConfigureAwait(false);
                ICollection<string> views = project == null ? new HashSet<string>() : XnlCatalogs.ViewsOf(project);

                token.ThrowIfCancellationRequested();

                List<LanguageError> errors = RoslynXnlDiagnostics.Check(catalog, XnlCatalogs.ViewNameOf(_buffer),
                    snapshot.GetText(), views);

                token.ThrowIfCancellationRequested();

                _result = new Result { Snapshot = snapshot, Errors = errors };

                ITextSnapshot current = _buffer.CurrentSnapshot;
                TagsChanged?.Invoke(this, new SnapshotSpanEventArgs(new SnapshotSpan(current, 0, current.Length)));
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception)
            {
            }
        }
    }
}
