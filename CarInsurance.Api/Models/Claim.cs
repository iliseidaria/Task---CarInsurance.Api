using CarInsurance.Api.Models;

namespace CarInsurance.Api.Services;

public class Claim()
{
    public long Id { get; set; } //PK
    public long CarId { get; set; } //FK
    public Car Car { get; set; } = default!;
    public DateOnly ClaimDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}