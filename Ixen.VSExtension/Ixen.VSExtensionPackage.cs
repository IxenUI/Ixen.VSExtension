using Microsoft.VisualStudio.Shell;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using Task = System.Threading.Tasks.Task;

namespace Ixen.VSExtension
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [Guid(PACKAGE_GUID_STRING)]
    public sealed class IxenVSExtensionPackage : AsyncPackage
    {
        public const string PACKAGE_GUID_STRING = "bc8b3bed-c42f-4e13-b88b-20f0b4d31c73";

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        }
    }
}
