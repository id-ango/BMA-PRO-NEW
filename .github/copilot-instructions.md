# Copilot Instructions

## Project Guidelines
- For the Blazor dashboard landing page, prioritize lightweight implementations and avoid changes that make the initial app load feel heavy.
- On the landing page, default to a Home-style quick access view and only show the full dashboard after the user explicitly clicks Dashboard.
- Use a variable/source of truth for the company name and reuse it in the layout/menu instead of hardcoding it; move login/user display into the menu area.
- For grid search UX, include a quick clear 'x' button to reset the search text.
- Do not add a DistCode field to the customer and supplier database-backed models, as it is not applicable.
- Preserve functional preview actions during UI cleanup; for this page, 'Display Rekap' should remain available inside the export section rather than being removed.
- When comparing projects, always verify the actual files from the requested path and do not rely on results from the navigator/workspace that may point to different repositories; note that D:\Project\BMA-PT uses .NET 10 and its Program.cs is different.
- For long processes in the UI, display a clear and informative completion message inline to the user, rather than just a spinner or error alert. Prefer disabling the action and using a visible Bootstrap spinner during long processes; loading indicators in Blazor must yield control before long synchronous service work.
- Preserve existing UI/UX styling, programming techniques, and established project patterns when continuing work in the same repository, rather than introducing different approaches.
- For the Executive Dashboard, use a fixed exchange rate of 2700 for PO values since the company's POs use CNY; do not use the empty header PO exchange rate as a conversion factor. Use the field `IcItem.Cost` directly for inventory values, as Cost already represents the total inventory value; do not multiply Cost by Qty to avoid duplicating the value.
- On the TransOrderBeli page, use the term PO (Purchase Order) instead of SO (Sales Order); the term SO should only be used for TransOrderJual.
- On LaporanCurrentStock, remove the message 'Tidak ada data stok untuk ditampilkan' that appears in the item row, display the card button as an icon, and place a magnifying glass icon for PO/SO details in each column like in LaporanCurrentStockGroup.
- In PO planning, compare needs with upcoming customer SOs and existing POs; do not rely solely on sales history. Users do not want to select POs manually; consider all existing SOs and POs to prevent over-purchasing.
- For LaporanPersediaan, distinguish master Cost from IcItem.Cost and stock-card Cost derived from opening balances and transaction details; comparisons should not treat them as the same source. For price adjustments in Laporan Persediaan, use the average card balance just before the adjustment (total balance value divided by quantity balance), not the average figure before the previous transaction.

## Inventory Analysis Guidelines
- When classifying inventory analysis status, do not label an item as Risiko Over Stock solely because PO quantity exceeds current stock; consider current stock age/last-out movement and a defined demand or coverage threshold. A recent last-out date such as 38 days should not be treated as dead/overstock without additional evidence.
- For the inventory analysis Excel export, use D:\Report_Stock_Analysis_20260926.xlsx as the formatting baseline, while allowing practical improvements to readability and usability rather than copying it blindly.
- When modifying Excel exports, ensure the customer-analysis sheet remains included and is loaded before generating the workbook, even if the dashboard analysis tab has not been opened.

## Customer Receivable Analysis Guidelines
- For customer receivable analysis, evaluate payment behavior across all invoices and advances: distinguish active installment/payment cadence from a single old outstanding invoice, use approximately 60 days as the concerning inactivity threshold, and allow customers with historically good purchases/payments within two months to be classified as sufficiently good when current net exposure is covered and no severe recent delinquency exists.
- Report missing receivable due dates separately.

## Service Refactoring Guidelines
- When refactoring `OrderPurchaseServices`, preserve original intent: `AddTransH` passes header currency (`trans.Currency`) to item price updates; `EditTransH` originally also passed `trans.Currency`, so helpers should allow an explicit currency override.
- Validate that refactored service logic is identical to the original before accepting changes. Continue to perform side-by-side equivalence checks when refactoring and explicitly flag any behavioral differences.

## Export Formatting Guidelines
- When user requests Excel formatting changes, apply them to the export used by LaporanCurrentStock if explicitly specified, not to other report exports.
- For the Excel export 'Harga Jual Import' in CheckingPrice, the calculation uses the unit price per item and does not multiply by Qty; the goal is to analyze all items based on markup, not to calculate the total transaction based on quantity.
- Cash-bank CbTransD.Terima/Bayar can be mixed currencies: identify their currency from CbTransH.Kurs, group totals by that currency, and never aggregate amounts with missing currency codes.
- Search both header and detail descriptions, counting each matching document once and totaling all its detail lines. 
- For sales, OeTransH.Jumlah and receivable ArPiutng.Sisa are always IDR; sales compare code 94 less 95 and show no percentage when previous net sales are nonpositive.
- For the sales report's annual comparison PDF, show item quantity and net sales value together in one table per group, matching the browser rather than separate quantity and value tables.

## API Setup Guidelines
- For the user's Gemini restricted API-key dialog, use Request permission (not Write) when guiding the setup of Asisten Bos.

