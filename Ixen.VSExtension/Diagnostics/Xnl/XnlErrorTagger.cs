using Ixen.Core.Language.Base;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Diagnostics.Xnl
{
    internal sealed class XnlErrorTagger : LanguageErrorTagger
    {
        private readonly XnlCatalogs _catalogs;

        internal XnlErrorTagger(ITextView view, ITextBuffer buffer, XnlCatalogs catalogs, IxenErrorList errorList)
            : base(view, buffer, errorList)
        {
            _catalogs = catalogs;
            _catalogs.Workspace.WorkspaceChanged += OnWorkspaceChanged;

            Schedule(0);
        }

        protected override async Task<IReadOnlyList<LanguageError>> DiagnoseAsync(ITextSnapshot snapshot, CancellationToken token)
        {
            Project project = _catalogs.ProjectFor(Buffer);
            RoslynXnlCatalog catalog = project == null ? null : await _catalogs.CompiledAsync(project, token).ConfigureAwait(false);
            ICollection<string> views = project == null ? new HashSet<string>() : XnlCatalogs.ViewsOf(project);

            token.ThrowIfCancellationRequested();

            return RoslynXnlDiagnostics.Check(catalog, XnlCatalogs.ViewNameOf(Buffer), snapshot.GetText(), views);
        }

        protected override void Detach() => _catalogs.Workspace.WorkspaceChanged -= OnWorkspaceChanged;

        private void OnWorkspaceChanged(object sender, WorkspaceChangeEventArgs e)
        {
            Project project = _catalogs.ProjectFor(Buffer);

            if (project != null && (e.ProjectId == null || e.ProjectId == project.Id))
            {
                Schedule(DELAY);
            }
        }
    }
}
