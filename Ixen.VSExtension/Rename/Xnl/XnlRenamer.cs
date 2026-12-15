using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Rename.Xnl
{
    internal static class XnlRenamer
    {
        private const string TITLE = "Ixen rename";

        internal static bool Run(XnlCatalogs catalogs, ITextBuffer buffer,
            Func<RoslynXnlCatalog, string, XnlRenameTarget> targetOf, CancellationToken token)
        {
            return ThreadHelper.JoinableTaskFactory.Run(async () =>
            {
                Project project = catalogs.ProjectFor(buffer);

                if (project == null)
                {
                    return false;
                }

                RoslynXnlCatalog catalog = await catalogs.CompiledAsync(project, token);
                string content = buffer.CurrentSnapshot.GetText();
                XnlRenameTarget target = targetOf(catalog, content);

                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

                if (target.Refusal != null)
                {
                    Tell(target.Refusal);
                    return true;
                }

                string name = RenameDialog.Ask(target.Description, target.Name, n => RoslynXnlRename.IsValid(target, n));

                if (name == null)
                {
                    return true;
                }

                Solution solution = catalogs.Workspace.CurrentSolution;
                TextDocument origin = OriginOf(solution, buffer);
                Solution renamed = await Task.Run(() => RoslynXnlRename.ApplyAsync(solution, origin, target, name,
                    (p, t) => catalogs.CompiledAsync(p, t), token), token);

                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

                if (renamed == null || !catalogs.Workspace.TryApplyChanges(renamed))
                {
                    Tell($"'{target.Name}' could not be renamed: the solution changed meanwhile, or a file is read-only.");
                }

                return true;
            });
        }

        private static TextDocument OriginOf(Solution solution, ITextBuffer buffer)
        {
            if (!buffer.Properties.TryGetProperty(typeof(ITextDocument), out ITextDocument document))
            {
                return null;
            }

            DocumentId id = solution.GetDocumentIdsWithFilePath(document.FilePath).FirstOrDefault();

            return id == null ? null : solution.GetAdditionalDocument(id);
        }

        private static void Tell(string message)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            VsShellUtilities.ShowMessageBox(ServiceProvider.GlobalProvider, message, TITLE, OLEMSGICON.OLEMSGICON_INFO,
                OLEMSGBUTTON.OLEMSGBUTTON_OK, OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
        }
    }
}
