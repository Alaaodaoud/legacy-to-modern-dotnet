# The "before": legacy-style code

These files are **illustrative**. They are written for this showcase to reproduce the patterns
found in a typical late-2000s line-of-business app: ASP.NET WebForms on .NET Framework 4.x with
SQL Server, plus a VB6 helper module. They are not compiled, not part of the solution, and not
taken from any employer or client. Every name, table and rule here is fictional.

Each file has numbered `// PROBLEM n` comments. The root README maps every problem to the fix in
the modern version.

| File | What it shows |
|---|---|
| `webforms/WorkOrderDetail.aspx` | Markup with server controls, view state and inline code |
| `webforms/WorkOrderDetail.aspx.cs` | Business rules inside click handlers, string-built SQL, no transaction |
| `vb6/modInventory.bas` | Global state, `On Error Resume Next`, floating-point money |
