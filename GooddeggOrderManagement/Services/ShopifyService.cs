using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;
using GooddeggOrderManagement.Models;

namespace GooddeggOrderManagement.Services;

public class ShopifyService
{
    private static readonly HttpClient Http = new();

    public async Task<List<ShopifyOrderItem>> GetOrdersAsync(string shopDomain, string accessToken, string apiVersion, int limit = 50)
    {
        string sanitizedDomain = NormalizeShopDomain(shopDomain);
        string sanitizedVersion = string.IsNullOrWhiteSpace(apiVersion) ? "2025-10" : apiVersion.Trim();
        string url = $"https://{sanitizedDomain}/admin/api/{sanitizedVersion}/orders.json?status=any&limit={Math.Clamp(limit, 1, 250)}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("X-Shopify-Access-Token", accessToken.Trim());

        using HttpResponseMessage response = await Http.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Shopify API error {(int)response.StatusCode}: {body}");
        }

        using JsonDocument document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("orders", out JsonElement ordersElement) || ordersElement.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var orders = new List<ShopifyOrderItem>();
        foreach (JsonElement order in ordersElement.EnumerateArray())
        {
            string firstName = string.Empty;
            string lastName = string.Empty;
            string email = GetString(order, "email");

            if (order.TryGetProperty("customer", out JsonElement customer) && customer.ValueKind == JsonValueKind.Object)
            {
                firstName = GetString(customer, "first_name");
                lastName = GetString(customer, "last_name");
                if (string.IsNullOrWhiteSpace(email))
                {
                    email = GetString(customer, "email");
                }
            }

            string customerName = $"{firstName} {lastName}".Trim();
            if (string.IsNullOrWhiteSpace(customerName))
            {
                customerName = "N/A";
            }

            string fulfillmentStatus = GetString(order, "fulfillment_status");
            if (string.IsNullOrWhiteSpace(fulfillmentStatus))
            {
                fulfillmentStatus = "unfulfilled";
            }

            string customerPhone = GetString(order, "phone");
            if (string.IsNullOrWhiteSpace(customerPhone) && customer.ValueKind == JsonValueKind.Object)
            {
                customerPhone = GetString(customer, "phone");
            }

            orders.Add(new ShopifyOrderItem
            {
                OrderId = GetString(order, "id"),
                OrderName = GetString(order, "name"),
                CreatedAt = GetString(order, "created_at"),
                ProcessedAt = GetString(order, "processed_at"),
                CustomerName = customerName,
                Email = email,
                Phone = customerPhone,
                FinancialStatus = GetString(order, "financial_status"),
                FulfillmentStatus = fulfillmentStatus,
                Currency = GetString(order, "currency"),
                TotalPrice = GetString(order, "total_price"),
                SubtotalPrice = GetString(order, "subtotal_price"),
                TotalTax = GetString(order, "total_tax"),
                TotalDiscounts = GetString(order, "total_discounts"),
                ShippingAddress = BuildAddress(order, "shipping_address"),
                BillingAddress = BuildAddress(order, "billing_address"),
                ShippingMethod = BuildShippingMethods(order),
                Note = GetString(order, "note"),
                Tags = GetString(order, "tags"),
                LandingSite = GetString(order, "landing_site"),
                ReferringSite = GetString(order, "referring_site")
            });
        }

        return orders;
    }

    public async Task<ShopifyOrderItem?> GetOrderByNumberAsync(string shopDomain, string accessToken, string apiVersion, string orderNumber)
    {
        string sanitizedDomain = NormalizeShopDomain(shopDomain);
        string sanitizedVersion = string.IsNullOrWhiteSpace(apiVersion) ? "2025-10" : apiVersion.Trim();
        string raw = orderNumber.Trim();
        string withHash = raw.StartsWith('#') ? raw : $"#{raw}";
        string withoutHash = raw.TrimStart('#');
        var candidates = new[] { raw, withHash, withoutHash }.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var orders = new List<ShopifyOrderItem>();

        foreach (string target in candidates)
        {
            string url = $"https://{sanitizedDomain}/admin/api/{sanitizedVersion}/orders.json?status=any&name={Uri.EscapeDataString(target)}&limit=5";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.Add("X-Shopify-Access-Token", accessToken.Trim());

            using HttpResponseMessage response = await Http.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Shopify API error {(int)response.StatusCode}: {body}");
            }

            using JsonDocument document = JsonDocument.Parse(body);
            if (!document.RootElement.TryGetProperty("orders", out JsonElement ordersElement) || ordersElement.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (JsonElement order in ordersElement.EnumerateArray())
            {
            string firstName = string.Empty;
            string lastName = string.Empty;
            string email = GetString(order, "email");

            if (order.TryGetProperty("customer", out JsonElement customer) && customer.ValueKind == JsonValueKind.Object)
            {
                firstName = GetString(customer, "first_name");
                lastName = GetString(customer, "last_name");
                if (string.IsNullOrWhiteSpace(email))
                {
                    email = GetString(customer, "email");
                }
            }

            string customerName = $"{firstName} {lastName}".Trim();
            if (string.IsNullOrWhiteSpace(customerName))
            {
                customerName = "N/A";
            }

            string fulfillmentStatus = GetString(order, "fulfillment_status");
            if (string.IsNullOrWhiteSpace(fulfillmentStatus))
            {
                fulfillmentStatus = "unfulfilled";
            }

            string customerPhone = GetString(order, "phone");
            if (string.IsNullOrWhiteSpace(customerPhone) && customer.ValueKind == JsonValueKind.Object)
            {
                customerPhone = GetString(customer, "phone");
            }

                orders.Add(new ShopifyOrderItem
                {
                    OrderId = GetString(order, "id"),
                    OrderName = GetString(order, "name"),
                    CreatedAt = GetString(order, "created_at"),
                    ProcessedAt = GetString(order, "processed_at"),
                    CustomerName = customerName,
                    Email = email,
                    Phone = customerPhone,
                    FinancialStatus = GetString(order, "financial_status"),
                    FulfillmentStatus = fulfillmentStatus,
                    Currency = GetString(order, "currency"),
                    TotalPrice = GetString(order, "total_price"),
                    SubtotalPrice = GetString(order, "subtotal_price"),
                    TotalTax = GetString(order, "total_tax"),
                    TotalDiscounts = GetString(order, "total_discounts"),
                    ShippingAddress = BuildAddress(order, "shipping_address"),
                    BillingAddress = BuildAddress(order, "billing_address"),
                    ShippingMethod = BuildShippingMethods(order),
                    Note = GetString(order, "note"),
                    Tags = GetString(order, "tags"),
                    LandingSite = GetString(order, "landing_site"),
                    ReferringSite = GetString(order, "referring_site")
                });
            }
        }

        ShopifyOrderItem? exactHash = orders.FirstOrDefault(x => string.Equals(x.OrderName, withHash, StringComparison.OrdinalIgnoreCase));
        if (exactHash is not null)
        {
            return exactHash;
        }

        ShopifyOrderItem? exactRaw = orders.FirstOrDefault(x => string.Equals(x.OrderName, raw, StringComparison.OrdinalIgnoreCase));
        return exactRaw ?? orders.FirstOrDefault();
    }

    public string BuildAuthorizationUrl(string shopDomain, string clientId, string scopes, string redirectUri, string state)
    {
        string sanitizedDomain = NormalizeShopDomain(shopDomain);
        string scope = string.IsNullOrWhiteSpace(scopes) ? "read_orders" : scopes.Trim();

        return $"https://{sanitizedDomain}/admin/oauth/authorize" +
               $"?client_id={Uri.EscapeDataString(clientId.Trim())}" +
               $"&scope={Uri.EscapeDataString(scope)}" +
               $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
               $"&state={Uri.EscapeDataString(state)}";
    }

    public async Task<string> ExchangeCodeForAccessTokenAsync(string shopDomain, string clientId, string clientSecret, string code)
    {
        string sanitizedDomain = NormalizeShopDomain(shopDomain);
        string url = $"https://{sanitizedDomain}/admin/oauth/access_token";

        using var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("client_id", clientId.Trim()),
            new KeyValuePair<string, string>("client_secret", clientSecret.Trim()),
            new KeyValuePair<string, string>("code", code.Trim())
        ]);

        using HttpResponseMessage response = await Http.PostAsync(url, content);
        string body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Token exchange failed {(int)response.StatusCode}: {body}");
        }

        using JsonDocument doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("access_token", out JsonElement tokenElement))
        {
            throw new InvalidOperationException("Shopify response did not include access_token.");
        }

        return tokenElement.GetString() ?? string.Empty;
    }

    public bool ValidateCallbackHmac(Dictionary<string, string> callbackParams, string clientSecret)
    {
        if (!callbackParams.TryGetValue("hmac", out string? receivedHmac) || string.IsNullOrWhiteSpace(receivedHmac))
        {
            return false;
        }

        var filtered = callbackParams
            .Where(x => !string.Equals(x.Key, "hmac", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(x.Key, "signature", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => $"{x.Key}={x.Value}");

        string message = string.Join("&", filtered);
        byte[] keyBytes = Encoding.UTF8.GetBytes(clientSecret.Trim());
        byte[] messageBytes = Encoding.UTF8.GetBytes(message);

        using var hmac = new HMACSHA256(keyBytes);
        byte[] hash = hmac.ComputeHash(messageBytes);
        string computed = Convert.ToHexString(hash).ToLowerInvariant();

        return string.Equals(computed, receivedHmac.Trim().ToLowerInvariant(), StringComparison.Ordinal);
    }

    private static string NormalizeShopDomain(string input)
    {
        string value = input.Trim();
        value = value.Replace("https://", string.Empty, StringComparison.OrdinalIgnoreCase);
        value = value.Replace("http://", string.Empty, StringComparison.OrdinalIgnoreCase);
        value = value.TrimEnd('/');

        if (!value.Contains('.'))
        {
            value = $"{value}.myshopify.com";
        }

        return value;
    }

    private static string GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value))
        {
            return string.Empty;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Number => value.ToString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => string.Empty
        };
    }

    private static string BuildAddress(JsonElement order, string propertyName)
    {
        if (!order.TryGetProperty(propertyName, out JsonElement addr) || addr.ValueKind != JsonValueKind.Object)
        {
            return string.Empty;
        }

        string name = $"{GetString(addr, "first_name")} {GetString(addr, "last_name")}".Trim();
        string line1 = GetString(addr, "address1");
        string line2 = GetString(addr, "address2");
        string city = GetString(addr, "city");
        string province = GetString(addr, "province");
        string zip = GetString(addr, "zip");
        string country = GetString(addr, "country");
        string phone = GetString(addr, "phone");

        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(name)) parts.Add(name);
        if (!string.IsNullOrWhiteSpace(line1)) parts.Add(line1);
        if (!string.IsNullOrWhiteSpace(line2)) parts.Add(line2);
        var cityParts = new List<string> { city, province, zip }.Where(x => !string.IsNullOrWhiteSpace(x));
        parts.Add(string.Join(", ", cityParts));
        if (!string.IsNullOrWhiteSpace(country)) parts.Add(country);
        if (!string.IsNullOrWhiteSpace(phone)) parts.Add($"Phone: {phone}");

        return string.Join(" | ", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    private static string BuildShippingMethods(JsonElement order)
    {
        if (!order.TryGetProperty("shipping_lines", out JsonElement lines) || lines.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var methods = new List<string>();
        foreach (JsonElement line in lines.EnumerateArray())
        {
            string title = GetString(line, "title");
            string carrier = GetString(line, "carrier_identifier");
            string price = GetString(line, "price");
            string item = $"{title}".Trim();
            if (!string.IsNullOrWhiteSpace(carrier))
            {
                item = $"{item} ({carrier})";
            }

            if (!string.IsNullOrWhiteSpace(price))
            {
                item = $"{item} - {price}";
            }

            if (!string.IsNullOrWhiteSpace(item))
            {
                methods.Add(item);
            }
        }

        return string.Join(", ", methods);
    }
}
