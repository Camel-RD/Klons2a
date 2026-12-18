using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KlonsLIB.Misc
{
    /// <summary>
    /// Lets a collection owner react when the designer's collection editor creates an item.
    /// </summary>
    public interface ICollectionEditorOnNewItem
    {
        void OnNewItem(object o);
    }
}
