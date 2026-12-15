using Ixen.Core.Language.Base;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Diagnostics
{
    [Export(typeof(IxenErrorList))]
    internal sealed class IxenErrorList
    {
        private readonly SVsServiceProvider _services;
        private ErrorListProvider _provider;

        [ImportingConstructor]
        public IxenErrorList(SVsServiceProvider services)
        {
            _services = services;
        }

        internal async Task PublishAsync(string path, ITextSnapshot snapshot, IReadOnlyList<LanguageError> errors)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            ErrorListProvider provider = Provider();

            provider.SuspendRefresh();

            try
            {
                Remove(provider, path);

                foreach (LanguageError error in errors.Where(e => !IsCompilerError(e)))
                {
                    ITextSnapshotLine line = snapshot.GetLineFromPosition(Math.Min(error.Index, snapshot.Length));
                    var task = new ErrorTask
                    {
                        Category = TaskCategory.CodeSense,
                        ErrorCategory = error.Severity == LanguageErrorSeverity.Warning
                            ? TaskErrorCategory.Warning
                            : TaskErrorCategory.Error,
                        Text = error.Code + ": " + error.Message,
                        Document = path,
                        Line = line.LineNumber,
                        Column = Math.Min(error.Index, snapshot.Length) - line.Start.Position
                    };

                    task.Navigate += (sender, e) => provider.Navigate(task, VSConstants.LOGVIEWID_Code);
                    provider.Tasks.Add(task);
                }
            }
            finally
            {
                provider.ResumeRefresh();
            }
        }

        internal async Task ClearAsync(string path)
        {
            if (string.IsNullOrEmpty(path) || _provider == null)
            {
                return;
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            Remove(_provider, path);
        }

        internal static bool IsCompilerError(LanguageError error)
            => error.Code != null && error.Code.StartsWith(LanguageErrorTagger.COMPILER_PREFIX, StringComparison.Ordinal);

        private ErrorListProvider Provider()
        {
            if (_provider == null)
            {
                _provider = new ErrorListProvider(_services) { ProviderName = "Ixen" };
            }

            return _provider;
        }

        private static void Remove(ErrorListProvider provider, string path)
        {
            foreach (TaskListItem task in provider.Tasks.Cast<TaskListItem>()
                .Where(t => string.Equals(t.Document, path, StringComparison.OrdinalIgnoreCase)).ToList())
            {
                provider.Tasks.Remove(task);
            }
        }
    }
}
