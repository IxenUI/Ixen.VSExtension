using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Commanding;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Editor.Commanding.Commands;
using Microsoft.VisualStudio.TextManager.Interop;
using Microsoft.VisualStudio.Utilities;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Navigation.Xnl
{
    [Export(typeof(ICommandHandler))]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    [Name("Xnl go to definition")]
    internal sealed class XnlGoToDefinitionHandler : ICommandHandler<GoToDefinitionCommandArgs>
    {
        private readonly XnlCatalogs _catalogs;

        [ImportingConstructor]
        public XnlGoToDefinitionHandler(XnlCatalogs catalogs)
        {
            _catalogs = catalogs;
        }

        public string DisplayName => "Ixen go to definition";

        public CommandState GetCommandState(GoToDefinitionCommandArgs args) => CommandState.Available;

        public bool ExecuteCommand(GoToDefinitionCommandArgs args, CommandExecutionContext executionContext)
        {
            ITextBuffer buffer = args.SubjectBuffer;
            SnapshotPoint? caret = args.TextView.Caret.Position.Point.GetPoint(buffer, PositionAffinity.Successor);

            if (caret == null)
            {
                return false;
            }

            string content = caret.Value.Snapshot.GetText();
            XnlLocation location = XnlLocations.At(content, caret.Value.Position);

            if (location.Kind == XnlLocationKind.None)
            {
                return false;
            }

            CancellationToken token = executionContext.OperationContext.UserCancellationToken;

            return ThreadHelper.JoinableTaskFactory.Run(() => GoAsync(args.TextView, buffer, content, location, token));
        }

        private async Task<bool> GoAsync(ITextView view, ITextBuffer buffer, string content, XnlLocation location,
            CancellationToken token)
        {
            Project project = _catalogs.ProjectFor(buffer);

            if (project == null)
            {
                return false;
            }

            if (location.Kind == XnlLocationKind.ElementName || location.Kind == XnlLocationKind.ClassName)
            {
                return await OpenRuleAsync(project, location, token);
            }

            if (!(await _catalogs.ForAsync(buffer, token) is RoslynXnlCatalog catalog))
            {
                return false;
            }

            ISymbol symbol = RoslynXnlSymbols.At(catalog, XnlCatalogs.ViewNameOf(buffer), location);

            if (symbol == null)
            {
                return location.Kind == XnlLocationKind.ElementType && await OpenRuleAsync(project, location, token);
            }

            if (symbol.Kind == SymbolKind.Local || symbol.Kind == SymbolKind.RangeVariable)
            {
                int declaration = XnlLocations.DeclarationOf(content, symbol.Name, location.SpanStart);

                if (declaration < 0)
                {
                    return false;
                }

                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

                var point = new SnapshotPoint(view.TextSnapshot, declaration);

                view.Caret.MoveTo(point);
                view.ViewScroller.EnsureSpanVisible(new SnapshotSpan(point, symbol.Name.Length));
                return true;
            }

            if (symbol.Kind == SymbolKind.Parameter)
            {
                symbol = catalog.MemberOf(location.Binding.TypeName, location.Binding.PropertyName);

                if (symbol == null)
                {
                    return false;
                }
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

            return await _catalogs.Workspace.TryGoToDefinitionAsync(symbol, project, token);
        }

        private static async Task<bool> OpenRuleAsync(Project project, XnlLocation location, CancellationToken token)
        {
            IReadOnlyList<XnlRule> rules = await XnlRules.FindAsync(project.Solution, location, token);

            if (rules.Count == 0)
            {
                return false;
            }

            XnlRule rule = rules[0];

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

            VsShellUtilities.OpenDocument(ServiceProvider.GlobalProvider, rule.Path, VSConstants.LOGVIEWID.TextView_guid,
                out IVsUIHierarchy _, out uint _, out IVsWindowFrame frame, out IVsTextView textView);

            if (textView == null)
            {
                return false;
            }

            textView.SetCaretPos(rule.Line, rule.Column);
            textView.CenterLines(rule.Line, 1);
            frame?.Show();
            return true;
        }
    }
}
