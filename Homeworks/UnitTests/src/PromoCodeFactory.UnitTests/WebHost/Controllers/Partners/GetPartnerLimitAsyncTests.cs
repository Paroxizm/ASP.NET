using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;
using PromoCodeFactory.UnitTests.WebHost.Controllers.Partners.Helpers;
using PromoCodeFactory.WebHost.Models;
using Xunit;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners;

public class GetPartnerLimitAsyncTests(PartnerControllerFixture factory) : IClassFixture<PartnerControllerFixture>
{
    [Fact]
    public async Task GetPartnerLimit_If_Partner_Not_Found_Should_Return_NotFound()
    {
        factory.PartnersRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .Returns(Task.FromResult<Partner>(null));

        var controller = await factory.CreateController();

        var result = await controller.GetPartnerLimitAsync(It.IsAny<Guid>(), It.IsAny<Guid>());
        result.Should()
            .BeOfType<ActionResult<PartnerPromoCodeLimit>>()
            .Which.Result
            .Should().BeAssignableTo<NotFoundResult>();
    }

    [Theory]
    [MemberData(nameof(FakeTestData.ActivePartners), MemberType = typeof(FakeTestData))]
    public async Task GetPartnerLimit_If_Limit_Not_Found_Should_Return_BadRequest(Partner partner)
    {
        factory.PartnersRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .Returns(Task.FromResult(partner));

        var controller = await factory.CreateController();

        var result = await controller.GetPartnerLimitAsync(partner.Id, It.IsAny<Guid>());

        result.Should()
            .BeOfType<ActionResult<PartnerPromoCodeLimit>>()
            .Which.Result
            .Should().BeAssignableTo<BadRequestObjectResult>();
    }

    [Theory]
    [MemberData(nameof(FakeTestData.InactivePartners), MemberType = typeof(FakeTestData))]
    public async Task GetPartnerLimit_If_Partner_Not_Active_Should_Return_BadRequest(Partner partner)
    {
        factory.PartnersRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .Returns(Task.FromResult(partner));

        var controller = await factory.CreateController();

        var result = await controller.GetPartnerLimitAsync(partner.Id, It.IsAny<Guid>());

        result.Should()
            .BeOfType<ActionResult<PartnerPromoCodeLimit>>()
            .Which.Result
            .Should().BeAssignableTo<BadRequestObjectResult>();
    }

    [Theory]
    [MemberData(nameof(FakeTestData.ActivePartnersWithLimits), MemberType = typeof(FakeTestData))]
    public async Task GetPartnerLimit_If_Partner_Valid_Should_Return_Ok(Partner partner)
    {
        factory.PartnersRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .Returns(Task.FromResult(partner));

        var limit = partner.PartnerLimits.First();

        var controller = await factory.CreateController();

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