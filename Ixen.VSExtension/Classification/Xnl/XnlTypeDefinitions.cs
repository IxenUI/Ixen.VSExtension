using Ixen.Core.Language.Xnl;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xns
{
    internal class XnlTypeDefinitions
    {
        [Export]
        [Name(XnlInfos.ContentType)]
        [BaseDefinition("code")]
        public static ContentTypeDefinition XnlContentTypeDefinition;

        [Export]
        [FileExtension(XnlInfos.Extension)]
        [ContentType(XnlInfos.ContentType)]
        public static FileExtensionToContentTypeDefinition XnlFileExtensionDefinition;
    }
}
