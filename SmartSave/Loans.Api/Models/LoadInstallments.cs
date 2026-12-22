using Microsoft.EntityFrameworkCore;

namespace Loans.Api.Models
{
    public class LoadInstallments
    {
        public int Id { get; set; }
        public int LoanId { get; set; }
        public int MonthNumber { get; set; }
        [Precision(18, 2)] public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? PaidAt { get; set; }
    }
}
