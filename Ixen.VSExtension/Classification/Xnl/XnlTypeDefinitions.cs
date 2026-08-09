using Ixen.Core.Language.Xnl;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xns
{
    internal class XnlTypeDefinitions
    {
        [Export]
        [Name(XnlInfos.CONTENT_TYPE)]
        [BaseDefinition("code")]
        public static ContentTypeDefinition XnlContentTypeDefinition;

        [Export]
        [FileExtension(XnlInfos.EXTENSION)]
        [ContentType(XnlInfos.CONTENT_TYPE)]
        public static FileExtensionToContentTypeDefinition XnlFileExtensionDefinition;
    }
}
