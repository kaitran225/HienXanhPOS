using System.Globalization;
using Microsoft.Extensions.Configuration;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Web.Services;

namespace POS.Web;

public sealed record StockAdjustRequest(int? Quantity, int Delta);
public sealed record KitchenStatusRequest(string Status);
public sealed record TableStatusRequest(string Status);
public sealed record CustomerRequest(string? Name, string PhoneNumber, string? Email, string? Address, int? Point);
public sealed record ShiftStartRequest(string? Username, decimal OpeningCash);
public sealed record ShiftEndRequest(decimal ClosingCash);
public sealed record RefundRequest(decimal Amount, string? Method, string? Reason, string? Username);

public static class ApiEndpoints
{
    public static void MapApiEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/health", (IDbConnectionFactory factory, IConfiguration config) => Results.Ok(new
        {
            status = "ok",
            database = "sqlite",
            path = config["Database:Path"] ?? "data/hienxanh.db"
        }));

        api.MapGet("/bootstrap", async (
            IConfiguration config,
            ICategoryRepository categories,
            IMenuItemRepository items,
            IComboRepository combos,
            IProductOptionRepository optionGroups,
            ITableRepository tables,
            IDiscountRepository discounts,
            IAnalyticsRepository analytics,
            IShiftSessionRepository shifts,
            CancellationToken ct) =>
        {
            var allCategories = await categories.GetAllAsync(ct);
            var allItems = await items.GetAllAsync(ct);
            var allCombos = await combos.GetComboMenuItemsAsync(ct);
            var allOptions = await optionGroups.GetOptionGroupsAsync(ct);
            var allTables = await tables.GetAllAsync(ct);
            var allDiscounts = await discounts.GetAllAsync(ct);
            var today = DateTime.Today;
            var (todayFromUtc, todayToUtc) = LocalRangeUtc(today, today);
            var summary = await analytics.GetSalesSummaryAsync(todayFromUtc, todayToUtc, ct);
            var staffName = StaffName(config);
            var currentShift = await shifts.GetCurrentAsync(staffName, ct);
            var taxRate = ParseDecimal(config["Tax:Rate"], 0.1m);

            return Results.Ok(new
            {
                staff = new { username = staffName, displayName = config["Staff:DisplayName"] ?? staffName },
                settings = new
                {
                    businessName = config["Receipt:BusinessName"] ?? "Hien Xanh",
                    address = config["Receipt:Address"] ?? "",
                    taxId = config["Receipt:TaxId"] ?? "",
                    thankYou = config["Receipt:ThankYou"] ?? "Cảm ơn quý khách!",
                    taxRate,
                    taxName = config["Tax:Name"] ?? "VAT",
                    loyaltyEarnPerAmount = ParseDecimal(config["Loyalty:EarnPerAmount"], 10000m),
                    loyaltyEarnPoints = ParseInt(config["Loyalty:EarnPoints"], 1),
                    loyaltyValuePerPoint = ParseDecimal(config["Loyalty:ValuePerPoint"], 100m)
                },
                categories = allCategories.Select(c => new { c.Id, c.Name }),
                items = allItems.Select(ProjectItem),
                combos = allCombos.Select(c => new { c.Id, c.Name, c.SellPrice, c.Description, c.Quantity }),
                optionGroups = allOptions.Select(g => new { g.Id, g.Name, g.OptionType }),
                tables = allTables.Select(t => new { t.Id, t.Name, t.Capacity, t.Zone, t.Status }),
                discounts = allDiscounts.Select(d => new
                {
                    d.Id, d.Name, d.Description, d.Percentage, d.IsDisabled,
                    d.StartDate, d.EndDate, d.IsActive
                }),
                todaySummary = new { summary.TotalRevenue, summary.OrderCount, summary.AverageTicket },
                currentShift
            });
        });

        // ---- Menu items ----------------------------------------------------
        api.MapGet("/menu-items", async (IMenuItemRepository repo, CancellationToken ct) =>
        {
            var items = await repo.GetAllAsync(ct);
            return Results.Ok(items.Select(ProjectItem));
        });

        api.MapGet("/menu-items/{id:int}/image", async (int id, IMenuItemRepository repo, CancellationToken ct) =>
        {
            var item = await repo.GetByIdAsync(id, ct);
            if (item?.Image is not { Length: > 0 }) return Results.NotFound();
            return Results.File(item.Image, "image/png");
        });

        api.MapPost("/menu-items", async (MenuItem input, IMenuItemRepository repo, CancellationToken ct) =>
        {
            var error = ValidateMenuItem(input);
            if (error is not null) return Results.BadRequest(new { error });
            input.Id = 0;
            input.Image = null;
            await repo.AddAsync(input, ct);
            return Results.Created($"/api/menu-items/{input.Id}", input);
        });

        api.MapPut("/menu-items/{id:int}", async (int id, MenuItem input, IMenuItemRepository repo, CancellationToken ct) =>
        {
            var existing = await repo.GetByIdAsync(id, ct);
            if (existing is null) return Results.NotFound(new { error = "Không tìm thấy sản phẩm." });
            var error = ValidateMenuItem(input);
            if (error is not null) return Results.BadRequest(new { error });
            input.Id = id;
            input.Image = input.Image ?? existing.Image;
            await repo.UpdateAsync(input, ct);
            return Results.Ok(input);
        });

        api.MapDelete("/menu-items/{id:int}", async (int id, IMenuItemRepository repo, CancellationToken ct) =>
        {
            var existing = await repo.GetByIdAsync(id, ct);
            if (existing is null) return Results.NotFound(new { error = "Không tìm thấy sản phẩm." });
            await repo.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        api.MapPost("/menu-items/{id:int}/stock", async (int id, StockAdjustRequest body, IMenuItemRepository repo, CancellationToken ct) =>
        {
            var item = await repo.GetByIdAsync(id, ct);
            if (item is null) return Results.NotFound(new { error = "Không tìm thấy sản phẩm." });
            item.Quantity = Math.Max(0, body.Quantity ?? item.Quantity + body.Delta);
            await repo.UpdateAsync(item, ct);
            return Results.Ok(ProjectItem(item));
        });

        api.MapGet("/inventory", async (IMenuItemRepository repo, ICategoryRepository categories, CancellationToken ct) =>
        {
            var items = await repo.GetAllAsync(ct);
            var cats = await categories.GetAllAsync(ct);
            var catNames = cats.ToDictionary(c => c.Id, c => c.Name);
            return Results.Ok(new
            {
                totalSkus = items.Count,
                totalStock = items.Sum(i => i.Quantity),
                stockValue = items.Sum(i => i.CapitalPrice * i.Quantity),
                retailValue = items.Sum(i => i.SellPrice * i.Quantity),
                lowStockCount = items.Count(i => i.ReorderLevel > 0 && i.Quantity <= i.ReorderLevel),
                items = items.OrderBy(i => i.Quantity).Select(i => new
                {
                    i.Id, i.Name, i.Quantity, i.SellPrice, i.CapitalPrice, i.ReorderLevel,
                    i.CategoryId,
                    categoryName = catNames.TryGetValue(i.CategoryId, out var n) ? n : "",
                    isLowStock = i.ReorderLevel > 0 && i.Quantity <= i.ReorderLevel
                })
            });
        });

        // ---- Categories ----------------------------------------------------
        api.MapGet("/categories", async (ICategoryRepository repo, CancellationToken ct) =>
            Results.Ok((await repo.GetAllAsync(ct)).Select(c => new { c.Id, c.Name })));

        api.MapPost("/categories", async (Category input, ICategoryRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.Name)) return Results.BadRequest(new { error = "Tên danh mục không được trống." });
            input.Id = 0;
            input.Name = input.Name.Trim();
            await repo.AddAsync(input, ct);
            return Results.Created($"/api/categories/{input.Id}", new { input.Id, input.Name });
        });

        api.MapPut("/categories/{id:int}", async (int id, Category input, ICategoryRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.Name)) return Results.BadRequest(new { error = "Tên danh mục không được trống." });
            input.Id = id;
            input.Name = input.Name.Trim();
            await repo.UpdateAsync(input, ct);
            return Results.Ok(new { input.Id, input.Name });
        });

        api.MapDelete("/categories/{id:int}", async (int id, ICategoryRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        // ---- Tables --------------------------------------------------------
        api.MapGet("/tables", async (ITableRepository repo, CancellationToken ct) =>
            Results.Ok((await repo.GetAllAsync(ct)).Select(t => new { t.Id, t.Name, t.Capacity, t.Zone, t.Status })));

        api.MapPost("/tables", async (Table input, ITableRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.Name)) return Results.BadRequest(new { error = "Tên bàn không được trống." });
            input.Id = 0;
            input.Name = input.Name.Trim();
            input.Capacity = Math.Max(1, input.Capacity);
            input.Status = string.IsNullOrWhiteSpace(input.Status) ? "empty" : input.Status;
            await repo.AddAsync(input, ct);
            return Results.Created($"/api/tables/{input.Id}", input);
        });

        api.MapPut("/tables/{id:int}", async (int id, Table input, ITableRepository repo, CancellationToken ct) =>
        {
            input.Id = id;
            input.Capacity = Math.Max(1, input.Capacity);
            await repo.UpdateAsync(input, ct);
            return Results.Ok(input);
        });

        api.MapPatch("/tables/{id:int}/status", async (int id, TableStatusRequest body, ITableRepository repo, CancellationToken ct) =>
        {
            var allowed = new[] { "empty", "occupied", "reserved" };
            if (!allowed.Contains(body.Status)) return Results.BadRequest(new { error = "Trạng thái bàn không hợp lệ." });
            await repo.UpdateStatusAsync(id, body.Status, ct);
            return Results.Ok(new { id, status = body.Status });
        });

        api.MapDelete("/tables/{id:int}", async (int id, ITableRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        // ---- Orders --------------------------------------------------------
        api.MapGet("/orders", async (int? limit, string? q, IOrderRepository orders, IOrderDetailRepository details, ITableRepository tables, CancellationToken ct) =>
        {
            var all = await orders.GetAllAsync(ct);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                all = all.Where(o =>
                    o.Id.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (o.PhoneNumber ?? "").Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (o.ServiceType ?? "").Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (o.PaymentMethod ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var tableNames = (await tables.GetAllAsync(ct)).ToDictionary(t => t.Id, t => t.Name);
            var take = Math.Clamp(limit ?? 80, 1, 200);
            var result = new List<object>();
            foreach (var o in all.Take(take))
            {
                var lines = await details.GetByOrderIdAsync(o.Id, ct);
                result.Add(ProjectOrderSummary(o, lines, tableNames));
            }
            return Results.Ok(result);
        });

        api.MapGet("/orders/{id:int}", async (
            int id,
            IOrderRepository orders,
            IOrderDetailRepository details,
            IOrderDetailOptionRepository optionRepo,
            IMenuItemRepository items,
            IProductOptionRepository productOptions,
            ITableRepository tables,
            IRefundRepository refunds,
            CancellationToken ct) =>
        {
            var order = await orders.GetByIdAsync(id, ct);
            if (order is null) return Results.NotFound(new { error = "Không tìm thấy đơn hàng." });
            var table = order.TableId.HasValue ? await tables.GetByIdAsync(order.TableId.Value, ct) : null;
            var detailList = await details.GetByOrderIdAsync(id, ct);
            var lineViews = new List<object>();
            foreach (var d in detailList)
            {
                var item = await items.GetByIdAsync(d.MenuItemId, ct);
                var detailOptions = await optionRepo.GetByOrderDetailIdAsync(d.Id, ct);
                var optionViews = new List<object>();
                foreach (var opt in detailOptions)
                {
                    string? valueName = null;
                    if (opt.OptionValueId.HasValue)
                    {
                        var value = await productOptions.GetOptionValueByIdAsync(opt.OptionValueId.Value, ct);
                        valueName = value?.Name;
                    }
                    optionViews.Add(new
                    {
                        opt.OptionType,
                        label = OptionLabel(opt.OptionType),
                        opt.Note,
                        valueName
                    });
                }
                lineViews.Add(new
                {
                    d.Id,
                    d.MenuItemId,
                    name = item?.Name ?? $"Sản phẩm #{d.MenuItemId}",
                    d.Quantity,
                    d.Price,
                    lineTotal = Math.Round(d.Price * d.Quantity, 2),
                    d.IsCombo,
                    options = optionViews
                });
            }
            var refundList = await refunds.GetByOrderIdAsync(id, ct);
            return Results.Ok(new
            {
                order.Id,
                order.TotalPrice,
                order.CreatedAt,
                order.Note,
                order.PhoneNumber,
                order.CustomerId,
                order.TableId,
                tableName = table?.Name,
                order.ServiceType,
                order.DeliveryAddress,
                order.DeliveryFee,
                order.KitchenStatus,
                order.Subtotal,
                order.DiscountAmount,
                order.TaxAmount,
                order.PaymentMethod,
                order.AmountPaid,
                order.ChangeAmount,
                order.PointsRedeemed,
                order.CouponCode,
                lines = lineViews,
                refunds = refundList,
                refundedTotal = refundList.Sum(r => r.Amount)
            });
        });

        api.MapPost("/orders/checkout", async (CheckoutRequest request, ICheckoutRepository checkout, ReceiptBuilder receipts, IConfiguration config, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Username)) request.Username = StaffName(config);
            var result = await checkout.CompleteSaleAsync(request, ct);
            var receipt = await receipts.BuildAsync(result.OrderId, ct);
            return Results.Ok(new { result, receipt });
        });

        api.MapGet("/orders/{id:int}/receipt", async (int id, ReceiptBuilder receipts, CancellationToken ct) =>
        {
            var receipt = await receipts.BuildAsync(id, ct);
            return receipt is null ? Results.NotFound(new { error = "Không tìm thấy đơn hàng." }) : Results.Ok(receipt);
        });

        api.MapPatch("/orders/{id:int}/kitchen-status", async (int id, KitchenStatusRequest body, IOrderRepository orders, CancellationToken ct) =>
        {
            var order = await orders.GetByIdAsync(id, ct);
            if (order is null) return Results.NotFound(new { error = "Không tìm thấy đơn hàng." });
            var allowed = new[] { "pending", "sent", "done" };
            if (!allowed.Contains(body.Status)) return Results.BadRequest(new { error = "Trạng thái bếp không hợp lệ." });
            await orders.UpdateKitchenStatusAsync(id, body.Status, ct);
            return Results.Ok(new { id, status = body.Status });
        });

        api.MapPost("/orders/{id:int}/refund", async (
            int id,
            RefundRequest body,
            IOrderRepository orders,
            IRefundRepository refunds,
            IAuditLogRepository audit,
            IConfiguration config,
            CancellationToken ct) =>
        {
            var order = await orders.GetByIdAsync(id, ct);
            if (order is null) return Results.NotFound(new { error = "Không tìm thấy đơn hàng." });
            if (body.Amount <= 0) return Results.BadRequest(new { error = "Số tiền hoàn phải lớn hơn 0." });
            var existing = await refunds.GetByOrderIdAsync(id, ct);
            var refunded = existing.Sum(r => r.Amount);
            if (refunded + body.Amount > order.TotalPrice + 0.01m)
                return Results.BadRequest(new { error = "Tổng tiền hoàn vượt quá giá trị đơn hàng." });

            var refund = new Refund
            {
                OrderId = id,
                Amount = body.Amount,
                Method = string.IsNullOrWhiteSpace(body.Method) ? "Cash" : body.Method.Trim(),
                Reason = string.IsNullOrWhiteSpace(body.Reason) ? null : body.Reason.Trim()
            };
            refund.Id = await refunds.AddAsync(refund, ct);
            await audit.AddAsync(new AuditLogEntry
            {
                Username = string.IsNullOrWhiteSpace(body.Username) ? StaffName(config) : body.Username!.Trim(),
                Action = "Refund",
                EntityType = "Order",
                EntityId = id,
                Details = $"Hoàn {body.Amount:N0} ₫ ({refund.Method}){(refund.Reason is null ? "" : ": " + refund.Reason)}"
            }, ct);
            return Results.Ok(refund);
        });

        // ---- Discounts -----------------------------------------------------
        api.MapGet("/discounts", async (IDiscountRepository repo, CancellationToken ct) =>
            Results.Ok((await repo.GetAllAsync(ct)).Select(d => new
            {
                d.Id, d.Name, d.Description, d.Percentage, d.IsDisabled, d.StartDate, d.EndDate, d.IsActive
            })));

        api.MapPost("/discounts", async (Discount input, IDiscountRepository repo, CancellationToken ct) =>
        {
            var error = ValidateDiscount(input);
            if (error is not null) return Results.BadRequest(new { error });
            input.Id = 0;
            if (input.StartDate == default) input.StartDate = DateTime.Today;
            if (input.EndDate == default) input.EndDate = DateTime.Today.AddMonths(1);
            await repo.AddAsync(input, ct);
            return Results.Created($"/api/discounts/{input.Id}", input);
        });

        api.MapPut("/discounts/{id:int}", async (int id, Discount input, IDiscountRepository repo, CancellationToken ct) =>
        {
            var error = ValidateDiscount(input);
            if (error is not null) return Results.BadRequest(new { error });
            input.Id = id;
            await repo.UpdateAsync(input, ct);
            return Results.Ok(input);
        });

        api.MapDelete("/discounts/{id:int}", async (int id, IDiscountRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        // ---- Customers -----------------------------------------------------
        api.MapGet("/customers", async (string? q, ICustomerRepository repo, CancellationToken ct) =>
        {
            var list = string.IsNullOrWhiteSpace(q)
                ? await repo.GetAllAsync(ct)
                : await repo.SearchAsync(q.Trim(), q.Trim(), ct);
            return Results.Ok(list);
        });

        api.MapGet("/customers/lookup", async (string phone, ICustomerRepository repo, CancellationToken ct) =>
        {
            var customer = string.IsNullOrWhiteSpace(phone) ? null : await repo.GetByPhoneAsync(phone.Trim(), ct);
            return Results.Ok(customer);
        });

        api.MapPost("/customers", async (CustomerRequest body, ICustomerRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(body.PhoneNumber)) return Results.BadRequest(new { error = "Số điện thoại không được trống." });
            var phone = body.PhoneNumber.Trim();
            var existing = await repo.GetByPhoneAsync(phone, ct);
            if (existing is not null) return Results.Conflict(new { error = "Số điện thoại đã tồn tại." });
            var customer = new Customer
            {
                Name = string.IsNullOrWhiteSpace(body.Name) ? null : body.Name!.Trim(),
                PhoneNumber = phone,
                Email = string.IsNullOrWhiteSpace(body.Email) ? null : body.Email!.Trim(),
                Address = string.IsNullOrWhiteSpace(body.Address) ? null : body.Address!.Trim(),
                Point = Math.Max(0, body.Point ?? 0)
            };
            await repo.AddAsync(customer, ct);
            var saved = await repo.GetByPhoneAsync(phone, ct);
            return Results.Created($"/api/customers/{Uri.EscapeDataString(phone)}", saved ?? customer);
        });

        api.MapPut("/customers/{phoneNumber}", async (string phoneNumber, CustomerRequest body, ICustomerRepository repo, CancellationToken ct) =>
        {
            var existing = await repo.GetByPhoneAsync(Uri.UnescapeDataString(phoneNumber), ct);
            if (existing is null) return Results.NotFound(new { error = "Không tìm thấy khách hàng." });
            existing.Name = string.IsNullOrWhiteSpace(body.Name) ? null : body.Name!.Trim();
            existing.Email = string.IsNullOrWhiteSpace(body.Email) ? null : body.Email!.Trim();
            existing.Address = string.IsNullOrWhiteSpace(body.Address) ? null : body.Address!.Trim();
            if (body.Point.HasValue) existing.Point = Math.Max(0, body.Point.Value);
            await repo.UpdateAsync(existing, ct);
            return Results.Ok(existing);
        });

        api.MapDelete("/customers/{phoneNumber}", async (string phoneNumber, ICustomerRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteByPhoneAsync(Uri.UnescapeDataString(phoneNumber), ct);
            return Results.NoContent();
        });

        // ---- Shifts --------------------------------------------------------
        api.MapGet("/shifts/current", async (string? username, IShiftSessionRepository repo, IConfiguration config, CancellationToken ct) =>
        {
            var user = string.IsNullOrWhiteSpace(username) ? StaffName(config) : username.Trim();
            return Results.Ok(await repo.GetCurrentAsync(user, ct));
        });

        api.MapGet("/shifts", async (string? date, IShiftSessionRepository repo, CancellationToken ct) =>
        {
            var day = DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                ? parsed
                : DateTime.Today;
            return Results.Ok(await repo.GetByDateAsync(day, ct));
        });

        api.MapPost("/shifts/start", async (ShiftStartRequest body, IShiftSessionRepository repo, IConfiguration config, CancellationToken ct) =>
        {
            var user = string.IsNullOrWhiteSpace(body.Username) ? StaffName(config) : body.Username!.Trim();
            var current = await repo.GetCurrentAsync(user, ct);
            if (current is not null) return Results.Conflict(new { error = "Ca làm việc đang mở." });
            var id = await repo.StartShiftAsync(user, Math.Max(0, body.OpeningCash), ct);
            var started = await repo.GetCurrentAsync(user, ct);
            return Results.Ok(started ?? new ShiftSession { Id = id, Username = user, OpeningCash = body.OpeningCash });
        });

        api.MapPost("/shifts/{id:int}/end", async (int id, ShiftEndRequest body, IShiftSessionRepository repo, CancellationToken ct) =>
        {
            await repo.EndShiftAsync(id, Math.Max(0, body.ClosingCash), ct);
            return Results.Ok(new { id, closingCash = body.ClosingCash });
        });

        // ---- Analytics / audit --------------------------------------------
        api.MapGet("/analytics/summary", async (string? from, string? to, IAnalyticsRepository analytics, INotebookRepository notebook, CancellationToken ct) =>
        {
            var fromDate = ParseDate(from) ?? DateTime.Today;
            var toDate = ParseDate(to) ?? DateTime.Today;
            if (toDate < fromDate) (fromDate, toDate) = (toDate, fromDate);
            var fromStr = fromDate.ToString("yyyy-MM-dd");
            var toStr = toDate.ToString("yyyy-MM-dd");
            var (fromUtc, toUtc) = LocalRangeUtc(fromDate, toDate);
            var summary = await analytics.GetSalesSummaryAsync(fromUtc, toUtc, ct);
            var topPos = await analytics.GetTopSellingAsync(fromUtc, toUtc, 50, ct);
            var hourly = await analytics.GetSalesByHourAsync(fromDate.Date, toDate.Date, ct);
            var salesLog = await notebook.GetDailySalesAsync(fromStr, toStr, ct);
            var finance = await notebook.GetFinanceAsync(fromStr, toStr, ct);

            var salesLogRevenue = salesLog.Sum(e => e.Quantity * e.UnitPrice);
            var salesLogCount = salesLog.Count;
            var totalRevenue = summary.TotalRevenue + salesLogRevenue;
            var averageTicket = summary.OrderCount > 0
                ? summary.AverageTicket
                : salesLogCount > 0 ? salesLogRevenue / salesLogCount : 0m;
            var averageBasis = summary.OrderCount > 0 ? "order" : salesLogCount > 0 ? "saleslog" : "none";

            var topMap = new Dictionary<string, (string Name, decimal Revenue)>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in topPos)
            {
                if (kv.Key is not { Length: > 0 }) continue;
                topMap[kv.Key] = (kv.Key, Convert.ToDecimal(kv.Value));
            }
            foreach (var e in salesLog)
            {
                var name = (e.ItemName ?? "").Trim();
                if (name.Length == 0) continue;
                var revenue = e.Quantity * e.UnitPrice;
                topMap[name] = topMap.TryGetValue(name, out var existing)
                    ? (existing.Name, existing.Revenue + revenue)
                    : (name, revenue);
            }
            var topSelling = topMap.Values
                .OrderByDescending(x => x.Revenue)
                .Take(10)
                .Select(x => new { name = x.Name, revenue = x.Revenue })
                .ToList();

            var financeIncome = finance.Sum(e => e.Income);
            var financeExpense = finance.Sum(e => e.Expense);
            return Results.Ok(new
            {
                from = fromStr,
                to = toStr,
                summary = new
                {
                    totalRevenue,
                    posRevenue = summary.TotalRevenue,
                    salesLogRevenue,
                    orderCount = summary.OrderCount,
                    salesLogCount,
                    averageTicket,
                    averageBasis
                },
                topSelling,
                hourly,
                finance = new
                {
                    income = financeIncome,
                    expense = financeExpense,
                    balance = financeIncome - financeExpense,
                    count = finance.Count
                }
            });
        });

        api.MapGet("/audit", async (int? limit, IAuditLogRepository repo, CancellationToken ct) =>
        {
            var entries = await repo.GetAsync(null, null, null, null, ct);
            return Results.Ok(entries.Take(Math.Clamp(limit ?? 50, 1, 200)));
        });

        // ---- Notebook modules: ledger, ingredients, daily sales, recipes ----
        api.MapGet("/finance", async (string? from, string? to, INotebookRepository repo, CancellationToken ct) =>
        {
            var entries = await repo.GetFinanceAsync(from, to, ct);
            return Results.Ok(new
            {
                entries,
                summary = new
                {
                    income = entries.Sum(e => e.Income),
                    expense = entries.Sum(e => e.Expense),
                    balance = entries.Sum(e => e.Income - e.Expense),
                    count = entries.Count
                }
            });
        });

        api.MapPost("/finance", async (FinanceEntry input, INotebookRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.EntryDate)) return Results.BadRequest(new { error = "Ngày không được trống." });
            if (input.Income < 0 || input.Expense < 0) return Results.BadRequest(new { error = "Thu và chi không được âm." });
            input.Id = 0;
            input.Description = string.IsNullOrWhiteSpace(input.Description) ? "Thu/chi" : input.Description.Trim();
            await repo.AddFinanceAsync(input, ct);
            return Results.Created($"/api/finance/{input.Id}", input);
        });

        api.MapPut("/finance/{id:int}", async (int id, FinanceEntry input, INotebookRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.EntryDate)) return Results.BadRequest(new { error = "Ngày không được trống." });
            if (input.Income < 0 || input.Expense < 0) return Results.BadRequest(new { error = "Thu và chi không được âm." });
            input.Id = id;
            input.Description = string.IsNullOrWhiteSpace(input.Description) ? "Thu/chi" : input.Description.Trim();
            return await repo.UpdateFinanceAsync(input, ct)
                ? Results.Ok(input)
                : Results.NotFound(new { error = "Không tìm thấy dòng thu/chi." });
        });

        api.MapDelete("/finance/{id:int}", async (int id, INotebookRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteFinanceAsync(id, ct);
            return Results.NoContent();
        });

        api.MapGet("/ingredients/catalog", async (INotebookRepository repo, CancellationToken ct) =>
            Results.Ok(await repo.GetIngredientCatalogAsync(ct)));

        api.MapGet("/ingredients", async (string? from, string? to, INotebookRepository repo, CancellationToken ct) =>
        {
            var entries = await repo.GetIngredientsAsync(from, to, ct);
            return Results.Ok(new
            {
                entries,
                summary = new
                {
                    count = entries.Count,
                    totalSpent = entries.Sum(e => e.TotalPrice),
                    totalQuantity = entries.Sum(e => e.Quantity),
                    expiringSoon = entries.Count(e => !string.IsNullOrWhiteSpace(e.ExpiryDate) && e.ExpiryDate != null
                        && string.CompareOrdinal(e.ExpiryDate, DateTime.Today.ToString("yyyy-MM-dd")) >= 0
                        && string.CompareOrdinal(e.ExpiryDate, DateTime.Today.AddDays(7).ToString("yyyy-MM-dd")) <= 0)
                }
            });
        });

        api.MapPost("/ingredients", async (IngredientEntry input, INotebookRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.ItemName)) return Results.BadRequest(new { error = "Tên nguyên liệu không được trống." });
            if (input.Quantity < 0 || input.UnitPrice < 0 || input.TotalPrice < 0) return Results.BadRequest(new { error = "Số lượng và giá không được âm." });
            if (input.TotalPrice <= 0 && input.Quantity > 0 && input.UnitPrice > 0) input.TotalPrice = input.Quantity * input.UnitPrice;
            input.Id = 0;
            input.ItemName = input.ItemName.Trim();
            await repo.AddIngredientAsync(input, ct);
            return Results.Created($"/api/ingredients/{input.Id}", input);
        });

        api.MapPut("/ingredients/{id:int}", async (int id, IngredientEntry input, INotebookRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.ItemName)) return Results.BadRequest(new { error = "Tên nguyên liệu không được trống." });
            if (input.Quantity < 0 || input.UnitPrice < 0 || input.TotalPrice < 0) return Results.BadRequest(new { error = "Số lượng và giá không được âm." });
            if (input.TotalPrice <= 0 && input.Quantity > 0 && input.UnitPrice > 0) input.TotalPrice = input.Quantity * input.UnitPrice;
            input.Id = id;
            input.ItemName = input.ItemName.Trim();
            return await repo.UpdateIngredientAsync(input, ct)
                ? Results.Ok(input)
                : Results.NotFound(new { error = "Không tìm thấy nguyên liệu." });
        });

        api.MapDelete("/ingredients/{id:int}", async (int id, INotebookRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteIngredientAsync(id, ct);
            return Results.NoContent();
        });

        api.MapGet("/sales-log", async (string? from, string? to, INotebookRepository repo, CancellationToken ct) =>
        {
            var entries = await repo.GetDailySalesAsync(from, to, ct);
            return Results.Ok(new
            {
                entries,
                summary = new
                {
                    totalQuantity = entries.Sum(e => e.Quantity),
                    totalRevenue = entries.Sum(e => e.LineTotal),
                    days = entries.Select(e => e.SaleDate).Distinct().Count(),
                    items = entries.Select(e => e.ItemName).Distinct().Count()
                }
            });
        });

        api.MapPost("/sales-log", async (DailySaleEntry input, INotebookRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.SaleDate)) return Results.BadRequest(new { error = "Ngày bán không được trống." });
            if (string.IsNullOrWhiteSpace(input.ItemName)) return Results.BadRequest(new { error = "Tên món không được trống." });
            if (input.Quantity <= 0) return Results.BadRequest(new { error = "Số lượng phải lớn hơn 0." });
            if (input.UnitPrice < 0) return Results.BadRequest(new { error = "Đơn giá không hợp lệ." });
            input.Id = 0;
            input.ItemName = input.ItemName.Trim();
            await repo.AddDailySaleAsync(input, ct);
            return Results.Created($"/api/sales-log/{input.Id}", input);
        });

        api.MapPut("/sales-log/{id:int}", async (int id, DailySaleEntry input, INotebookRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.SaleDate)) return Results.BadRequest(new { error = "Ngày bán không được trống." });
            if (string.IsNullOrWhiteSpace(input.ItemName)) return Results.BadRequest(new { error = "Tên món không được trống." });
            if (input.Quantity <= 0) return Results.BadRequest(new { error = "Số lượng phải lớn hơn 0." });
            if (input.UnitPrice < 0) return Results.BadRequest(new { error = "Đơn giá không hợp lệ." });
            input.Id = id;
            input.ItemName = input.ItemName.Trim();
            return await repo.UpdateDailySaleAsync(input, ct)
                ? Results.Ok(input)
                : Results.NotFound(new { error = "Không tìm thấy dòng bán hàng." });
        });

        api.MapDelete("/sales-log/{id:int}", async (int id, INotebookRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteDailySaleAsync(id, ct);
            return Results.NoContent();
        });

        api.MapGet("/recipes", async (INotebookRepository repo, CancellationToken ct) =>
        {
            var recipes = await repo.GetRecipesAsync(ct);
            return Results.Ok(recipes);
        });

        api.MapPost("/recipes", async (NotebookRecipe input, INotebookRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.Title)) return Results.BadRequest(new { error = "Tên công thức không được trống." });
            input.Id = 0;
            input.Title = input.Title.Trim();
            await repo.AddRecipeAsync(input, ct);
            return Results.Created($"/api/recipes/{input.Id}", input);
        });

        api.MapPut("/recipes/{id:int}", async (int id, NotebookRecipe input, INotebookRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.Title)) return Results.BadRequest(new { error = "Tên công thức không được trống." });
            input.Id = id;
            input.Title = input.Title.Trim();
            return await repo.UpdateRecipeAsync(input, ct)
                ? Results.Ok(input)
                : Results.NotFound(new { error = "Không tìm thấy công thức." });
        });

        api.MapDelete("/recipes/{id:int}", async (int id, INotebookRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteRecipeAsync(id, ct);
            return Results.NoContent();
        });
    }

    private static string StaffName(IConfiguration config)
    {
        var name = config["Staff:DisplayName"];
        return string.IsNullOrWhiteSpace(name) ? "HienXanh" : name.Trim();
    }

    private static decimal ParseDecimal(string? raw, decimal fallback)
        => decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static int ParseInt(string? raw, int fallback)
        => int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static DateTime? ParseDate(string? raw)
        => DateTime.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
            ? value
            : null;
    private static (DateTime FromUtc, DateTime ToUtc) LocalRangeUtc(DateTime fromDate, DateTime toDate)
    {
        var fromLocal = DateTime.SpecifyKind(fromDate.Date, DateTimeKind.Local);
        var toLocal = DateTime.SpecifyKind(toDate.Date.AddDays(1), DateTimeKind.Local);
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(fromLocal, TimeZoneInfo.Local);
        var toUtc = TimeZoneInfo.ConvertTimeToUtc(toLocal, TimeZoneInfo.Local).AddSeconds(-1);
        return (fromUtc, toUtc);
    }

    private static object ProjectItem(MenuItem i) => new
    {
        i.Id,
        i.Name,
        i.SellPrice,
        i.CapitalPrice,
        i.Quantity,
        i.CategoryId,
        i.ReorderLevel,
        isLowStock = i.ReorderLevel > 0 && i.Quantity <= i.ReorderLevel,
        hasImage = i.Image is { Length: > 0 },
        imageUrl = i.Image is { Length: > 0 } ? $"/api/menu-items/{i.Id}/image" : null
    };

    private static object ProjectOrderSummary(Order o, IReadOnlyList<OrderDetail> lines, Dictionary<int, string> tableNames) => new
    {
        o.Id,
        o.TotalPrice,
        o.CreatedAt,
        o.KitchenStatus,
        o.ServiceType,
        o.TableId,
        tableName = o.TableId.HasValue && tableNames.TryGetValue(o.TableId.Value, out var name) ? name : null,
        o.PhoneNumber,
        o.CustomerId,
        o.Note,
        o.DeliveryAddress,
        o.DeliveryFee,
        o.Subtotal,
        o.DiscountAmount,
        o.TaxAmount,
        o.PaymentMethod,
        o.AmountPaid,
        o.ChangeAmount,
        o.PointsRedeemed,
        o.CouponCode,
        itemCount = lines.Sum(l => l.Quantity),
        lines = lines.Select(l => new { l.Id, l.MenuItemId, l.Quantity, l.Price, l.IsCombo })
    };

    private static string? ValidateMenuItem(MenuItem input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) return "Tên sản phẩm không được trống.";
        if (input.SellPrice < 0) return "Giá bán không hợp lệ.";
        if (input.CapitalPrice < 0) return "Giá vốn không hợp lệ.";
        if (input.Quantity < 0) return "Tồn kho không hợp lệ.";
        if (input.CategoryId <= 0) return "Vui lòng chọn danh mục.";
        return null;
    }

    private static string? ValidateDiscount(Discount input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) return "Tên giảm giá không được trống.";
        if (input.Percentage <= 0 || input.Percentage > 100) return "Phần trăm giảm phải trong khoảng 1-100.";
        if (input.StartDate != default && input.EndDate != default && input.EndDate < input.StartDate)
            return "Ngày kết thúc phải sau ngày bắt đầu.";
        return null;
    }

    private static string OptionLabel(string type) => type switch
    {
        "temperature" => "Nóng / Đá",
        "ice" => "Đá",
        "sugar" => "Đường",
        "size" => "Size",
        "note" => "Ghi chú",
        _ => "Tuỳ chọn"
    };
}
