using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using DataObjectsEI;
using KlonsF.Classes;
using KlonsF.DataSets;

namespace KlonsM.Classes
{
    /// <summary>Which value of an e-invoice line a mapping row is keyed by (EInvoiceItemMapper.SetMapping).</summary>
    public enum EMapKey
    {
        Auto,  // the partner's item code, else the barcode, else the name
        Code,  // the partner's item code
        BarCode,  // the barcode
        Name  // the item name (a row without a code)
    }

    /// <summary>Result of matching one e-invoice line to our item.</summary>
    public class ItemMatchResult
    {
        public EItemMatch Match { get; set; } = EItemMatch.None;
        public int? IdItem { get; set; }
        /// <summary>Our quantity = the line's quantity x Coef; our price = the line's unit price / Coef.</summary>
        public decimal Coef { get; set; } = 1M;
        /// <summary>The mapping row used (MapCode, MapName); null for the direct matches.</summary>
        public KlonsMDataSet.M_ITEMS_MAPRow MapRow { get; set; }
        public bool Found => IdItem != null;
    }

    /// <summary>
    /// Matches the lines of a partner's e-invoice to our items and keeps the partner's item mapping (M_ITEMS_MAP).
    /// One instance works with one partner (M_STORES row): Load reads the partner's mapping rows, Match looks a line
    /// up, SetMapping adds or changes a mapping row in the DataSet and Save writes the changes to the database.
    /// <para>Matching order: the buyer's item identifier as our item code; the partner's mapping by the line's codes
    /// (InvoiceLine.GetMappingCodes: partner's item code, barcode, the other identifiers); the barcode as our item code;
    /// the partner's mapping rows without a code by the item name. Codes and names are compared trimmed and without
    /// regard to case, names also with repeated spaces taken as one.</para>
    /// </summary>
    public class EInvoiceItemMapper
    {
        public const int MaxCodeLength = 100;  // M_ITEMS_MAP.CODE
        public const int MaxNameLength = 300;  // M_ITEMS_MAP.NAME

        public EInvoiceItemMapper(int idstore)
        {
            IdStore = idstore;
        }

        static KlonsData MyData => KlonsData.St;

        /// <summary>The partner whose mapping is used.</summary>
        public int IdStore { get; }

        Dictionary<string, int> itemsByCode = null;  // our item code (M_ITEMS.BARCODE), normalized -> item ID

        /// <summary>
        /// Reads the partner's mapping rows from the database, merging them into the rows already in the DataSet.
        /// False when reading failed (the error has been shown).
        /// </summary>
        public bool Load()
        {
            itemsByCode = null;
            return DataMLoader.LoadItemsMapByFilter(IdStore, false);
        }

        /// <summary>The partner's mapping rows in the DataSet (deleted rows left out).</summary>
        public List<KlonsMDataSet.M_ITEMS_MAPRow> GetRows()
        {
            return MyData.DataSetKlonsM.M_ITEMS_MAP
                .Where(x => x.RowState != DataRowState.Deleted && x.RowState != DataRowState.Detached)
                .Where(x => x.IDSTORE == IdStore)
                .ToList();
        }

        /// <summary>Code as compared: trimmed, cut to the column length, upper case; null when empty.</summary>
        public static string NormCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            code = code.Trim();
            if (code.Length > MaxCodeLength) code = code.Substring(0, MaxCodeLength);
            return code.ToUpperInvariant();
        }

        /// <summary>Name as compared: trimmed, repeated white space as one space, cut to the column length, upper case; null when empty.</summary>
        public static string NormName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            name = string.Join(" ", name.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength).TrimEnd();
            return name.ToUpperInvariant();
        }

        static string Cut(string text, int maxlength)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = text.Trim();
            return text.Length > maxlength ? text.Substring(0, maxlength) : text;
        }

        /// <summary>Our item by its code (M_ITEMS.BARCODE); null when there is none. Of items with the same code the first is taken.</summary>
        public int? FindOurItem(string code)
        {
            code = NormCode(code);
            if (code == null) return null;
            if (itemsByCode == null)
            {
                itemsByCode = new Dictionary<string, int>();
                foreach (var dr in MyData.DataSetKlonsM.M_ITEMS)
                {
                    if (dr.RowState == DataRowState.Deleted || dr.RowState == DataRowState.Detached) continue;
                    var key = NormCode(dr.BARCODE);
                    if (key != null && !itemsByCode.ContainsKey(key)) itemsByCode[key] = dr.ID;
                }
            }
            return itemsByCode.TryGetValue(code, out int id) ? id : null;
        }

        /// <summary>The partner's mapping row with this code; null when there is none.</summary>
        public KlonsMDataSet.M_ITEMS_MAPRow FindByCode(string code)
        {
            code = NormCode(code);
            if (code == null) return null;
            return GetRows().FirstOrDefault(x => !x.IsCODENull() && NormCode(x.CODE) == code);
        }

        /// <summary>The partner's mapping row without a code and with this name; null when there is none.</summary>
        public KlonsMDataSet.M_ITEMS_MAPRow FindByName(string name)
        {
            name = NormName(name);
            if (name == null) return null;
            return GetRows().FirstOrDefault(x =>
                (x.IsCODENull() || NormCode(x.CODE) == null) && !x.IsNAMENull() && NormName(x.NAME) == name);
        }

        /// <summary>
        /// The code a mapping row of this line is saved with: the partner's item code, else the barcode; null when the
        /// line has neither (the row is then keyed by the item name).
        /// </summary>
        public static string GetCodeToSave(InvoiceLine line)
        {
            return Cut(line.PartnerItemCode ?? line.ItemBarCode, MaxCodeLength);
        }

        /// <summary>Finds our item for an e-invoice line; see the class summary for the order.</summary>
        public ItemMatchResult Match(InvoiceLine line)
        {
            var ret = new ItemMatchResult();
            if (line == null) return ret;

            var iditem = FindOurItem(line.BuyersItemId);
            if (iditem != null)
            {
                ret.Match = EItemMatch.BuyersCode;
                ret.IdItem = iditem;
                return ret;
            }

            var rows = GetRows();
            foreach (var code in line.GetMappingCodes())
            {
                var key = NormCode(code);
                var dr = rows.FirstOrDefault(x => !x.IsCODENull() && NormCode(x.CODE) == key);
                if (dr == null) continue;
                return FromRow(dr, EItemMatch.MapCode);
            }

            iditem = FindOurItem(line.ItemBarCode);
            if (iditem != null)
            {
                ret.Match = EItemMatch.OurBarcode;
                ret.IdItem = iditem;
                return ret;
            }

            var dr_name = FindByName(line.ItemName);
            if (dr_name != null)
                return FromRow(dr_name, EItemMatch.MapName);

            return ret;
        }

        static ItemMatchResult FromRow(KlonsMDataSet.M_ITEMS_MAPRow dr, EItemMatch match)
        {
            return new ItemMatchResult()
            {
                Match = match,
                IdItem = dr.IDITEM,
                Coef = dr.COEF == 0M ? 1M : dr.COEF,
                MapRow = dr
            };
        }

        /// <summary>
        /// Our unit (M_UNITS.ID) for a unit code of the file (UN/ECE, M_UNITS.CODE2); null when there is none.
        /// </summary>
        public static int? FindUnitsId(string unitcode)
        {
            if (string.IsNullOrWhiteSpace(unitcode)) return null;
            unitcode = unitcode.Trim();
            var dr = MyData.DataSetKlonsM.M_UNITS
                .FirstOrDefault(x => string.Equals(x["CODE2"] as string, unitcode, StringComparison.OrdinalIgnoreCase));
            return dr?.ID;
        }

        /// <summary>
        /// Adds or changes the partner's mapping row for a line (in the DataSet; Save writes it): the row with the
        /// line's code (GetCodeToSave) or, for a line without codes, the row without a code and with the line's item
        /// name. The row keeps the name as in the file and the line's unit. Returns null, changing nothing, when the
        /// line has neither a code nor a name.
        /// </summary>
        public KlonsMDataSet.M_ITEMS_MAPRow SetMapping(InvoiceLine line, int iditem, decimal coef = 1M)
        {
            return SetMapping(line, iditem, coef, EMapKey.Auto);
        }

        /// <summary>
        /// Same, with the key chosen by the user: the partner's item code, the barcode or the name. Returns null,
        /// changing nothing, when the line has no value for that key.
        /// </summary>
        public KlonsMDataSet.M_ITEMS_MAPRow SetMapping(InvoiceLine line, int iditem, decimal coef, EMapKey key)
        {
            if (line == null) return null;
            string code = key switch
            {
                EMapKey.Code => Cut(line.PartnerItemCode, MaxCodeLength),
                EMapKey.BarCode => Cut(line.ItemBarCode, MaxCodeLength),
                EMapKey.Name => null,
                _ => GetCodeToSave(line)
            };
            var name = Cut(line.ItemName, MaxNameLength);
            if (code == null && (key == EMapKey.Code || key == EMapKey.BarCode)) return null;
            if (code == null && name == null) return null;
            if (coef <= 0M) coef = 1M;

            var table = MyData.DataSetKlonsM.M_ITEMS_MAP;
            var dr = code != null ? FindByCode(code) : FindByName(name);
            bool isnew = dr == null;
            if (isnew)
            {
                dr = table.NewM_ITEMS_MAPRow();
                dr.IDSTORE = IdStore;
            }
            if (isnew || dr.IsCODENull() != (code == null) || (code != null && dr.CODE != code))
            {
                if (code == null) dr.SetCODENull();
                else dr.CODE = code;
            }
            if (isnew || dr.IsNAMENull() != (name == null) || (name != null && dr.NAME != name))
            {
                if (name == null) dr.SetNAMENull();
                else dr.NAME = name;
            }
            if (isnew || dr.IDITEM != iditem) dr.IDITEM = iditem;
            if (isnew || dr.COEF != coef) dr.COEF = coef;
            var idunits = FindUnitsId(line.UnitCode);
            if (isnew || dr.IsIDUNITSNull() != (idunits == null) || (idunits != null && dr.IDUNITS != idunits.Value))
            {
                if (idunits == null) dr.SetIDUNITSNull();
                else dr.IDUNITS = idunits.Value;
            }
            if (isnew) table.AddM_ITEMS_MAPRow(dr);
            return dr;
        }

        /// <summary>True when the mapping table has unsaved changes.</summary>
        public static bool HasChanges()
        {
            return MyData.DataSetKlonsM.M_ITEMS_MAP.GetChanges() != null;
        }

        /// <summary>
        /// Writes the changed mapping rows to the database (new rows get their IDs from the generator first). Throws
        /// on a database error.
        /// </summary>
        public static void Save()
        {
            if (!HasChanges()) return;
            DataTasks.SetNewIDs("M_ITEMS_MAP");
            MyData.UpdateTable(MyData.DataSetKlonsM.M_ITEMS_MAP);
        }

        /// <summary>
        /// Partners (M_STORES of the type Partneris) with this registration number or, when none has it, with this VAT
        /// number. Several partner cards can have the same number: the user then chooses.
        /// </summary>
        public static List<KlonsMDataSet.M_STORESRow> FindPartners(string regnr, string vatnr)
        {
            var partners = MyData.DataSetKlonsM.M_STORES
                .Where(x => x.RowState != DataRowState.Deleted && x.RowState != DataRowState.Detached)
                .Where(x => x.XStoreType == EStoreType.Partneris)
                .ToList();
            var ret = new List<KlonsMDataSet.M_STORESRow>();
            regnr = NormCode(regnr);
            vatnr = NormCode(vatnr);
            if (regnr != null)
                ret = partners.Where(x => NormCode(x["REGNR"] as string) == regnr).ToList();
            if (ret.Count == 0 && vatnr != null)
                ret = partners.Where(x => NormCode(x["PVNREGNR"] as string) == vatnr).ToList();
            return ret;
        }

        /// <summary>
        /// Splits an e-invoice number into the warehouse document's series and number (the document number is
        /// SR + " " + NR): at the first space, or all of it as the number when it has no space. False when a part does
        /// not fit (SR 10, NR 20 characters); sr and nr then hold the parts uncut for the user to correct.
        /// </summary>
        public static bool SplitDocNumber(string id, out string sr, out string nr)
        {
            sr = null;
            nr = id?.Trim();
            if (string.IsNullOrEmpty(nr)) return false;
            int k = nr.IndexOf(' ');
            if (k > 0)
            {
                sr = nr.Substring(0, k);
                nr = nr.Substring(k + 1).Trim();
            }
            return (sr == null || sr.Length <= 10) && nr.Length > 0 && nr.Length <= 20;
        }
    }
}
