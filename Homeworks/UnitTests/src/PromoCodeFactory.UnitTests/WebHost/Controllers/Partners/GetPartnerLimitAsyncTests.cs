using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PromoCodeFactory.Core.Abstractions.Repositories;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;
using PromoCodeFactory.WebHost.Controllers;
using PromoCodeFactory.WebHost.Models;
using Xunit;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners;

public class GetPartnerLimitAsyncTests
{
    private readonly Mock<IRepository<Partner>> _partnersRepo;

    private static List<Partner> _partners = GeneratePartners();

    public static IEnumerable<object[]> ActivePartners =>
        _partners.Where(x => x.IsActive).Select(x => new object[] { x }).ToList();

    public static IEnumerable<object[]> InactivePartners =>
        _partners.Where(x => !x.IsActive).Select(x => new object[] { x }).ToList();

    private static Partner CreatePartner()
    {
        var partner = new Partner
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Name = "TestPartner-1",
            NumberIssuedPromoCodes = 0,
            PartnerLimits = []
        };

        var limit = new PartnerPromoCodeLimit
        {
            Id = Guid.NewGuid(),
            Limit = 10,
            CreateDate = DateTime.Now.AddDays(-1),
            EndDate = DateTime.Now.AddDays(10),
            Partner = partner,
            PartnerId = partner.Id
        };

        partner.PartnerLimits.Add(limit);

        return partner;
    }

    private static List<Partner> GeneratePartners()
    {
        var activePartner = CreatePartner();
        activePartner.IsActive = true;

        var inactivePartner = CreatePartner();
        inactivePartner.IsActive = false;

        return
        [
            activePartner,
            inactivePartner
        ];
    }

    public GetPartnerLimitAsyncTests()
    {
        _partnersRepo = new Mock<IRepository<Partner>>();
    }

    [Fact]
    public async Task GetPartnerLimit_If_Partner_Not_Found_Should_Return_NotFound()
    {
        _partnersRepo
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .Returns(Task.FromResult<Partner>(null));

        var controller = new PartnersController(_partnersRepo.Object);

        var result = await controller.GetPartnerLimitAsync(It.IsAny<Guid>(), It.IsAny<Guid>());
        result.Should()
            .BeOfType<ActionResult<PartnerPromoCodeLimit>>()
            .Which.Result
            .Should().BeAssignableTo<NotFoundResult>();
    }

    [Theory]
    [MemberData(nameof(ActivePartners))]
    public async Task GetPartnerLimit_If_Limit_Not_Found_Should_Return_BadRequest(Partner partner)
    {
        _partnersRepo
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .Returns(Task.FromResult(partner));

        var controller = new PartnersController(_partnersRepo.Object);

        var result = await controller.GetPartnerLimitAsync(partner.Id, It.IsAny<Guid>());

        result.Should()
            .BeOfType<ActionResult<PartnerPromoCodeLimit>>()
            .Which.Result
            .Should().BeAssignableTo<BadRequestObjectResult>();
    }

    [Theory]
    [MemberData(nameof(InactivePartners))]
    public async Task GetPartnerLimit_If_Partner_Not_Active_Should_Return_BadRequest(Partner partner)
    {
        _partnersRepo
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .Returns(Task.FromResult(partner));

        var controller = new PartnersController(_partnersRepo.Object);

        var result = await controller.GetPartnerLimitAsync(partner.Id, It.IsAny<Guid>());

        result.Should()
            .BeOfType<ActionResult<PartnerPromoCodeLimit>>()
            .Which.Result
            .Should().BeAssignableTo<BadRequestObjectResult>();
    }

    [Theory]
    [MemberData(nameof(InactivePartners))]
    public async Task GetPartnerLimit_If_Partner_Valid_Should_Return_Ok(Partner partner)
    {
        _partnersRepo
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .Returns(Task.FromResult(partner));

        var limit = partner.PartnerLimits.First();
        
        var controller = new PartnersController(_partnersRepo.Object);

        var result = await controller.GetPartnerLimitAsync(partner.Id, partner.PartnerLimits.First().Id);

        result.Should()
            .BeOfType<ActionResult<PartnerPromoCodeLimit>>()
            .Which.Result
            .Should().BeAssignableTo<OkObjectResult>()
            .Which.Value.Should()
            .BeAssignableTo<PartnerPromoCodeLimitResponse>()
            .And.Satisfy<PartnerPromoCodeLimitResponse>(x =>
            {
                x.Id.Should().Be(limit.Id);
                x.PartnerId.Should().Be(limit.PartnerId);
                x.Limit.Should().Be(limit.Limit);
                x.CreateDate.Should().Be(limit.CreateDate.ToString("dd.MM.yyyy hh:mm:ss"));
                x.EndDate.Should().Be(limit.EndDate.ToString("dd.MM.yyyy hh:mm:ss"));
                x.CancelDate.Should().Be(limit.CancelDate?.ToString("dd.MM.yyyy hh:mm:ss"));
            });
    }
}