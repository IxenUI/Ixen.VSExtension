using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using System.Collections.Generic;
using System.Linq;

namespace Ixen.VSExtension.SignatureHelp.Xnl
{
    internal sealed class XnlSignatureHelpSource : ISignatureHelpSource
    {
        private readonly ITextBuffer _buffer;
        private readonly XnlCatalogs _catalogs;

        internal XnlSignatureHelpSource(ITextBuffer buffer, XnlCatalogs catalogs)
        {
            _buffer = buffer;
            _catalogs = catalogs;
        }

        public void AugmentSignatureHelpSession(ISignatureHelpSession session, IList<ISignature> signatures)
        {
            ITextSnapshot snapshot = _buffer.CurrentSnapshot;
            int position = session.GetTriggerPoint(_buffer).GetPosition(snapshot);
            string content = snapshot.GetText();
            XnlCompletionContext located = XnlCompletions.Locate(content, position);

            if (located.Kind != XnlCompletionKind.Binding)
            {
                return;
            }

            XnlCall call = XnlExpressions.CallAt(located.Expression);
            Project project = call == null ? null : _catalogs.ProjectFor(_buffer);

            if (project == null)
            {
                return;
            }

            RoslynXnlCatalog catalog = ThreadHelper.JoinableTaskFactory.Run(() => _catalogs.CompiledAsync(project, default));

            if (catalog == null)
            {
                return;
            }

            IReadOnlyList<IMethodSymbol> methods = RoslynXnlBindings.MethodsOf(catalog, XnlCatalogs.ViewNameOf(_buffer), located, call);
            int open = position - located.Expression.Length + call.Open;
            ITrackingSpan applicableTo = snapshot.CreateTrackingSpan(new Span(open + 1, position - open - 1),
                SpanTrackingMode.EdgeInclusive);
            var created = new List<XnlSignature>();

            foreach (IMethodSymbol method in methods.OrderBy(m => m.Parameters.Length))
            {
                var signature = new XnlSignature(_buffer, applicableTo, method, call.Argument);

                created.Add(signature);
                signatures.Add(signature);
            }

            session.Dismissed += (sender, e) =>
            {
                foreach (XnlSignature signature in created)
                {
                    signature.Detach();
                }
            };
        }

        public ISignature GetBestMatch(ISignatureHelpSession session)
        {
            XnlSignature[] mine = session.Signatures.OfType<XnlSignature>().ToArray();

            if (mine.Length == 0)
            {
                return null;
            }

            ITextSnapshot snapshot = _buffer.CurrentSnapshot;
            XnlCall call = XnlExpressions.CallAt("f(" + mine[0].ApplicableToSpan.GetText(snapshot));
            int argument = call == null ? 0 : call.Argument;

            return mine.FirstOrDefault(s => s.Count > argument) ?? mine.Last();
        }

        public void Dispose()
        {
        }
    }
}
