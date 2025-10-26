using Domain.Interfaces;
using Infrastructure;
using OrderProcessing.Domain.Entities;

namespace OrderProcessing.Application.Services
{
    public class OrderService
    {
        private readonly IRepository<Order> _orderRepo;
        private readonly IPaymentProcessor _paymentProcessor;
        private readonly IShippingFactory _shippingFactory;
        private readonly OrderDbContext _dbContext;

        public OrderService(
            IRepository<Order> orderRepo,
            IPaymentProcessor paymentProcessor,
            IShippingFactory shippingFactory,
            OrderDbContext dbContext)
        {
            _orderRepo = orderRepo;
            _paymentProcessor = paymentProcessor;
            _shippingFactory = shippingFactory;
            _dbContext = dbContext;
        }

        public async Task<(bool Success, string Message)> ProcessOrderAsync(Order order)
        {
            // 1. persist order (created)
            await _orderRepo.AddAsync(order);
            await _dbContext.SaveChangesAsync();

            // 2. process payment
            var payResult = await _paymentProcessor.ProcessPaymentAsync(order);
            if (!payResult.Success)
            {
                order.Status = OrderStatus.Failed;
                await _dbContext.SaveChangesAsync();
                return (false, "Payment failed: " + payResult.ErrorMessage);
            }
            order.Payment ??= new PaymentDetails();
            order.Payment.TransactionId = payResult.TransactionId;
            order.Status = OrderStatus.Paid;
            _orderRepo.Update(order);
            await _dbContext.SaveChangesAsync();

            // 3. create shipping provider and ship
            var shipping = _shippingFactory.Create(order.Shipping?.Provider ?? "dhl");
            var shipResult = await shipping.ShipAsync(order);
            if (!shipResult.Success)
            {
                order.Status = OrderStatus.Failed;
                await _dbContext.SaveChangesAsync();
                return (false, "Shipping failed: " + shipResult.ErrorMessage);
            }

            order.Shipping ??= new ShippingDetails();
            order.Shipping.TrackingNumber = shipResult.TrackingNumber;
            order.Status = OrderStatus.Shipped;
            _orderRepo.Update(order);
            await _dbContext.SaveChangesAsync();

            return (true, "Order processed. Tracking: " + shipResult.TrackingNumber);
        }
    }
}
