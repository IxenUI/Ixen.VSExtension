using Ixen.Core.Language.Xns;
using Ixen.Core.Visual.Styles;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion.Data;
using Microsoft.VisualStudio.Text;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Completion.Xns
{
    internal sealed class XnsCompletionSource : IAsyncCompletionSource
    {
        public CompletionStartData InitializeCompletion(CompletionTrigger trigger, SnapshotPoint triggerLocation, CancellationToken token)
        {
            if (!Triggers(trigger))
            {
                return CompletionStartData.DoesNotParticipateInCompletion;
            }

            ITextSnapshot snapshot = triggerLocation.Snapshot;
            XnsCompletionContext context = XnsCompletions.At(snapshot.GetText(), triggerLocation.Position);

            if (context.Kind == XnsCompletionKind.None)
            {
                return CompletionStartData.DoesNotParticipateInCompletion;
            }

            return new CompletionStartData(CompletionParticipation.ProvidesItems,
                new SnapshotSpan(snapshot, new Span(context.SpanStart, context.SpanLength)));
        }

        public Task<CompletionContext> GetCompletionContextAsync(IAsyncCompletionSession session, CompletionTrigger trigger, SnapshotPoint triggerLocation, SnapshotSpan applicableToSpan, CancellationToken token)
        {
            XnsCompletionContext context = XnsCompletions.At(triggerLocation.Snapshot.GetText(), triggerLocation.Position);
            var items = ImmutableArray.CreateBuilder<CompletionItem>();

            foreach (string item in context.Items)
            {
                items.Add(new CompletionItem(item, this));
            }

            return Task.FromResult(new CompletionContext(items.ToImmutable()));
        }

        public Task<object> GetDescriptionAsync(IAsyncCompletionSession session, CompletionItem item, CancellationToken token)
            => Task.FromResult<object>(Describe(item.DisplayText));

        private static bool Triggers(CompletionTrigger trigger)
        {
            switch (trigger.Reason)
            {
                case CompletionTriggerReason.Invoke:
                case CompletionTriggerReason.InvokeAndCommitIfUnique:
                    return true;

                case CompletionTriggerReason.Insertion:
                    return char.IsLetter(trigger.Character) || trigger.Character == '-' || trigger.Character == ':';

                case CompletionTriggerReason.Backspace:
                case CompletionTriggerReason.Deletion:
                    return true;

                default:
                    return false;
            }
        }

        private static string Describe(string name)
        {
            StyleDefinition definition = StyleDefinitions.Find(name);

            if (definition == null)
            {
                return name;
            }

            return definition.Values.Count == 0
                ? definition.Name
                : $"{definition.Name}: {string.Join(" | ", definition.Values)}";
        }
    }
}
