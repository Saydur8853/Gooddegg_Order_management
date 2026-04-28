namespace GooddeggOrderManagement.Models;

public class ShopifyOrderItem
{
    public string OrderId { get; set; } = string.Empty;
    public string OrderName { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
    public string ProcessedAt { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string FinancialStatus { get; set; } = string.Empty;
    public string FulfillmentStatus { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public string TotalPrice { get; set; } = string.Empty;
    public string SubtotalPrice { get; set; } = string.Empty;
    public string TotalTax { get; set; } = string.Empty;
    public string TotalDiscounts { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string BillingAddress { get; set; } = string.Empty;
    public string ShippingMethod { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public string Tags { get; set; } = string.Empty;
    public string LandingSite { get; set; } = string.Empty;
    public string ReferringSite { get; set; } = string.Empty;
}
