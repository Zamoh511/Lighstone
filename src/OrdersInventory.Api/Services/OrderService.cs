using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using OrdersInventory.Api.Data;
using OrdersInventory.Api.DTOs;
using OrdersInventory.Api.Models;

namespace OrdersInventory.Api.Services;

public interface IOrderService
{
    Task<(bool Accepted, string Reason)> SubmitOrderAsync(OrderSubmitDto dto);
}

public class OrderService : IOrderService
{
    private readonly OrdersDbContext _db;
    private readonly ILogger<OrderService> _logger;

    public OrderService(OrdersDbContext db, ILogger<OrderService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<(bool Accepted, string Reason)> SubmitOrderAsync(OrderSubmitDto dto)
    {
        using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var order = new Order
            {
                ExternalOrderId = dto.ExternalOrderId,
                PlacedAt = dto.PlacedAt,
                Status = OrderStatus.Pending
            };

            _db.Orders.Add(order);
            await _db.SaveChangesAsync(); // may throw unique constraint violation

            // For each item, attempt conditional update to decrement stock
            foreach (var item in dto.Items)
            {
                var rows = await _db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Products SET Stock = Stock - {item.Qty} WHERE Sku = {item.Sku} AND Stock >= {item.Qty}");
                if (rows == 0)
                {
                    // insufficient stock
                    order.Status = OrderStatus.Rejected;
                    _db.Orders.Update(order);
                    await _db.SaveChangesAsync();
                    await tx.RollbackAsync();

                    _logger.LogWarning("Order {OrderId} rejected for insufficient stock: {ExternalOrderId}", order.Id, dto.ExternalOrderId);
                    return (false, "insufficient_stock");
                }

                // find product id (must exist)
                var product = await _db.Products.SingleAsync(p => p.Sku == item.Sku);
                var oi = new OrderItem
                {
                    OrderId = order.Id,
                    ProductId = product.Id,
                    Sku = product.Sku,
                    Quantity = item.Qty,
                    UnitPrice = item.UnitPrice
                };
                _db.OrderItems.Add(oi);
            }

            order.Status = OrderStatus.Accepted;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            _logger.LogInformation("Order accepted: {ExternalOrderId}", dto.ExternalOrderId);
            return (true, "accepted");
        }
        catch (DbUpdateException dbEx)
        {
            // detect unique constraint violation on ExternalOrderId
            if (IsUniqueConstraintViolation(dbEx))
            {
                await tx.RollbackAsync();
                _logger.LogInformation("Duplicate order received: {ExternalOrderId}", dto.ExternalOrderId);
                return (false, "duplicate");
            }

            _logger.LogError(dbEx, "DbUpdateException while processing order {ExternalOrderId}", dto.ExternalOrderId);
            await tx.RollbackAsync();
            throw;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        if (ex.InnerException is SqlException sqlEx)
        {
            // 2627: Violation of primary key or unique constraint
            // 2601: Cannot insert duplicate key row in object
            return sqlEx.Number == 2627 || sqlEx.Number == 2601;
        }
        return false;
    }
}
