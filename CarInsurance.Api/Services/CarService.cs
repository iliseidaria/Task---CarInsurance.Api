using CarInsurance.Api.Data;
using CarInsurance.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CarInsurance.Api.Services;

public class CarService(AppDbContext db)
{
    private readonly AppDbContext _db = db;

    public async Task<List<CarDto>> ListCarsAsync()
    {
        return await _db.Cars.Include(c => c.Owner)
            .Select(c => new CarDto(c.Id, c.Vin, c.Make, c.Model, c.YearOfManufacture,
                                    c.OwnerId, c.Owner.Name, c.Owner.Email))
            .ToListAsync();
    }

    public async Task<bool> IsInsuranceValidAsync(long carId, DateOnly date)
    {
        if(carId <= 0 || carId > 1000000000) // set realistic maximum for carId
            throw new ArgumentException("Car ID must be a positive integer and within valid range", nameof(carId));

        var carExists = await _db.Cars.AnyAsync(c => c.Id == carId);
        if (!carExists) throw new KeyNotFoundException($"Car {carId} not found");

        return await _db.Policies.AnyAsync(p =>
            p.CarId == carId &&
            p.StartDate <= date &&
            p.EndDate >= date
        );
    }

    public async Task<Claim> RegisterClaimAsync(long carId, CreateClaimDto dto)
    {
        var car = await _db.Cars.AnyAsync(c => c.Id == carId);
        if (!car) throw new KeyNotFoundException($"Car {carId} not found");

        var claim = new Claim
        {
            CarId = carId,
            ClaimDate = dto.ClaimDate,
            Description = dto.Description,
            Amount = dto.Amount
        };

        _db.Claims.Add(claim);
        await _db.SaveChangesAsync();
        return claim;
    }

    public async Task<List<CarHistoryDto>> GetCarHistoryAsync(long carId)
    {
        var car = await _db.Cars.AnyAsync(c => c.Id == carId);
        if (!car) throw new KeyNotFoundException($"Car {carId} not found");

        var policies = await _db.Policies
            .Where(p => p.CarId == carId)
            .Select(p => new CarHistoryDto("Policy", p.StartDate, p.EndDate, p.Provider, null))
            .ToListAsync();

        var claims = await _db.Claims
            .Where(c => c.CarId == carId)
            .Select(c => new CarHistoryDto("Claim", c.ClaimDate, c.ClaimDate, c.Description, c.Amount))
            .ToListAsync();

        return policies.Concat(claims)
                       .OrderBy(h => h.StartDate)
                       .ToList();
    }
}
