using Microsoft.VisualStudio.Imaging.Interop;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Diagnostics.Xnl
{
    internal sealed class XnlReplaceAction : ISuggestedAction
    {
        private readonly ITrackingSpan _span;
        private readonly string _replacement;

        internal XnlReplaceAction(ITrackingSpan span, string replacement)
        {
            _span = span;
            _replacement = replacement;
        }

        public string DisplayText => $"Change to '{_replacement}'";

        public ImageMoniker IconMoniker => default(ImageMoniker);

        public string IconAutomationText => null;

        public string InputGestureText => null;

        public bool HasActionSets => false;

        public bool HasPreview => false;

        public Task<IEnumerable<SuggestedActionSet>> GetActionSetsAsync(CancellationToken cancellationToken)
            => Task.FromResult<IEnumerable<SuggestedActionSet>>(null);

        public Task<object> GetPreviewAsync(CancellationToken cancellationToken) => Task.FromResult<object>(null);

        public void Invoke(CancellationToken cancellationToken)
        {
            ITextBuffer buffer = _span.TextBuffer;

            buffer.Replace(_span.GetSpan(buffer.CurrentSnapshot), _replacement);
        }

        public bool TryGetTelemetryId(out Guid telemetryId)
        {
            telemetryId = Guid.Empty;
            return false;
        }

        public void Dispose()
        {
        }
    }
}
