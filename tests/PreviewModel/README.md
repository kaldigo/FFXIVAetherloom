# Preview creation buffers

Run `dotnet run --project tests/PreviewModel -c Release` using the installed SDK references. Tests exercise the actual projection helper with pinned native buffers and guard bytes: unowned/nonhuman/null inputs remain untouched, empty preview armor clears inherited clothing, selected armor remains, and customization/equipment writes stay within their exact lengths. This does not establish native model rendering or mod appearance.
