using Ixen.Core.Language.Xns;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xns
{
    internal class XnsTypeDefinitions
    {
        [Export]
        [Name(XnsInfos.CONTENT_TYPE)]
        [BaseDefinition("code")]
        public static ContentTypeDefinition XnsContentTypeDefinition;

        [Export]
        [FileExtension(XnsInfos.EXTENSION)]
        [ContentType(XnsInfos.CONTENT_TYPE)]
        public static FileExtensionToContentTypeDefinition XnsFileExtensionDefinition;
    }
}
