using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KlonsLIB.Components
{
    /// <summary>
    /// Button that can be made non-selectable (does not take the focus).
    /// </summary>
    public class MyButton: Button
    {
        public MyButton()
        {
            Selectable = true;
        }

        [DefaultValue(true)]
        [Category("Behavior")]
        public bool Selectable
        {
            get { return GetStyle(ControlStyles.Selectable); }
            set { SetStyle(ControlStyles.Selectable, value); }
        }
    }
}
