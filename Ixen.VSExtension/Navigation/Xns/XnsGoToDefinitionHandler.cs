using Ixen.Core.Language.Xnl;
using Ixen.Core.Language.Xns;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.VisualStudio.Commanding;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor.Commanding.Commands;
using Microsoft.VisualStudio.Utilities;
using System.Collections.Generic;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Navigation.Xns
{
    [Export(typeof(ICommandHandler))]
    [ContentType(XnsInfos.CONTENT_TYPE)]
    [Name("Xns go to usage")]
    internal sealed class XnsGoToDefinitionHandler : ICommandHandler<GoToDefinitionCommandArgs>
    {
        private readonly XnlCatalogs _catalogs;
        private string _lastKey;
        private int _lastIndex;

        [ImportingConstructor]
        public XnsGoToDefinitionHandler(XnlCatalogs catalogs)
        {
            _catalogs = catalogs;
        }

        public string DisplayName => "Ixen go to usage";

        public CommandState GetCommandState(GoToDefinitionCommandArgs args) => CommandState.Available;

        public bool ExecuteCommand(GoToDefinitionCommandArgs args, CommandExecutionContext executionContext)
        {
            SnapshotPoint? caret = args.TextView.Caret.Position.Point.GetPoint(args.SubjectBuffer, PositionAffinity.Successor);

            if (caret == null)
            {
                return false;
            }

            XnlLocation selector = XnlUsages.SelectorAt(caret.Value.Snapshot.GetText(), caret.Value.Position);

            if (selector.Kind == XnlLocationKind.None)
            {
                return false;
            }

            return ThreadHelper.JoinableTaskFactory.Run(async () =>
            {
                var token = executionContext.OperationContext.UserCancellationToken;
                IReadOnlyList<XnlRule> usages = await XnlRules.UsagesAsync(_catalogs.Workspace.CurrentSolution, selector, token);

                if (usages.Count == 0)
                {
                    return false;
                }

                string key = selector.Kind + ":" + selector.Name;

                _lastIndex = key == _lastKey ? (_lastIndex + 1) % usages.Count : 0;
                _lastKey = key;

                XnlRule usage = usages[_lastIndex];

                return await DocumentOpener.OpenAsync(usage.Path, usage.Line, usage.Column, token);
            });
        }
    }
}
