using CarInsurance.Api.Data;
using CarInsurance.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CarInsurance.Api.Tests
{
    public class CarServiceTests
    {
        private readonly AppDbContext _db;
        private readonly CarService _service;

        public CarServiceTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: "CarInsuranceTestDb")
                .Options;
            _db = new AppDbContext(options);
            SeedData.EnsureSeeded(_db);

            _service = new CarService(_db);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(1_000_000_001)]
        public async Task IsInsuranceValidAsync_InvalidCarId_ThrowsArgumentException(long carId)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => _service.IsInsuranceValidAsync(carId, DateOnly.FromDateTime(DateTime.Today)));
        }

        [Fact]
        public async Task IsInsuranceValidAsync_NonexistentCar_ThrowsKeyNotFound()
        {
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.IsInsuranceValidAsync(9999, DateOnly.FromDateTime(DateTime.Today)));
        }

        [Fact]
        public async Task IsInsuranceValidAsync_DateOnStartDate_ReturnsTrue()
        {
            var car = await _db.Cars.FirstAsync();
            var policy = await _db.Policies.FirstAsync(p => p.CarId == car.Id);
            var valid = await _service.IsInsuranceValidAsync(car.Id, policy.StartDate);
            Assert.True(valid);
        }

        [Fact]
        public async Task IsInsuranceValidAsync_DateOnEndDate_ReturnsTrue()
        {
            var car = await _db.Cars.FirstAsync();
            var policy = await _db.Policies.FirstAsync(p => p.CarId == car.Id);
            var valid = await _service.IsInsuranceValidAsync(car.Id, policy.EndDate);
            Assert.True(valid);
        }

        [Fact]
        public async Task IsInsuranceValidAsync_DateBeforeStart_ReturnsFalse()
        {
            var car = await _db.Cars.FirstAsync();
            var policy = await _db.Policies.FirstAsync(p => p.CarId == car.Id);
            var valid = await _service.IsInsuranceValidAsync(car.Id, policy.StartDate.AddDays(-1));
            Assert.False(valid);
        }

        [Fact]
        public async Task IsInsuranceValidAsync_DateAfterEnd_ReturnsFalse()
        {
            var car = await _db.Cars.FirstAsync();
            var policy = await _db.Policies.FirstAsync(p => p.CarId == car.Id);
            var valid = await _service.IsInsuranceValidAsync(car.Id, policy.EndDate.AddDays(1));
            Assert.False(valid);
        }
    }

}