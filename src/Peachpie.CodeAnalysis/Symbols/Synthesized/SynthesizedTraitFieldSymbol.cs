using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Pchp.CodeAnalysis.CodeGen;
using Roslyn.Utilities;

namespace Pchp.CodeAnalysis.Symbols
{
    partial class SynthesizedTraitFieldSymbol : SynthesizedFieldSymbol, IPhpPropertySymbol
    {
        #region IPhpPropertySymbol

        PhpPropertyKind IPhpPropertySymbol.FieldKind => _traitmember.FieldKind;

        TypeSymbol IPhpPropertySymbol.ContainingStaticsHolder => RequiresHolder ? DeclaringType.TryGetStaticsHolder() : null;

        bool IPhpPropertySymbol.RequiresContext => !IsConst;

        TypeSymbol IPhpPropertySymbol.DeclaringType => DeclaringType;

        #endregion

        NamedTypeSymbol DeclaringType => (NamedTypeSymbol)base.ContainingSymbol;
        bool RequiresHolder => PhpFieldSymbolExtension.RequiresHolder(this, _traitmember.FieldKind);

        readonly IPhpPropertySymbol _traitmember;

        /// <summary>The property as declared in the trait, or <c>null</c>.</summary>
        internal SourceFieldSymbol TraitSourceField => (_traitmember as FieldSymbol)?.OriginalDefinition as SourceFieldSymbol;
        readonly FieldSymbol _traitInstanceField;

        public SynthesizedTraitFieldSymbol(SourceTypeSymbol containing, FieldSymbol traitInstanceField, IPhpPropertySymbol sourceField)
            : base(containing, null, sourceField.Name, sourceField.DeclaredAccessibility, isStatic: false, isReadOnly: false)
        {
            _traitInstanceField = traitInstanceField;
            _traitmember = sourceField;
        }

        public override Symbol ContainingSymbol => ((IPhpPropertySymbol)this).ContainingStaticsHolder ?? DeclaringType;
        public override NamedTypeSymbol ContainingType => (NamedTypeSymbol)ContainingSymbol;

        public override bool IsReadOnly => _traitmember is FieldSymbol f && f.IsReadOnly;
        public override bool IsStatic => IsConst || _traitmember.FieldKind == PhpPropertyKind.AppStaticField;
        public override bool IsConst => _traitmember is FieldSymbol f && f.IsConst;

        internal override ConstantValue GetConstantValue(bool earlyDecodingWellKnownAttributes)
        {
            if (_traitmember is FieldSymbol f)
            {
                return f.GetConstantValue(earlyDecodingWellKnownAttributes);
            }

            return null;
        }
        
        internal override TypeSymbol GetFieldType(ConsList<FieldSymbol> fieldsBeingBound) => ((Symbol)_traitmember).GetTypeOrReturnType();

        internal override IEnumerable<AttributeData> GetCustomAttributesToEmit(CommonModuleCompilationState compilationState)
        {
            // [PhpDeclaredType] as declared in the trait
            var declaredType = TraitSourceField?.PhpDeclaredTypeName;
            if (declaredType != null)
            {
                yield return DeclaringCompilation.CreatePhpDeclaredTypeAttribute(declaredType);
            }

            foreach (var attr in base.GetCustomAttributesToEmit(compilationState))
            {
                yield return attr;
            }
        }
    }
}
