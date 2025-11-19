using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartEvent.Application.DTOs.Payment;
using SmartEvent.Application.Interfaces;
using SmartEvent.Domain.Entities;
using SmartEvent.Domain.Enums;
using SmartEvent.Infrastructure.Persistence;
using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace SmartEvent.Infrastructure.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly SmartEventDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ITicketService _ticketService;

        public PaymentService(
            SmartEventDbContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ITicketService ticketService)
        {
            _context = context;
            _httpClient = httpClientFactory.CreateClient();
            _configuration = configuration;
            _ticketService = ticketService;
        }

        public async Task<PaymentResultDto> InitializePaymentAsync(InitializePaymentRequest request)
        {
            var booking = await _context.Bookings.Include(b => b.Tickets)
                .FirstOrDefaultAsync(b => b.Id == request.BookingId);

            if (booking == null)
                throw new Exception("Booking not found.");

            if (booking.Status != BookingStatus.Pending)
                throw new Exception("Booking is not pending payment.");

            var txRef = Guid.NewGuid().ToString();
            var callbackUrl = "https://earlysagepage32.conveyor.cloud/api/payment/callback";

            var chapaRequest = new
            {
                amount = request.Amount,
                currency = "ETB",
                email = request.Email,
                first_name = request.FullName,
                phone_number = request.PhoneNumber,
                tx_ref = txRef,
                callback_url = callbackUrl
            };

            var chapaApiKey = _configuration["Chapa:SecretKey"];
            if (string.IsNullOrWhiteSpace(chapaApiKey))
                throw new Exception("Chapa secret key is missing.");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {chapaApiKey}");

            var response = await _httpClient.PostAsJsonAsync("https://api.chapa.co/v1/transaction/initialize", chapaRequest);
            var content = await response.Content.ReadAsStringAsync();

            var chapaResponse = System.Text.Json.JsonSerializer.Deserialize<ChapaInitResponse>(content,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (chapaResponse == null || chapaResponse.Status != "success")
                throw new Exception($"Chapa initialization failed: {content}");

            var payment = new Payment
            {
                Id = Guid.NewGuid(),
                BookingId = booking.Id,
                Amount = request.Amount,
                Status = PaymentStatus.Pending,
                PaymentReference = txRef,
                ChapaCheckoutUrl = chapaResponse.Data.CheckoutUrl,
                PayerName = request.FullName,
                PayerEmail = request.Email,
                PayerPhone = request.PhoneNumber
            };

            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            return new PaymentResultDto
            {
                PaymentId = payment.Id,
                CheckoutUrl = payment.ChapaCheckoutUrl,
                PaymentReference = payment.PaymentReference,
                Status = payment.Status
            };
        }

        public async Task<bool> VerifyPaymentAsync(string transactionReference)
        {
            var payment = await _context.Payments
                .Include(p => p.Booking)
                .FirstOrDefaultAsync(p => p.PaymentReference == transactionReference);

            if (payment == null)
                throw new Exception($"Payment reference not found: {transactionReference}");

            var chapaApiKey = _configuration["Chapa:SecretKey"];
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {chapaApiKey}");

            var response = await _httpClient.GetFromJsonAsync<ChapaVerifyResponse>(
                $"https://api.chapa.co/v1/transaction/verify/{transactionReference}");

            if (response == null || response.Status != "success" || response.Data.Status.ToLower() != "success")
            {
                payment.Status = PaymentStatus.Failed;
                await _context.SaveChangesAsync();
                return false;
            }

            // ✅ Mark payment as paid and confirm booking
            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = DateTime.UtcNow;

            if (payment.Booking != null)
            {
                payment.Booking.Status = BookingStatus.Confirmed;
                await _ticketService.UpdateTicketsStatusAsync(payment.Booking.Id, TicketStatus.Reserved);
            }

            await _context.SaveChangesAsync();
            return true;
        }
    }
}
