# Klons2 developer documentation

This is developer documentation for the Klons2 accounting suite: how the code is organised, how data flows, and why
it works the way it does. For end users, see the Latvian manual in `Klons2/Apraksts/`.

| Document | What it covers |
|---|---|
| [code-map.md](code-map.md) | Solution projects, folder conventions, runtime architecture, start-up/login, forms and reports pattern |
| [glossary.md](glossary.md) | Latvian accounting, tax and code terms → English |
| [database/README.md](database/README.md) | Firebird setup, naming conventions, IDs, audit log, schema upgrades |
| [database/finance.md](database/finance.md) | Finance tables, relationships and stored procedures |
| [database/salary.md](database/salary.md) | Salary tables and procedures |
| [database/warehouse.md](database/warehouse.md) | Warehouse tables and procedures |
| [database/fixed-assets.md](database/fixed-assets.md) | Fixed-asset tables and procedures |
| [database/system.md](database/system.md) | `PARAMS`, `USERS`, system procedures |
| [modules/finance.md](modules/finance.md) | Finance module: concepts, the five posting dimensions, entry rules, saving, reports, VAT |
| [modules/fixed-assets.md](modules/fixed-assets.md) | Fixed assets: event-sourced asset model, accounting and tax depreciation |
| [modules/warehouse.md](modules/warehouse.md) | Warehouse: stores/partners, document life cycle, stock links, posting to finance, e-invoices |
| [modules/salary.md](modules/salary.md) | Salary module: data model, workflow, calculation pipeline, tax arithmetic |
| [ISSUES.md](ISSUES.md) | Suspicious code and potential bugs found while documenting (application) |
| [ISSUES-LIB.md](ISSUES-LIB.md) | The same for the libraries (`KlonsLIB` and others) and tools (`XmlTools`, `KlonsChat`) |

## Regenerating the database pages

The database pages are generated from the SQL dump of the template database:

```
python docs/tools/parse_schema.py Klons2/DB/base/klons_00.sql docs/tools/schema.json
python docs/tools/gen_dbdocs.py docs/database
```

Table and column descriptions are hand-written in `docs/tools/table_desc.py`. Edit them there, not in the
generated pages. `gen_dbdocs.py` also needs `ds_map.json` (dataset adapter → DB objects, extracted from the `.xsd`
files) and `spuse.json` (where procedures are called from C#). Both are committed next to the scripts. Refresh them
when the datasets change; `python docs/tools/gen_ds_map.py` rebuilds `ds_map.json` from `Klons2.DataSets`.

## Status

| Part | Status |
|---|---|
| Code map, glossary | Done |
| Database (all modules) | Done. Finance has column-level notes, other modules have table-level notes |
| Finance module doc | Done |
| Finance code comments | Done: core classes, `ClassesF`, `FormsF`, `FormsF_pmt`, `FormsF_rep`, `ReportHelperF` |
| System forms and helpers (`Forms_sys`, remaining `Classes`) | Done |
| Salary module | Done: module doc; engine, imports, main forms and reports commented |
| Fixed assets | Done: module doc and comments |
| Warehouse | Done: module doc; posting, VAT mapping, main forms commented |
| Independent review of ISSUES.md | Done |
