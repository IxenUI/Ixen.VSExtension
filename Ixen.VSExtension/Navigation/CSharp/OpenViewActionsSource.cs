using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Navigation.CSharp
{
    internal sealed class OpenViewActionsSource : ISuggestedActionsSource
    {
        private const string VIEW_EXTENSION = ".xnl";

        private readonly ITextBuffer _buffer;
        private readonly XnlCatalogs _catalogs;

        public event EventHandler<EventArgs> SuggestedActionsChanged;

        internal OpenViewActionsSource(ITextBuffer buffer, XnlCatalogs catalogs)
        {
            _buffer = buffer;
            _catalogs = catalogs;
        }

        public async Task<bool> HasSuggestedActionsAsync(ISuggestedActionCategorySet requestedActionCategories,
            SnapshotSpan range, CancellationToken cancellationToken)
            => await ViewPathAsync(range, cancellationToken).ConfigureAwait(false) != null;

        public IEnumerable<SuggestedActionSet> GetSuggestedActions(ISuggestedActionCategorySet requestedActionCategories,
            SnapshotSpan range, CancellationToken cancellationToken)
        {
            string path = ThreadHelper.JoinableTaskFactory.Run(() => ViewPathAsync(range, cancellationToken));

            if (path == null)
            {
                return Enumerable.Empty<SuggestedActionSet>();
            }

            return new[]
            {
                new SuggestedActionSet(PredefinedSuggestedActionCategoryNames.Any, new ISuggestedAction[] { new OpenViewAction(path) })
            };
        }

        public bool TryGetTelemetryId(out Guid telemetryId)
        {
            telemetryId = Guid.Empty;
            return false;
        }

        public void Dispose()
        {
        }

        private async Task<string> ViewPathAsync(SnapshotSpan range, CancellationToken token)
        {
            if (!_buffer.Properties.TryGetProperty(typeof(ITextDocument), out ITextDocument textDocument)
                || string.IsNullOrEmpty(textDocument.FilePath))
            {
                return null;
            }

            Solution solution = _catalogs.Workspace.CurrentSolution;
            DocumentId id = solution.GetDocumentIdsWithFilePath(textDocument.FilePath).FirstOrDefault();
            Document document = id == null ? null : solution.GetDocument(id);

            if (document == null)
            {
                return null;
            }

            SyntaxNode root = await document.GetSyntaxRootAsync(token).ConfigureAwait(false);

            if (root == null || range.Start.Position > root.FullSpan.End)
            {
                return null;
            }

            int position = range.Start.Position;
            ClassDeclarationSyntax declaration = root.FindToken(position).Parent?.FirstAncestorOrSelf<ClassDeclarationSyntax>();

            if (declaration == null
                || !(declaration.Identifier.Span.Contains(position) || declaration.Identifier.Span.End == position
                    || (declaration.BaseList != null && declaration.BaseList.Span.Contains(position))))
            {
                return null;
            }

            SemanticModel semantic = await document.GetSemanticModelAsync(token).ConfigureAwait(false);
            string view = semantic?.GetDeclaredSymbol(declaration, token) is INamedTypeSymbol type
                ? RoslynXnlCatalog.ViewNameOf(type)
                : null;

            return view == null ? null : Find(solution, document.Project, view);
        }

        private static string Find(Solution solution, Project own, string view)
        {
            IEnumerable<Project> projects = new[] { own }.Concat(solution.Projects.Where(p => p.Id != own.Id));

            foreach (Project project in projects)
            {
                foreach (TextDocument document in project.AdditionalDocuments)
                {
                    if (document.FilePath != null
                        && document.FilePath.EndsWith(VIEW_EXTENSION, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(Path.GetFileNameWithoutExtension(document.FilePath), view, StringComparison.Ordinal))
                    {
                        return document.FilePath;
                    }
                }
            }

            return null;
        }
    }
}
