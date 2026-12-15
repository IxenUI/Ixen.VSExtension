using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.VisualStudio.Commanding;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor.Commanding.Commands;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Rename.Xnl
{
    [Export(typeof(ICommandHandler))]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    [Name("Xnl rename")]
    internal sealed class XnlRenameCommandHandler : ICommandHandler<RenameCommandArgs>
    {
        private readonly XnlCatalogs _catalogs;

        [ImportingConstructor]
        public XnlRenameCommandHandler(XnlCatalogs catalogs)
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

            string viewName = XnlCatalogs.ViewNameOf(args.SubjectBuffer);
            int position = caret.Value.Position;

            return XnlRenamer.Run(_catalogs, args.SubjectBuffer,
                (catalog, content) => RoslynXnlRename.InView(catalog, viewName, content, XnlLocations.At(content, position)),
                executionContext.OperationContext.UserCancellationToken);
        }
    }
}
