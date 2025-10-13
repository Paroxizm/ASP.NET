#nullable enable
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

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners
{
    public class SetPartnerPromoCodeLimitAsyncTests(PartnerControllerFixture factory) : IClassFixture<PartnerControllerFixture>
    {
        
        [Fact]
        public async Task SetPartnerPromoCodeLimit_If_Partner_Not_Found_Should_Return_NotFound()
        {
            factory.PartnersRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
                .Returns(Task.FromResult<Partner>(null!));

            var controller = await factory.CreateController();
            
            var result = await controller.SetPartnerPromoCodeLimitAsync(It.IsAny<Guid>(),
                new SetPartnerPromoCodeLimitRequest { Limit = It.IsAny<int>(), EndDate = It.IsAny<DateTime>() });
            
            result.Should()
                .BeAssignableTo<NotFoundResult>();
        }

        [Theory]
        [MemberData(nameof(FakeTestData.InactivePartners), MemberType = typeof(FakeTestData))]
        public async Task SetPartnerPromoCodeLimit_If_Partner_Is_Not_Active_Should_Return_BadRequest(Partner partner)
        {
            factory.PartnersRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
                .Returns(Task.FromResult(partner));
            var controller = await factory.CreateController();
            
            var result = await controller.SetPartnerPromoCodeLimitAsync(It.IsAny<Guid>(),
                new SetPartnerPromoCodeLimitRequestBuilder().Build());
            
            result.Should()
                .BeAssignableTo<BadRequestObjectResult>()
                .Which.Value.Should().Be("Данный партнер не активен");
        }

        [Theory]
        [MemberData(nameof(FakeTestData.ActivePartners), MemberType = typeof(FakeTestData))]
        public async Task SetPartnerPromoCodeLimit_If_Limit_Not_Positive_Should_Return_BadRequest(Partner partner)
        {
            factory.PartnersRepository
                .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
                .Returns(Task.FromResult(partner));
            var controller = await factory.CreateController();

            var result = await controller.SetPartnerPromoCodeLimitAsync(It.IsAny<Guid>(),
                new SetPartnerPromoCodeLimitRequestBuilder()
                    .WithLimit(-1)
                    .WithEndDate(It.IsAny<DateTime>())
                    .Build());

            result.Should()
                .BeAssignableTo<BadRequestObjectResult>()
                .Which.Value.Should().Be("Лимит должен быть больше 0");
        }

        [Theory]
        [MemberData(nameof(FakeTestData.ActivePartnersWithNotEndedLimits), MemberType = typeof(FakeTestData))]
        public async Task SetPartnerPromoCodeLimit_If_Limit_Ended__Should_Set_Promocodes_To_Zero(Partner partner)
        {
            var repository = await factory.CreateInMemoryRepository<Partner>([partner]);
            var controller = await factory.CreateController(repository);

            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id,
                new SetPartnerPromoCodeLimitRequestBuilder()
                    .WithLimit(1)
                    .WithEndDate(FakeTestData.DateProvider.GetUtcNow().AddDays(7).DateTime)
                    .Build());

            result.Should()
                .BeAssignableTo<CreatedAtActionResult>()
                .And.Subject.As<CreatedAtActionResult>()
                .StatusCode.Should().Be(201);

            var p = await repository.GetByIdAsync(partner.Id);
            p.Should()
                .NotBeNull()
                .And.BeOfType<Partner>()
                .Subject.NumberIssuedPromoCodes.Should().Be(0);
        }
        
        [Theory]
        [MemberData(nameof(FakeTestData.ActivePartnersWithEndedLimits), MemberType = typeof(FakeTestData))]
        public async Task SetPartnerPromoCodeLimit_Should_If_Limit_Ended_Not_Zero_Promocodes(Partner partner)
        {
            var repository = await factory.CreateInMemoryRepository<Partner>([partner]);
            var controller = await factory.CreateController(repository);

            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id,
                new SetPartnerPromoCodeLimitRequestBuilder()
                    .WithLimit(1)
                    .WithEndDate(FakeTestData.DateProvider.GetUtcNow().AddDays(7).DateTime)
                    .Build());

            result.Should()
                .BeAssignableTo<CreatedAtActionResult>()
                .And.Subject.As<CreatedAtActionResult>()
                .StatusCode.Should().Be(201);

            var p = await repository.GetByIdAsync(partner.Id);
            p.Should()
                .NotBeNull()
                .And.BeOfType<Partner>()
                .Subject.NumberIssuedPromoCodes.Should().Be(partner.NumberIssuedPromoCodes);
            
        }

        [Theory]
        [MemberData(nameof(FakeTestData.ActivePartnersWithLimits), MemberType = typeof(FakeTestData))]
        public async Task SetPartnerPromoCodeLimit_Should_Disable_Previous_Limit(Partner partner)
        {
            var limitsCount = partner.PartnerLimits.Count;
            var repository = await factory.CreateInMemoryRepository<Partner>([partner]);
            var controller = await factory.CreateController(repository);

            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id,
                new SetPartnerPromoCodeLimitRequestBuilder()
                    .WithLimit(1)
                    .WithEndDate(DateTime.Now.AddDays(7))
                    .Build());

            result.Should()
                .BeAssignableTo<CreatedAtActionResult>()
                .And.Subject.As<CreatedAtActionResult>()
                .StatusCode.Should().Be(201);

            var p = await repository.GetByIdAsync(partner.Id);
            p.Should()
                .NotBeNull()
                .And.BeOfType<Partner>()
                .Subject.PartnerLimits.Should()
                .NotBeEmpty()
                .And.HaveCount(limitsCount + 1)
                .And.Match(x => x.Take(limitsCount).All(z => z.CancelDate != null))
                .And.Match(x => x.Last().CancelDate == null);
        }
        
        [Theory]
        [MemberData(nameof(FakeTestData.ActivePartners), MemberType = typeof(FakeTestData))]
        public async Task SetPartnerPromoCodeLimit_If_Request_Valid_Should_Add_Limit(Partner partner)
        {
            var limitsCount = partner.PartnerLimits.Count;
            var repository = await factory.CreateInMemoryRepository<Partner>([partner]);
            var controller = await factory.CreateController(repository);

            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id,
                new SetPartnerPromoCodeLimitRequestBuilder()
                    .WithLimit(1)
                    .WithEndDate(DateTime.Now.AddDays(7))
                    .Build());

            result.Should()
                .BeAssignableTo<CreatedAtActionResult>()
                .And.Subject.As<CreatedAtActionResult>()
                .StatusCode.Should().Be(201);

            var p = await repository.GetByIdAsync(partner.Id);
            p.Should()
                .NotBeNull()
                .And.BeOfType<Partner>()
                .Subject.PartnerLimits.Should()
                .NotBeEmpty()
                .And.HaveCount(limitsCount + 1)
                .And.Match(x => x.Last().CancelDate == null);
        }
    }
}