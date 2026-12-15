using Ixen.Core.Language.Xnl;
using Ixen.Core.Language.Xns;
using Ixen.VSExtension.Completion.Xnl;
using Ixen.VSExtension.Rename.Xnl;
using Microsoft.VisualStudio.Commanding;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor.Commanding.Commands;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Rename.Xns
{
    [Export(typeof(ICommandHandler))]
    [ContentType(XnsInfos.CONTENT_TYPE)]
    [Name("Xns rename")]
    internal sealed class XnsRenameCommandHandler : ICommandHandler<RenameCommandArgs>
    {
        private readonly XnlCatalogs _catalogs;

        [ImportingConstructor]
        public XnsRenameCommandHandler(XnlCatalogs catalogs)
        {
            _catalogs = catalogs;
        }

        public string DisplayName => "Ixen rename";

        public CommandState GetCommandState(RenameCommandArgs args) => CommandState.Available;

        public bool ExecuteCommand(RenameCommandArgs args, CommandExecutionContext executionContext)
        {
            SnapshotPoint? caret = args.TextView.Caret.Position.Point.GetPoint(args.SubjectBuffer, PositionAffinity.Successor);

            if (caret == null)
            {
                return false;
            }

            ThreadHelper.ThrowIfNotOnUIThread();

            int position = caret.Value.Position;

            return XnlRenamer.Run(_catalogs, args.SubjectBuffer,
                (catalog, content) => RoslynXnlRename.InSheet(catalog, XnlUsages.SelectorAt(content, position)),
                executionContext.OperationContext.UserCancellationToken);
        }
    }
}
