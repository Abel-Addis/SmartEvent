using SmartEvent.Application.DTOs.Payment;
using System.Threading.Tasks;

public interface IPaymentService
{
    Task<PaymentResultDto> InitializePaymentAsync(InitializePaymentRequest request);
    Task<bool> VerifyPaymentAsync(string transactionReference);
}
