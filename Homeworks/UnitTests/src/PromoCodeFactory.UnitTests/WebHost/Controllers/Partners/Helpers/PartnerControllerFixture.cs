#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Moq;
using PromoCodeFactory.Core.Abstractions.Repositories;
using PromoCodeFactory.Core.Domain;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;
using PromoCodeFactory.DataAccess;
using PromoCodeFactory.DataAccess.Repositories;
using PromoCodeFactory.WebHost.Controllers;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners.Helpers;

public class PartnerControllerFixture
{
    public readonly Mock<IRepository<Partner>> PartnersRepository;
    private readonly PartnersController _controllerMock;

    public PartnerControllerFixture()
    {
        PartnersRepository = new Mock<IRepository<Partner>>();
        _controllerMock = new PartnersController(PartnersRepository.Object, FakeTestData.DateProvider);
    }
    
    public Task<PartnersController> CreateController(IRepository<Partner>? partnersRepository = null)
    {
        return Task.FromResult(partnersRepository == null 
            ? _controllerMock 
            : new PartnersController(partnersRepository, FakeTestData.DateProvider));
    }

    public async Task<EfRepository<T>> CreateInMemoryRepository<T>(IEnumerable<T>? initialPartners = null)
        where T : BaseEntity
    {
        var options = new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("D"))
            .Options;

        var context = new DataContext(options);
        var repository = new EfRepository<T>(context);

        if (initialPartners == null) 
            return repository;
        
        foreach (var partner in initialPartners)
        {
            await repository.AddAsync(partner);
        }

        return repository;
    }
}