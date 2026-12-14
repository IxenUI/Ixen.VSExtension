using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.TextManager.Interop;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Navigation
{
    internal static class DocumentOpener
    {
        internal static async Task<bool> OpenAsync(string path, int line, int column, CancellationToken token)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

            VsShellUtilities.OpenDocument(ServiceProvider.GlobalProvider, path, VSConstants.LOGVIEWID.TextView_guid,
                out IVsUIHierarchy _, out uint _, out IVsWindowFrame frame, out IVsTextView textView);

            if (textView == null)
            {
                return false;
            }

            textView.SetCaretPos(line, column);
            textView.CenterLines(line, 1);
            frame?.Show();
            return true;
        }
    }
}
