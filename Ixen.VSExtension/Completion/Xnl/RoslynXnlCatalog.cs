using Ixen.Core.Language.Xnl;
using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ixen.VSExtension.Completion.Xnl
{
    internal sealed class RoslynXnlCatalog : IXnlTypeCatalog
    {
        private const string CORE_ASSEMBLY = "Ixen.Core";
        private const string VISUAL_ELEMENT_METADATA_NAME = "Ixen.Core.Visual.VisualElement";
        private const string COMPONENT_METADATA_NAME = "Ixen.Core.Components.Component";

        private static readonly string[] PREFERRED_NAMESPACES =
        {
            "Ixen.Core.Visual", "Ixen.Core", "Ixen.Views", "Ixen.Core.Visual.Shapes"
        };

        private readonly Compilation _compilation;
        private readonly INamedTypeSymbol _visualElement;
        private readonly INamedTypeSymbol _component;
        private readonly Lazy<Dictionary<string, INamedTypeSymbol>> _types;
        private readonly Lazy<string[]> _names;

        private RoslynXnlCatalog(Compilation compilation, INamedTypeSymbol visualElement, INamedTypeSymbol component)
        {
            _compilation = compilation;
            _visualElement = visualElement;
            _component = component;
            _types = new Lazy<Dictionary<string, INamedTypeSymbol>>(Collect);
            _names = new Lazy<string[]>(() => _types.Value.Keys.OrderBy(n => n, StringComparer.Ordinal).ToArray());
        }

        internal static RoslynXnlCatalog For(Compilation compilation)
        {
            INamedTypeSymbol visualElement = compilation.GetTypeByMetadataName(VISUAL_ELEMENT_METADATA_NAME);

            return visualElement == null
                ? null
                : new RoslynXnlCatalog(compilation, visualElement, compilation.GetTypeByMetadataName(COMPONENT_METADATA_NAME));
        }

        public IReadOnlyList<string> ElementTypes => _names.Value;

        public IReadOnlyList<string> PropertiesOf(string typeName)
        {
            INamedTypeSymbol type = Find(typeName);

            if (type == null)
            {
                return XnlTypes.UniversalProperties;
            }

            var names = new HashSet<string>(XnlTypes.UniversalProperties, StringComparer.Ordinal);
            var events = new HashSet<string>(StringComparer.Ordinal);

            for (INamedTypeSymbol current = type; current != null; current = current.BaseType)
            {
                foreach (ISymbol member in current.GetMembers())
                {
                    if (member.IsStatic || member.DeclaredAccessibility != Accessibility.Public)
                    {
                        continue;
                    }

                    if (member is IPropertySymbol property && Assignable(property) && XnlTypes.Proposed(property.Name))
                    {
                        names.Add(XnlTypes.ToXnlName(property.Name));
                    }
                    else if (member is IEventSymbol handler)
                    {
                        events.Add(handler.Name);
                        names.Add(XnlTypes.ToXnlName(handler.Name));
                    }
                }
            }

            foreach (string alias in XnlEvents.Aliases)
            {
                if (events.Contains(XnlEvents.Resolve(alias, null)))
                {
                    names.Add(alias);
                }
            }

            return names.OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }

        public IReadOnlyList<string> ValuesOf(string typeName, string propertyName)
        {
            INamedTypeSymbol type = Find(typeName);
            IPropertySymbol property = type == null || propertyName == null ? null : PropertyOf(type, propertyName);

            if (property == null)
            {
                return new string[0];
            }

            ITypeSymbol valueType = property.Type;

            if (valueType is INamedTypeSymbol named
                && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                valueType = named.TypeArguments[0];
            }

            if (valueType.SpecialType == SpecialType.System_Boolean)
            {
                return new[] { "false", "true" };
            }

            if (valueType.TypeKind != TypeKind.Enum)
            {
                return new string[0];
            }

            return valueType.GetMembers()
                .OfType<IFieldSymbol>()
                .Where(f => f.HasConstantValue)
                .Select(f => f.Name)
                .ToArray();
        }

        private INamedTypeSymbol Find(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                return _visualElement;
            }

            return _types.Value.TryGetValue(typeName, out INamedTypeSymbol type) ? type : null;
        }

        private static IPropertySymbol PropertyOf(INamedTypeSymbol type, string xnlName)
        {
            for (INamedTypeSymbol current = type; current != null; current = current.BaseType)
            {
                foreach (IPropertySymbol property in current.GetMembers().OfType<IPropertySymbol>())
                {
                    if (!property.IsStatic && property.DeclaredAccessibility == Accessibility.Public
                        && Assignable(property) && XnlTypes.ToXnlName(property.Name) == xnlName)
                    {
                        return property;
                    }
                }
            }

            return null;
        }

        private static bool Assignable(IPropertySymbol property)
            => !property.IsIndexer && property.SetMethod != null
                && property.SetMethod.DeclaredAccessibility == Accessibility.Public;

        private Dictionary<string, INamedTypeSymbol> Collect()
        {
            var types = new Dictionary<string, INamedTypeSymbol>(StringComparer.Ordinal);

            CollectFrom(_compilation.Assembly.GlobalNamespace, types);

            foreach (MetadataReference reference in _compilation.References)
            {
                if (_compilation.GetAssemblyOrModuleSymbol(reference) is IAssemblySymbol assembly && UsesIxen(assembly))
                {
                    CollectFrom(assembly.GlobalNamespace, types);
                }
            }

            return types;
        }

        private static bool UsesIxen(IAssemblySymbol assembly)
        {
            if (assembly.Name == CORE_ASSEMBLY)
            {
                return true;
            }

            return assembly.Modules.Any(m => m.ReferencedAssemblies.Any(r => r.Name == CORE_ASSEMBLY));
        }

        private void CollectFrom(INamespaceSymbol space, Dictionary<string, INamedTypeSymbol> into)
        {
            foreach (INamedTypeSymbol type in space.GetTypeMembers())
            {
                if (!Usable(type))
                {
                    continue;
                }

                if (!into.TryGetValue(type.Name, out INamedTypeSymbol existing) || Preferred(type, existing))
                {
                    into[type.Name] = type;
                }
            }

            foreach (INamespaceSymbol nested in space.GetNamespaceMembers())
            {
                CollectFrom(nested, into);
            }
        }

        private bool Usable(INamedTypeSymbol type)
        {
            if (type.DeclaredAccessibility != Accessibility.Public || type.IsAbstract || type.IsGenericType
                || type.TypeKind != TypeKind.Class)
            {
                return false;
            }

            if (!type.InstanceConstructors.Any(c => c.Parameters.Length == 0 && c.DeclaredAccessibility == Accessibility.Public))
            {
                return false;
            }

            return DerivesFrom(type, _visualElement) || (_component != null && DerivesFrom(type, _component));
        }

        private static bool Preferred(INamedTypeSymbol candidate, INamedTypeSymbol existing)
            => Rank(candidate) < Rank(existing);

        private static int Rank(INamedTypeSymbol type)
        {
            int index = Array.IndexOf(PREFERRED_NAMESPACES, type.ContainingNamespace.ToDisplayString());

            return index < 0 ? PREFERRED_NAMESPACES.Length : index;
        }

        private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
        {
            for (INamedTypeSymbol current = type; current != null; current = current.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseType))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
