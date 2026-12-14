using Ixen.Core.Language.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.LanguageServices;
using Microsoft.VisualStudio.Text;
using System.Collections.Concurrent;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Completion.Xnl
{
    [Export(typeof(XnlCatalogs))]
    internal sealed class XnlCatalogs
    {
        private sealed class Known
        {
            internal Compilation Compilation;
            internal IXnlTypeCatalog Catalog;
        }

        private readonly VisualStudioWorkspace _workspace;
        private readonly ConcurrentDictionary<ProjectId, Known> _known = new ConcurrentDictionary<ProjectId, Known>();

        [ImportingConstructor]
        public XnlCatalogs(VisualStudioWorkspace workspace)
        {
            _workspace = workspace;
        }

        internal async Task<IXnlTypeCatalog> ForAsync(ITextBuffer buffer, CancellationToken token)
        {
            Project project = ProjectOf(buffer);

            if (project == null)
            {
                return XnlTypes.Catalog;
            }

            if (project.TryGetCompilation(out Compilation ready))
            {
                return Remember(project.Id, ready);
            }

            if (_known.TryGetValue(project.Id, out Known known))
            {
                _ = RefreshAsync(project);
                return known.Catalog;
            }

            Compilation compilation = await project.GetCompilationAsync(token).ConfigureAwait(false);

            return compilation == null ? XnlTypes.Catalog : Remember(project.Id, compilation);
        }

        private async Task RefreshAsync(Project project)
        {
            Compilation compilation = await project.GetCompilationAsync().ConfigureAwait(false);

            if (compilation != null)
            {
                Remember(project.Id, compilation);
            }
        }

        private IXnlTypeCatalog Remember(ProjectId id, Compilation compilation)
        {
            if (_known.TryGetValue(id, out Known known) && ReferenceEquals(known.Compilation, compilation))
            {
                return known.Catalog;
            }

            IXnlTypeCatalog catalog = (IXnlTypeCatalog)RoslynXnlCatalog.For(compilation) ?? XnlTypes.Catalog;

            _known[id] = new Known { Compilation = compilation, Catalog = catalog };
            return catalog;
        }

        internal VisualStudioWorkspace Workspace => _workspace;

        internal Project ProjectFor(ITextBuffer buffer) => ProjectOf(buffer);

        internal static string ViewNameOf(ITextBuffer buffer)
            => buffer.Properties.TryGetProperty(typeof(ITextDocument), out ITextDocument document)
                && !string.IsNullOrEmpty(document.FilePath)
                ? Path.GetFileNameWithoutExtension(document.FilePath)
                : null;

        private Project ProjectOf(ITextBuffer buffer)
        {
            if (!buffer.Properties.TryGetProperty(typeof(ITextDocument), out ITextDocument document)
                || string.IsNullOrEmpty(document.FilePath))
            {
                return null;
            }

            Solution solution = _workspace.CurrentSolution;
            DocumentId id = solution.GetDocumentIdsWithFilePath(document.FilePath).FirstOrDefault();

            return id == null ? null : solution.GetProject(id.ProjectId);
        }
    }
}
