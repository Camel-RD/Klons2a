using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KlonsLIB.Misc
{
    /// <summary>
    /// Lets a collection owner give the item types offered by the designer's collection editor.
    /// </summary>
    public interface ICollectionEditorTypeListProvider
    {
        Type[] GetTypesForCollectionEditor(string propname);
    }
}
