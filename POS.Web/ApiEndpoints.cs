using System.Globalization;
using Microsoft.Extensions.Configuration;
using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Application.Features.Checkout;
using POS.Application.Features.Orders;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Core.Services;
using POS.Web.Services;

namespace POS.Web;

public sealed record KitchenStatusRequest(string Status);
public sealed record CustomerRequest(string? Name, string PhoneNumber, string? Email, string? Address, int? Point);
public sealed record ShiftStartRequest(string? Username, decimal OpeningCash);
public sealed record ShiftEndRequest(decimal ClosingCash);
public sealed record RefundRequest(decimal Amount, string? Method, string? Reason, string? Username);
public sealed record IngredientConversionInput(string? FromUnit, string? ToUnit, decimal Factor);
public sealed record IngredientConversionsRequest(List<IngredientConversionInput>? Conversions);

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
        })).AllowAnonymous();

        api.MapGet("/bootstrap", async (
            IConfiguration config,
            ICategoryRepository categories,
            IMenuItemRepository items,
            IProductOptionRepository optionGroups,
            IDiscountRepository discounts,
            ISalesReportService salesReport,
            IRecipeCostService costService,
            CancellationToken ct) =>
        {
            var allCategories = await categories.GetAllAsync(ct);
            var allItems = await items.GetAllAsync(ct);
            var allOptions = await optionGroups.GetOptionGroupsAsync(ct);
            var optionLinks = await optionGroups.GetOptionGroupIdsByMenuItemAsync(ct);
            var allDiscounts = await discounts.GetAllAsync(ct);
            var costsByMenuItem = await GetMenuCostMapAsync(costService, ct);
            var todayReport = await salesReport.GetReportAsync(DateTime.Today, DateTime.Today, ct);
            var staffName = StaffName(config);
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
                items = allItems.Select(i => ProjectItem(i, costsByMenuItem.TryGetValue(i.Id, out var rc) ? rc : null, optionLinks.TryGetValue(i.Id, out var links) ? links : null)),
                optionGroups = allOptions.Select(g => new
                {
                    g.Id, g.Name, g.OptionType,
                    values = g.Values.Select(v => new { v.Id, v.Name, v.ExtraPrice, v.IsDefault })
                }),
                discounts = allDiscounts.Select(d => new
                {
                    d.Id, d.Name, d.Description, d.Percentage, d.IsDisabled,
                    d.StartDate, d.EndDate, d.IsActive
                }),
                todaySummary = new
                {
                    totalRevenue = todayReport.Summary.TotalRevenue,
                    posRevenue = todayReport.Summary.PosRevenue,
                    salesLogRevenue = todayReport.Summary.SalesLogRevenue,
                    orderCount = todayReport.Summary.OrderCount,
                    salesLogCount = todayReport.Summary.SalesLogCount,
                    salesLogExcludedCount = todayReport.Summary.SalesLogExcludedCount,
                    salesLogAutoExcludedCount = todayReport.Summary.SalesLogAutoExcludedCount,
                    averageTicket = todayReport.Summary.AverageTicket
                }
            });
        });

        // ---- Menu items ----------------------------------------------------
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

        // ---- Categories ----------------------------------------------------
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
            var optionGroups = await productOptions.GetOptionGroupsAsync(ct);
            var optionLookup = OrderOptionLabels.BuildLookup(optionGroups);
            var lineViews = new List<object>();
            foreach (var d in detailList)
            {
                var item = await items.GetByIdAsync(d.MenuItemId, ct);
                var detailOptions = await optionRepo.GetByOrderDetailIdAsync(d.Id, ct);
                var optionViews = new List<object>();
                foreach (var opt in detailOptions)
                {
                    var (optionLabel, optionValue) = OrderOptionLabels.Resolve(opt, optionLookup);
                    optionViews.Add(new
                    {
                        opt.OptionType,
                        label = optionLabel,
                        opt.Note,
                        valueName = optionValue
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

        api.MapPost("/orders/checkout", async (HttpContext http, CheckoutRequest request, LegacyCheckoutRequestAdapter adapter, CheckoutHandler handler, IConfiguration config, CancellationToken ct) =>
        {
            var actor = string.IsNullOrWhiteSpace(http.User.Identity?.Name) ? StaffName(config) : http.User.Identity!.Name!;
            var adapted = adapter.Adapt(request, actor);
            if (!adapted.IsSuccess)
            {
                if (adapted.Error!.Code == "validation") throw new ValidationException(adapted.Error.Message);
                return Results.BadRequest(new { error = adapted.Error.Message });
            }
            var result = await handler.HandleAsync(adapted.Value!, actor, ct);
            if (!result.IsSuccess)
            {
                if (result.Error!.Code == "validation") throw new ValidationException(result.Error.Message);
                if (result.Error.Code == "idempotency_conflict") return Results.Conflict(new { error = result.Error.Message, code = result.Error.Code });
                if (result.Error.Code == "out_of_stock") return Results.Conflict(new { error = result.Error.Message, code = result.Error.Code });
                if (result.Error.Code == "insufficient_payment") return Results.BadRequest(new { error = result.Error.Message, code = result.Error.Code });
                return Results.BadRequest(new { error = result.Error.Message, code = result.Error.Code });
            }
            var exec = result.Value!;
            return Results.Ok(new { result = exec.Result, receipt = exec.Receipt });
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
            HttpContext http,
            RefundRequest body,
            RefundOrderHandler handler,
            IConfiguration config,
            CancellationToken ct) =>
        {
            var actor = string.IsNullOrWhiteSpace(http.User.Identity?.Name) ? StaffName(config) : http.User.Identity!.Name!;
            var result = await handler.HandleAsync(new RefundOrderRequest(id, body.Amount, body.Method, body.Reason, actor), ct);
            if (!result.IsSuccess)
            {
                var err = result.Error!;
                return err.Code switch
                {
                    "not_found" => Results.NotFound(new { error = err.Message }),
                    "validation" => Results.BadRequest(new { error = err.Message }),
                    _ => Results.Conflict(new { error = err.Message, code = err.Code })
                };
            }
            return Results.Ok(result.Value);
        });
        // ---- Discounts -----------------------------------------------------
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
        api.MapGet("/analytics/summary", async (string? from, string? to, ISalesReportService salesReport, CancellationToken ct) =>
        {
            var fromDate = ParseDate(from) ?? DateTime.Today;
            var toDate = ParseDate(to) ?? DateTime.Today;
            if (toDate < fromDate) (fromDate, toDate) = (toDate, fromDate);
            return Results.Ok(await salesReport.GetReportAsync(fromDate, toDate, ct));
        });
        // ---- Notebook modules: ledger, ingredients, daily sales, recipes ----
        api.MapGet("/finance", async (string? from, string? to, IFinanceRepository repo, CancellationToken ct) =>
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

        api.MapPost("/finance", async (FinanceEntry input, IFinanceRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.EntryDate)) return Results.BadRequest(new { error = "Ngày không được trống." });
            if (input.Income < 0 || input.Expense < 0) return Results.BadRequest(new { error = "Thu và chi không được âm." });
            input.Id = 0;
            input.Description = string.IsNullOrWhiteSpace(input.Description) ? "Thu/chi" : input.Description.Trim();
            await repo.AddFinanceAsync(input, ct);
            return Results.Created($"/api/finance/{input.Id}", input);
        });

        api.MapPut("/finance/{id:int}", async (int id, FinanceEntry input, IFinanceRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.EntryDate)) return Results.BadRequest(new { error = "Ngày không được trống." });
            if (input.Income < 0 || input.Expense < 0) return Results.BadRequest(new { error = "Thu và chi không được âm." });
            input.Id = id;
            input.Description = string.IsNullOrWhiteSpace(input.Description) ? "Thu/chi" : input.Description.Trim();
            return await repo.UpdateFinanceAsync(input, ct)
                ? Results.Ok(input)
                : Results.NotFound(new { error = "Không tìm thấy dòng thu/chi." });
        });

        api.MapDelete("/finance/{id:int}", async (int id, IFinanceRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteFinanceAsync(id, ct);
            return Results.NoContent();
        });

        api.MapGet("/ingredients/catalog", async (IIngredientRepository repo, CancellationToken ct) =>
            Results.Ok(await repo.GetIngredientCatalogAsync(ct)));
        api.MapPut("/ingredients/{id:int}/conversions", async (int id, IngredientConversionsRequest body, IIngredientRepository repo, IRecipeCostService costService, CancellationToken ct) =>
        {
            var conversions = new List<IngredientConversion>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var input in body.Conversions ?? new List<IngredientConversionInput>())
            {
                var from = (input.FromUnit ?? "").Trim();
                var to = (input.ToUnit ?? "").Trim();
                if (from.Length == 0 || to.Length == 0)
                    return Results.BadRequest(new { error = "Đơn vị không được trống." });
                if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
                    return Results.BadRequest(new { error = "Hai đơn vị quy đổi phải khác nhau." });
                if (input.Factor <= 0)
                    return Results.BadRequest(new { error = "Hệ số quy đổi phải lớn hơn 0." });
                if (!seen.Add(from + "|" + to)) continue;
                conversions.Add(new IngredientConversion
                {
                    IngredientId = id,
                    FromUnit = from,
                    ToUnit = to,
                    Factor = input.Factor
                });
            }
            var ok = await repo.ReplaceIngredientConversionsAsync(id, conversions, ct);
            if (ok) await costService.RefreshMenuCostsAsync(ct);
            return ok ? Results.Ok(conversions) : Results.NotFound(new { error = "Không tìm thấy nguyên liệu." });
        });

        api.MapGet("/ingredients", async (string? from, string? to, IIngredientRepository repo, CancellationToken ct) =>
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

        api.MapPost("/ingredients", async (IngredientEntry input, IIngredientRepository repo, IRecipeCostService costService, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.ItemName)) return Results.BadRequest(new { error = "Tên nguyên liệu không được trống." });
            if (input.Quantity < 0 || input.UnitPrice < 0 || input.TotalPrice < 0) return Results.BadRequest(new { error = "Số lượng và giá không được âm." });
            if (input.TotalPrice <= 0 && input.Quantity > 0 && input.UnitPrice > 0) input.TotalPrice = input.Quantity * input.UnitPrice;
            input.Id = 0;
            input.ItemName = input.ItemName.Trim();
            await repo.AddIngredientAsync(input, ct);
            await costService.RefreshMenuCostsAsync(ct);
            return Results.Created($"/api/ingredients/{input.Id}", input);
        });

        api.MapPut("/ingredients/{id:int}", async (int id, IngredientEntry input, IIngredientRepository repo, IRecipeCostService costService, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.ItemName)) return Results.BadRequest(new { error = "Tên nguyên liệu không được trống." });
            if (input.Quantity < 0 || input.UnitPrice < 0 || input.TotalPrice < 0) return Results.BadRequest(new { error = "Số lượng và giá không được âm." });
            if (input.TotalPrice <= 0 && input.Quantity > 0 && input.UnitPrice > 0) input.TotalPrice = input.Quantity * input.UnitPrice;
            input.Id = id;
            input.ItemName = input.ItemName.Trim();
            if (!await repo.UpdateIngredientAsync(input, ct))
                return Results.NotFound(new { error = "Không tìm thấy nguyên liệu." });
            await costService.RefreshMenuCostsAsync(ct);
            return Results.Ok(input);
        });

        api.MapDelete("/ingredients/{id:int}", async (int id, IIngredientRepository repo, IRecipeCostService costService, CancellationToken ct) =>
        {
            await repo.DeleteIngredientAsync(id, ct);
            await costService.RefreshMenuCostsAsync(ct);
            return Results.NoContent();
        });

        api.MapGet("/sales-log", async (string? from, string? to, ISalesLogRepository repo, CancellationToken ct) =>
        {
            var entries = await repo.GetDailySalesAsync(from, to, ct);
            var counted = entries.Where(e => e.CountsInReport()).ToList();
            return Results.Ok(new
            {
                entries,
                summary = new
                {
                    totalQuantity = entries.Sum(e => e.Quantity),
                    totalRevenue = entries.Sum(e => e.LineTotal),
                    countedRevenue = counted.Sum(e => e.LineTotal),
                    countedQuantity = counted.Sum(e => e.Quantity),
                    excludedCount = entries.Count - counted.Count,
                    autoExcludedCount = entries.Count(e => !e.CountsInReport() && e.ReportMode == "auto"),
                    days = entries.Select(e => e.SaleDate).Distinct().Count(),
                    items = entries.Select(e => e.ItemName).Distinct().Count()
                }
            });
        });

        api.MapPost("/sales-log", async (DailySaleEntry input, ISalesLogRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.SaleDate)) return Results.BadRequest(new { error = "Ngày bán không được trống." });
            if (string.IsNullOrWhiteSpace(input.ItemName)) return Results.BadRequest(new { error = "Tên món không được trống." });
            if (input.Quantity <= 0) return Results.BadRequest(new { error = "Số lượng phải lớn hơn 0." });
            if (input.UnitPrice < 0) return Results.BadRequest(new { error = "Đơn giá không hợp lệ." });
            var mode = (input.ReportMode ?? "").Trim().ToLowerInvariant();
            if (mode.Length == 0) mode = "auto";
            if (mode is not ("auto" or "include" or "exclude")) return Results.BadRequest(new { error = "Chế độ tính báo cáo không hợp lệ." });
            input.ReportMode = mode;
            input.Id = 0;
            input.ItemName = input.ItemName.Trim();
            await repo.AddDailySaleAsync(input, ct);
            return Results.Created($"/api/sales-log/{input.Id}", input);
        });

        api.MapPut("/sales-log/{id:int}", async (int id, DailySaleEntry input, ISalesLogRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.SaleDate)) return Results.BadRequest(new { error = "Ngày bán không được trống." });
            if (string.IsNullOrWhiteSpace(input.ItemName)) return Results.BadRequest(new { error = "Tên món không được trống." });
            if (input.Quantity <= 0) return Results.BadRequest(new { error = "Số lượng phải lớn hơn 0." });
            if (input.UnitPrice < 0) return Results.BadRequest(new { error = "Đơn giá không hợp lệ." });
            var mode = (input.ReportMode ?? "").Trim().ToLowerInvariant();
            if (mode.Length == 0) mode = "auto";
            if (mode is not ("auto" or "include" or "exclude")) return Results.BadRequest(new { error = "Chế độ tính báo cáo không hợp lệ." });
            input.ReportMode = mode;
            input.Id = id;
            input.ItemName = input.ItemName.Trim();
            return await repo.UpdateDailySaleAsync(input, ct)
                ? Results.Ok(input)
                : Results.NotFound(new { error = "Không tìm thấy dòng bán hàng." });
        });

        api.MapDelete("/sales-log/{id:int}", async (int id, ISalesLogRepository repo, CancellationToken ct) =>
        {
            await repo.DeleteDailySaleAsync(id, ct);
            return Results.NoContent();
        });

        api.MapGet("/recipes", async (IRecipeRepository repo, IRecipeCostService costService, CancellationToken ct) =>
        {
            var recipes = await repo.GetRecipesAsync(ct);
            var costResults = await costService.GetRecipeCostsAsync(ct);
            var costsByRecipe = costResults.GroupBy(c => c.RecipeId).ToDictionary(g => g.Key, g => g.First());
            foreach (var recipe in recipes)
            {
                if (!costsByRecipe.TryGetValue(recipe.Id, out var cost)) continue;
                recipe.KnownCost = cost.KnownCost;
                recipe.TotalCost = cost.TotalCost;
                recipe.CostComplete = cost.Complete;
                recipe.MissingCostCount = cost.MissingCount;
                var lines = cost.Lines.GroupBy(l => l.LineId).ToDictionary(g => g.Key, g => g.First());
                foreach (var item in recipe.Items)
                {
                    if (!lines.TryGetValue(item.Id, out var line)) continue;
                    item.LineCost = line.Cost;
                    item.CostReason = line.Reason;
                    item.CostPurchaseUnit = line.PurchaseUnit;
                }
            }
            return Results.Ok(recipes);
        });
        api.MapPost("/recipes", async (NotebookRecipe input, IRecipeRepository repo, IRecipeCostService costService, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.Title)) return Results.BadRequest(new { error = "Tên công thức không được trống." });
            input.Id = 0;
            input.Title = input.Title.Trim();
            await repo.AddRecipeAsync(input, ct);
            await costService.RefreshMenuCostsAsync(ct);
            return Results.Created($"/api/recipes/{input.Id}", input);
        });
        api.MapPut("/recipes/{id:int}", async (int id, NotebookRecipe input, IRecipeRepository repo, IRecipeCostService costService, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(input.Title)) return Results.BadRequest(new { error = "Tên công thức không được trống." });
            input.Id = id;
            input.Title = input.Title.Trim();
            if (!await repo.UpdateRecipeAsync(input, ct))
                return Results.NotFound(new { error = "Không tìm thấy công thức." });
            await costService.RefreshMenuCostsAsync(ct);
            return Results.Ok(input);
        });
        api.MapDelete("/recipes/{id:int}", async (int id, IRecipeRepository repo, IRecipeCostService costService, CancellationToken ct) =>
        {
            await repo.DeleteRecipeAsync(id, ct);
            await costService.RefreshMenuCostsAsync(ct);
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

    private static async Task<Dictionary<int, RecipeCostResult>> GetMenuCostMapAsync(IRecipeCostService costService, CancellationToken ct)
    {
        var results = await costService.GetRecipeCostsAsync(ct);
        return results
            .Where(r => r.MenuItemId.HasValue)
            .GroupBy(r => r.MenuItemId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Complete).First());
    }
    private static object ProjectItem(MenuItem i, RecipeCostResult? recipeCost = null, IReadOnlyList<int>? optionGroupIds = null)
    {
        var derivedCost = recipeCost is { Complete: true } ? recipeCost.TotalCost : null;
        var effectiveCost = i.CostOverride ?? derivedCost;
        var hasBinaryImage = i.Image is { Length: > 0 };
        return new
        {
            i.Id,
            i.Name,
            i.SellPrice,
            costPrice = effectiveCost,
            costOverride = i.CostOverride,
            recipeCost = derivedCost,
            costComplete = recipeCost?.Complete ?? false,
            i.Quantity,
            i.CategoryId,
            i.ReorderLevel,
            isLowStock = i.ReorderLevel > 0 && i.Quantity <= i.ReorderLevel,
            hasImage = hasBinaryImage,
            imagePath = i.ImagePath,
            imageUrl = hasBinaryImage
                ? $"/api/menu-items/{i.Id}/image"
                : (string.IsNullOrWhiteSpace(i.ImagePath) ? null : i.ImagePath),
            optionGroupIds = optionGroupIds ?? new List<int>()
        };
    }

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
        if (input.CostOverride is < 0) return "Giá vốn tuỳ chỉnh không hợp lệ.";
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

}
