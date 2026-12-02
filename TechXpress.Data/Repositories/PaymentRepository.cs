using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Data;
using TechXpress.Data.Entities;

namespace TechXpress.Data.Repositories;

public class PaymentRepository : Repository<Payment>, IPaymentRepository
{
    public PaymentRepository(ApplicationDbContext db) : base(db) { }

    public async Task<Payment?> GetByStripeIdAsync(string stripePaymentIntentId) =>
        await _set.FirstOrDefaultAsync(p => p.StripePaymentIntentId == stripePaymentIntentId);
}
