public class InitializePaymentRequest
{
    public Guid BookingId { get; set; }
    public decimal Amount { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;

}
