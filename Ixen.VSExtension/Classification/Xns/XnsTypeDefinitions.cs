using Ixen.Core.Language.Xns;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xns
{
    internal class XnsTypeDefinitions
    {
        [Export]
        [Name(XnsInfos.ContentType)]
        [BaseDefinition("code")]
        public static ContentTypeDefinition XnsContentTypeDefinition;

        [Export]
        [FileExtension(XnsInfos.Extension)]
        [ContentType(XnsInfos.ContentType)]
        public static FileExtensionToContentTypeDefinition XnsFileExtensionDefinition;
    }
}
