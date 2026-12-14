using Ixen.Core.Language.Base;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Adornments;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Diagnostics
{
    internal abstract class LanguageErrorTagger : ITagger<IErrorTag>
    {
        protected const int DELAY = 400;

        private const string COMPILER_PREFIX = "CS";

        internal sealed class Result
        {
            internal ITextSnapshot Snapshot;
            internal IReadOnlyList<LanguageError> Errors;
        }

        internal Result Current => _result;

        private readonly ITextView _view;
        private readonly IxenErrorList _errorList;
        private readonly string _path;
        private readonly object _gate = new object();
        private CancellationTokenSource _pending;
        private Result _result;

        public event EventHandler<SnapshotSpanEventArgs> TagsChanged;

        protected LanguageErrorTagger(ITextView view, ITextBuffer buffer, IxenErrorList errorList)
        {
            _view = view;
            _errorList = errorList;
            Buffer = buffer;
            _path = buffer.Properties.TryGetProperty(typeof(ITextDocument), out ITextDocument document) ? document.FilePath : null;

            Buffer.Changed += OnBufferChanged;
            _view.Closed += OnViewClosed;
        }

        protected ITextBuffer Buffer { get; }

        protected abstract Task<IReadOnlyList<LanguageError>> DiagnoseAsync(ITextSnapshot snapshot, CancellationToken token);

        protected virtual void Detach()
        {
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
                    : error.Code != null && error.Code.StartsWith(COMPILER_PREFIX, StringComparison.Ordinal)
                        ? PredefinedErrorTypeNames.CompilerError
                        : PredefinedErrorTypeNames.SyntaxError;

                yield return new TagSpan<IErrorTag>(span, new ErrorTag(type, error.Code + ": " + error.Message));
            }
        }

        protected void Schedule(int delay)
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

        private void OnBufferChanged(object sender, TextContentChangedEventArgs e) => Schedule(DELAY);

        private void OnViewClosed(object sender, EventArgs e)
        {
            Buffer.Changed -= OnBufferChanged;
            _view.Closed -= OnViewClosed;
            Detach();

            lock (_gate)
            {
                _pending?.Cancel();
                _pending = null;
            }

            if (_errorList != null)
            {
                _ = _errorList.ClearAsync(_path);
            }
        }

        private async Task RefreshAsync(int delay, CancellationToken token)
        {
            try
            {
                if (delay > 0)
                {
                    await Task.Delay(delay, token).ConfigureAwait(false);
                }

                ITextSnapshot snapshot = Buffer.CurrentSnapshot;
                IReadOnlyList<LanguageError> errors = await DiagnoseAsync(snapshot, token).ConfigureAwait(false);

                token.ThrowIfCancellationRequested();

                _result = new Result { Snapshot = snapshot, Errors = errors };

                ITextSnapshot current = Buffer.CurrentSnapshot;
                TagsChanged?.Invoke(this, new SnapshotSpanEventArgs(new SnapshotSpan(current, 0, current.Length)));

                if (_errorList != null)
                {
                    await _errorList.PublishAsync(_path, snapshot, errors).ConfigureAwait(false);
                }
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
