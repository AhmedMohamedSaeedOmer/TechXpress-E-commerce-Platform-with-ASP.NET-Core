using TechXpress.Data.Entities;

namespace TechXpress.Data.Repositories;

public interface IPaymentRepository : IRepository<Payment>
{
    Task<Payment?> GetByStripeIdAsync(string stripePaymentIntentId);
}
