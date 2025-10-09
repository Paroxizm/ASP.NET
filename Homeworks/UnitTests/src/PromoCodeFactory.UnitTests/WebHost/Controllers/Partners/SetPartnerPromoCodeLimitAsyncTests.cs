#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ObjectPool;
using Moq;
using PromoCodeFactory.Core.Abstractions.Repositories;
using PromoCodeFactory.Core.Domain;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;
using PromoCodeFactory.DataAccess;
using PromoCodeFactory.DataAccess.Repositories;
using PromoCodeFactory.WebHost.Controllers;
using PromoCodeFactory.WebHost.Models;
using Xunit;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners
{
    internal interface IDateTimeProvider
    {
        DateTime Now { get; }
    }

    internal class DateTimeProvider : IDateTimeProvider
    {
        private readonly DateTime _now;

        public DateTimeProvider(DateTime now)
        {
            _now = now;
        }

        /// <inheritdoc />
        public DateTime Now => _now;
    }

    internal class FakeData
    {
        static FakeData()
        {
            AllPartners = GeneratePartners();
        }
        
        public static List<Partner> AllPartners { get; }

        public static readonly IDateTimeProvider DateProvider = new DateTimeProvider(DateTime.Now);
        
        public static TheoryData<Partner> ActivePartners
            => new (AllPartners
                .Where(x => x.IsActive));
    
        public static TheoryData<Partner> ActivePartnersWithoutLimits
            => new(AllPartners
                .Where(x => x.IsActive && x.PartnerLimits.Count == 0));

        public static TheoryData<Partner> ActivePartnersWithLimits
            => new(AllPartners
                .Where(x => x.IsActive && x.PartnerLimits.Count > 0));
        
        public static TheoryData<Partner> ActivePartnersWithNotEndedLimits
            => new(AllPartners
                .Where(x => x.IsActive && x.PartnerLimits.All(z => z.EndDate > DateProvider.Now)));
        
        public static TheoryData<Partner> ActivePartnersWithEndedLimits
            => new(AllPartners
                .Where(x => x.IsActive && x.PartnerLimits.All(z => z.EndDate < DateProvider.Now)));

        public static TheoryData<Partner> InactivePartners
            => new(AllPartners
                .Where(x => !x.IsActive));
        
        private static Partner CreatePartner(
            Guid? partnerId = null,
            bool? isActive = null,
            int? promoCodes = null,
            string? name = null,
            IEnumerable<PartnerPromoCodeLimit>? limits = null)
        {
            return new PartnerBuilder()
                .WithId(partnerId ?? Guid.NewGuid())
                .WithIsActive(isActive ?? true)
                .WithIssuedPromoCodes(promoCodes ?? 0)
                .WithName(name ?? string.Empty)
                .WithLimits(limits ?? [])
                .Build();
        }

        private static PartnerPromoCodeLimit CreateLimit(
            int limit,
            Guid? partnerId = null,
            Guid? limitId = null,
            DateTime? createDate = null,
            DateTime? endDate = null,
            DateTime? cancelDate = null,
            Partner? partner = null
        )
        {
            var builder = new PartnerPromoCodeLimitBuilder()
                .WithPartnerId(partnerId ?? Guid.Empty)
                .WithLimit(limit)
                .WithCreateDate(createDate ?? DateProvider.Now.AddDays(-7))
                .WithId(limitId ?? Guid.NewGuid())
                .WithEndDate(endDate ?? DateProvider.Now.AddDays(5))
                .WithCancelDate(cancelDate);

            if (partner != null)
                builder = builder.WithPartner(partner);

            return builder.Build();
        }

        private static List<Partner> GeneratePartners()
        {
            return
            [
                CreatePartner(name: "P1", isActive: true, limits: [CreateLimit(10)]),
                CreatePartner(name: "P1+", isActive: true,
                    limits:
                    [
                        CreateLimit(10),
                        CreateLimit(10)
                    ]),
                CreatePartner(name: "P2", isActive: true, limits: [CreateLimit(1)]),
                CreatePartner(name: "P3", isActive: true,
                    limits: [CreateLimit(10, cancelDate: DateProvider.Now.AddDays(-1))]),
                CreatePartner(name: "P4", isActive: true),
                CreatePartner(name: "P5", isActive: true,
                    limits: [CreateLimit(10, endDate: DateProvider.Now.AddDays(-1))]),
                CreatePartner(name: "P6", isActive: true,
                    limits: [CreateLimit(10, cancelDate: DateProvider.Now.AddDays(-1))]),
                CreatePartner(name: "P7", isActive: false),
                
                CreatePartner(name: "P8", isActive: true,  
                    limits: [CreateLimit(10, endDate: DateProvider.Now.AddDays(-1))])
            ];
        }
        
        public static EfRepository<T> CreateInMemoryRepository<T>()
            where T : BaseEntity
        {
            var options = new DbContextOptionsBuilder<DataContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("D"))
                .Options;

            var context = new DataContext(options);
            var repository = new EfRepository<T>(context);
            return repository;
        }
    }
    
    public class SetPartnerPromoCodeLimitAsyncTests
    {
        private readonly Mock<IRepository<Partner>> _partnersRepo;
        private readonly PartnersController _controllerMock;

        public SetPartnerPromoCodeLimitAsyncTests()
        {
            _partnersRepo = new Mock<IRepository<Partner>>();
            _controllerMock = new PartnersController(_partnersRepo.Object);
        }

        [Fact]
        public async Task SetPartnerPromoCodeLimit_If_Partner_Not_Found_Should_Return_NotFound()
        {
            _partnersRepo
                .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
                .Returns(Task.FromResult<Partner>(null!));

            var result = await _controllerMock.SetPartnerPromoCodeLimitAsync(It.IsAny<Guid>(),
                new SetPartnerPromoCodeLimitRequest { Limit = It.IsAny<int>(), EndDate = It.IsAny<DateTime>() });
            result.Should()
                .BeAssignableTo<NotFoundResult>();
        }

        [Theory]
        [MemberData(nameof(FakeData.InactivePartners), MemberType = typeof(FakeData))]
        public async Task SetPartnerPromoCodeLimit_If_Partner_Is_Not_Active_Should_Return_NotFound(Partner partner)
        {
            _partnersRepo
                .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
                .Returns(Task.FromResult(partner));

            var result = await _controllerMock.SetPartnerPromoCodeLimitAsync(It.IsAny<Guid>(),
                new SetPartnerPromoCodeLimitRequestBuilder().Build());
            result.Should()
                .BeAssignableTo<BadRequestObjectResult>()
                .Which.Value.Should().Be("Данный партнер не активен");
        }

        [Theory]
        [MemberData(nameof(FakeData.ActivePartners), MemberType = typeof(FakeData))]
        public async Task SetPartnerPromoCodeLimit_If_Limit_Not_Positive_Should_Return_BadRequest(Partner partner)
        {
            _partnersRepo
                .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
                .Returns(Task.FromResult(partner));

            var result = await _controllerMock.SetPartnerPromoCodeLimitAsync(It.IsAny<Guid>(),
                new SetPartnerPromoCodeLimitRequestBuilder()
                    .WithLimit(-1)
                    .WithEndDate(It.IsAny<DateTime>())
                    .Build());

            result.Should()
                .BeAssignableTo<BadRequestObjectResult>()
                .Which.Value.Should().Be("Лимит должен быть больше 0");
        }

        [Theory]
        [MemberData(nameof(FakeData.ActivePartnersWithNotEndedLimits), MemberType = typeof(FakeData))]
        public async Task SetPartnerPromoCodeLimit_Should_Set_Promocodes_To_Zero(Partner partner)
        {
            var repository = FakeData.CreateInMemoryRepository<Partner>();
            await repository.AddAsync(partner);
            
            var controller = new PartnersController(repository);

            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id,
                new SetPartnerPromoCodeLimitRequestBuilder()
                    .WithLimit(1)
                    .WithEndDate(FakeData.DateProvider.Now.AddDays(7))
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
        [MemberData(nameof(FakeData.ActivePartnersWithEndedLimits), MemberType = typeof(FakeData))]
        public async Task SetPartnerPromoCodeLimit_Should_If_Limit_Ended_Not_Zero_Promocodes(Partner partner)
        {
            var repository = FakeData.CreateInMemoryRepository<Partner>();
            await repository.AddAsync(partner);
            
            var controller = new PartnersController(repository);

            var result = await controller.SetPartnerPromoCodeLimitAsync(partner.Id,
                new SetPartnerPromoCodeLimitRequestBuilder()
                    .WithLimit(1)
                    .WithEndDate(FakeData.DateProvider.Now.AddDays(7))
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
        [MemberData(nameof(FakeData.ActivePartnersWithLimits), MemberType = typeof(FakeData))]
        public async Task SetPartnerPromoCodeLimit_Should_Disable_Previous_Limit(Partner partner)
        {
            var limitsCount = partner.PartnerLimits.Count;
            var repository = FakeData.CreateInMemoryRepository<Partner>();
            
            await repository.AddAsync(partner);
            
            var controller = new PartnersController(repository);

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

        /*

+ Если партнер не найден, то также нужно выдать ошибку 404;
+ Если партнер заблокирован, то есть поле IsActive=false в классе Partner, то также нужно выдать ошибку 400;
+ Если партнеру выставляется лимит, то мы должны обнулить количество промокодов,
    которые партнер выдал NumberIssuedPromoCodes,
    если лимит закончился, то количество не обнуляется;

+ При установке лимита нужно отключить предыдущий лимит;
+ Лимит должен быть больше 0;
+ Нужно убедиться, что сохранили новый лимит в базу данных (это нужно проверить Unit-тестом);


+ Использовать именование: ИмяЕдиницыТестирования_Условие_ОжидаемыйРезультат;
+ Для Arrange этапа должен использоваться фабричный метод при определении данных;
+ Для Stub и Mock использовать Moq;
+ Для создания тестируемого класса, например, PartnersController можно использовать AutoFixture (https://habr.com/ru/post/262435/),
    чтобы избежать ошибок компиляции при добавлении новых зависимостей в конструктор
    или также использовать фабричный метод;

+ Для проверки утверждения в тестах должен использоваться FluentAssertions;

+ В качестве дополнительного условия
    тестовые данные должны формироваться с помощью Builder,
    если не будет использоваться AutoFixture,
    то Mock и Stub также должны настраиваться через Builder;

В качестве дополнительного условия
    можно провести рефакторинг PartnersController
    или только метода SetPartnerPromoCodeLimitAsync на свое усмотрение,
    может быть ввести дополнительные классы для повышения удобства
    тестирования и сопровождения, если появятся дополнительные классы и методы,
    то они тоже должны быть протестированы, принцип расположения тестов
    в проекте соответствующий тестам в примере
    (Например, WebHost/Controllers/PartnersControllerTests);
    Если будет сделан рефакторинг, то при сдаче ДЗ поясните какие классы были введены;

В качестве дополнительного условия можно добавить прогон тестов CI
    и при сдаче ДЗ прислать ссылку на прогон.

         */
    }

    internal class SetPartnerPromoCodeLimitRequestBuilder
    {
        private int _limit = It.IsAny<int>();
        private DateTime _endDate = It.IsAny<DateTime>();

        public SetPartnerPromoCodeLimitRequestBuilder WithLimit(int limit)
        {
            _limit = limit;
            return this;
        }

        public SetPartnerPromoCodeLimitRequestBuilder WithEndDate(DateTime endDate)
        {
            _endDate = endDate;
            return this;
        }

        public SetPartnerPromoCodeLimitRequest Build()
        {
            return new SetPartnerPromoCodeLimitRequest
            {
                Limit = _limit,
                EndDate = _endDate
            };
        }
    }

    internal class PartnerBuilder
    {
        private Guid _id = Guid.NewGuid();
        private bool _isActive = true;
        private string _name = string.Empty;
        private int _numberIssuedPromoCodes;
        private List<PartnerPromoCodeLimit> _limits = [];

        public PartnerBuilder WithId(Guid id)
        {
            _id = id;
            return this;
        }

        public PartnerBuilder WithIsActive(bool isActive)
        {
            _isActive = isActive;
            return this;
        }

        public PartnerBuilder WithName(string name)
        {
            _name = name;
            return this;
        }

        public PartnerBuilder WithIssuedPromoCodes(int issuedPromoCodes)
        {
            _numberIssuedPromoCodes = issuedPromoCodes;
            return this;
        }

        public PartnerBuilder WithLimits(IEnumerable<PartnerPromoCodeLimit> limits)
        {
            _limits = limits.ToList();
            return this;
        }

        public Partner Build()
        {
            var partner = new Partner
            {
                Id = _id,
                IsActive = _isActive,
                Name = _name,
                NumberIssuedPromoCodes = _numberIssuedPromoCodes,
                PartnerLimits = _limits
            };

            foreach (var limit in partner.PartnerLimits)
            {
                limit.PartnerId = partner.Id;
                limit.Partner = partner;
            }

            return partner;
        }
    }

    internal class PartnerPromoCodeLimitBuilder
    {
        private Guid _id;
        private int _limit;
        private DateTime _endDate;
        private Partner? _partner;
        private Guid _partnerId;
        private DateTime? _cancelDate;
        private DateTime _createDate = DateTime.Now;

        public PartnerPromoCodeLimitBuilder WithId(Guid id)
        {
            _id = id;
            return this;
        }

        public PartnerPromoCodeLimitBuilder WithLimit(int limit)
        {
            _limit = limit;
            return this;
        }

        public PartnerPromoCodeLimitBuilder WithEndDate(DateTime endDate)
        {
            _endDate = endDate;
            return this;
        }

        public PartnerPromoCodeLimitBuilder WithCreateDate(DateTime createDate)
        {
            _createDate = createDate;
            return this;
        }

        public PartnerPromoCodeLimitBuilder WithCancelDate(DateTime? cancelDate)
        {
            _cancelDate = cancelDate;
            return this;
        }

        public PartnerPromoCodeLimitBuilder WithPartner(Partner partner)
        {
            _partner = partner;
            _partnerId = partner.Id;
            return this;
        }

        public PartnerPromoCodeLimitBuilder WithPartnerId(Guid partnerId)
        {
            _partner = null;
            _partnerId = partnerId;
            return this;
        }


        public PartnerPromoCodeLimit Build()
        {
            return new PartnerPromoCodeLimit
            {
                Id = _id,
                Limit = _limit,
                EndDate = _endDate,
                Partner = _partner,
                PartnerId = _partnerId,
                CancelDate = _cancelDate,
                CreateDate = _createDate
            };
        }
    }
}