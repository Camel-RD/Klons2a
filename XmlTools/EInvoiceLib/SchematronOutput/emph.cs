using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Xml.Serialization;

namespace EInvoiceLib.SchematronOutput
{
	/// <summary>SVRL report element "emph"; generated XML model.</summary>
	[XmlType(AnonymousType = true, Namespace = "http://purl.oclc.org/dsdl/svrl")]
	[XmlRoot(Namespace = "http://purl.oclc.org/dsdl/svrl", IsNullable = false)]
	public class emph
	{
		[XmlAttribute]
		public string @class { get; set; }

		[XmlText]
		public string[] Text { get; set; }

		public emph()
		{
		}

	}
}
