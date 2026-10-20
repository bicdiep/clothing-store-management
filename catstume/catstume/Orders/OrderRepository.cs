using System;
using System.Collections.Generic;
using Npgsql;
using NpgsqlTypes;
using catstume.Core;
using catstume.Orders.Models;

namespace catstume.Orders
{
    public sealed class OrderRepository
    {
        public List<OrderSummary> Search(string keyword, string status, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var results = new List<OrderSummary>();
            using var connection = Database.CreateConnection();
            connection.Open();

            string cleanKeyword = (keyword ?? string.Empty).Trim();
            string orderIdSearch = cleanKeyword.StartsWith("#") ? cleanKeyword.TrimStart('#') : cleanKeyword;

            using var command = new NpgsqlCommand(@"
                SELECT o.order_id, o.order_date, c.full_name, c.phone, o.status,
                       o.payment_method, o.total_amount,
                       COALESCE(SUM(oi.quantity), 0)::INT AS item_count,
                       o.note
                FROM orders o
                LEFT JOIN customers c ON c.customer_id = o.customer_id
                LEFT JOIN order_items oi ON oi.order_id = o.order_id
                WHERE (@status = '' OR o.status = @status)
                  AND (CAST(@fromDate AS TIMESTAMP) IS NULL OR o.order_date >= CAST(@fromDate AS TIMESTAMP))
                  AND (CAST(@exclusiveToDate AS TIMESTAMP) IS NULL OR o.order_date < CAST(@exclusiveToDate AS TIMESTAMP))
                  AND (@keyword = '' OR CAST(o.order_id AS TEXT) ILIKE @pattern
                       OR CAST(o.order_id AS TEXT) ILIKE @orderIdPattern
                       OR COALESCE(c.full_name, '') ILIKE @pattern
                       OR COALESCE(c.phone, '') ILIKE @pattern)
                GROUP BY o.order_id, c.full_name, c.phone, o.note
                ORDER BY o.order_date DESC, o.order_id DESC
                LIMIT 300", connection);
            command.Parameters.AddWithValue("status", status ?? string.Empty);
            command.Parameters.AddWithValue("keyword", cleanKeyword);
            command.Parameters.AddWithValue("pattern", "%" + cleanKeyword + "%");
            command.Parameters.AddWithValue("orderIdPattern", "%" + orderIdSearch + "%");
            command.Parameters.Add("fromDate", NpgsqlDbType.Timestamp).Value = (object?)fromDate?.Date ?? DBNull.Value;
            command.Parameters.Add("exclusiveToDate", NpgsqlDbType.Timestamp).Value = (object?)toDate?.Date.AddDays(1) ?? DBNull.Value;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new OrderSummary
                {
                    OrderId = reader.GetInt32(0),
                    OrderDate = reader.GetDateTime(1),
                    CustomerName = reader.IsDBNull(2) ? null : reader.GetString(2),
                    CustomerPhone = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Status = reader.GetString(4),
                    PaymentMethod = reader.GetString(5),
                    TotalAmount = reader.GetDecimal(6),
                    ItemCount = reader.GetInt32(7),
                    Note = reader.IsDBNull(8) ? null : reader.GetString(8)
                });
            }
            return results;
        }

        public List<OrderDetailLine> GetDetails(int orderId)
        {
            var results = new List<OrderDetailLine>();
            using var connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand(@"
                SELECT p.name, pv.sku, pv.size, pv.color, oi.quantity, oi.unit_price
                FROM order_items oi
                JOIN product_variants pv ON pv.variant_id = oi.variant_id
                JOIN products p ON p.product_id = pv.product_id
                WHERE oi.order_id = @orderId
                ORDER BY oi.order_item_id", connection);
            command.Parameters.AddWithValue("orderId", orderId);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new OrderDetailLine
                {
                    ProductName = reader.GetString(0),
                    Sku = reader.GetString(1),
                    Size = reader.GetString(2),
                    Color = reader.GetString(3),
                    Quantity = reader.GetInt32(4),
                    UnitPrice = reader.GetDecimal(5)
                });
            }
            return results;
        }
    }
}
