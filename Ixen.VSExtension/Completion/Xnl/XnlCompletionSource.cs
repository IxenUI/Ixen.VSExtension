using Ixen.Core.Language.Xnl;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion.Data;
using Microsoft.VisualStudio.Text;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Completion.Xnl
{
    internal sealed class XnlCompletionSource : IAsyncCompletionSource
    {
        private readonly XnlCatalogs _catalogs;

        internal XnlCompletionSource(XnlCatalogs catalogs)
        {
            _catalogs = catalogs;
        }

        public CompletionStartData InitializeCompletion(CompletionTrigger trigger, SnapshotPoint triggerLocation, CancellationToken token)
        {
            if (!Triggers(trigger))
            {
                return CompletionStartData.DoesNotParticipateInCompletion;
            }

            ITextSnapshot snapshot = triggerLocation.Snapshot;
            XnlCompletionContext context = XnlCompletions.Locate(snapshot.GetText(), triggerLocation.Position);

            if (context.Kind == XnlCompletionKind.None)
            {
                return CompletionStartData.DoesNotParticipateInCompletion;
            }

            return new CompletionStartData(CompletionParticipation.ProvidesItems,
                new SnapshotSpan(snapshot, new Span(context.SpanStart, context.SpanLength)));
        }

        public async Task<CompletionContext> GetCompletionContextAsync(IAsyncCompletionSession session, CompletionTrigger trigger, SnapshotPoint triggerLocation, SnapshotSpan applicableToSpan, CancellationToken token)
        {
            XnlCompletionContext located = XnlCompletions.Locate(triggerLocation.Snapshot.GetText(), triggerLocation.Position);

            if (located.Kind == XnlCompletionKind.None)
            {
                return CompletionContext.Empty;
            }

            IXnlTypeCatalog catalog = await _catalogs.ForAsync(triggerLocation.Snapshot.TextBuffer, token).ConfigureAwait(false);
            XnlCompletionContext context = XnlCompletions.Fill(located, catalog);
            var items = ImmutableArray.CreateBuilder<CompletionItem>();

            foreach (string item in context.Items)
            {
                items.Add(new CompletionItem(item, this));
            }

            return new CompletionContext(items.ToImmutable());
        }

        public Task<object> GetDescriptionAsync(IAsyncCompletionSession session, CompletionItem item, CancellationToken token)
            => Task.FromResult<object>(item.DisplayText);

        private static bool Triggers(CompletionTrigger trigger)
        {
            switch (trigger.Reason)
            {
                case CompletionTriggerReason.Invoke:
                case CompletionTriggerReason.InvokeAndCommitIfUnique:
                case CompletionTriggerReason.Backspace:
                case CompletionTriggerReason.Deletion:
                    return true;

                case CompletionTriggerReason.Insertion:
                    return char.IsLetter(trigger.Character) || trigger.Character == '-'
                        || trigger.Character == '<' || trigger.Character == '"';

                default:
                    return false;
            }
        }
    }
}
