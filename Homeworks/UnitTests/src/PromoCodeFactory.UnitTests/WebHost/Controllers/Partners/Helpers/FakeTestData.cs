#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Time.Testing;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;
using Xunit;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners.Helpers;

internal class FakeTestData
{
    static FakeTestData()
    {
        AllPartners = GeneratePartners();
    }
        
    public static List<Partner> AllPartners { get; }

    public static readonly FakeTimeProvider DateProvider = new (DateTimeOffset.UtcNow);
        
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
            .Where(x => x.IsActive && x.PartnerLimits.All(z => z.EndDate > DateProvider.GetUtcNow())));
        
    public static TheoryData<Partner> ActivePartnersWithEndedLimits
        => new(AllPartners
            .Where(x => x.IsActive && x.PartnerLimits.All(z => z.EndDate < DateProvider.GetUtcNow())));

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
            .WithCreateDate(createDate ?? DateProvider.GetUtcNow().AddDays(-7).DateTime)
            .WithId(limitId ?? Guid.NewGuid())
            .WithEndDate(endDate ?? DateProvider.GetUtcNow().AddDays(5).DateTime)
            .WithCancelDate(cancelDate);

        if (partner != null)
            builder = builder.WithPartner(partner);

        return builder.Build();
    }

    private static List<Partner> GeneratePartners()
    {
        return
        [
            CreatePartner(name: "Partner 1", isActive: true, limits: [CreateLimit(10)]),
            CreatePartner(name: "Partner 2", isActive: true,
                limits:
                [
                    CreateLimit(10),
                    CreateLimit(10)
                ]),
            CreatePartner(name: "Partner 3", isActive: true, limits: [CreateLimit(1)]),
            CreatePartner(name: "Partner 4", isActive: true,
                limits: [CreateLimit(10, cancelDate: DateProvider.GetUtcNow().AddDays(-1).DateTime)]),
            CreatePartner(name: "Partner 5", isActive: true),
            CreatePartner(name: "Partner 6", isActive: true,
                limits: [CreateLimit(10, endDate: DateProvider.GetUtcNow().AddDays(-1).DateTime)]),
            CreatePartner(name: "Partner 7", isActive: true,
                limits: [CreateLimit(10, cancelDate: DateProvider.GetUtcNow().AddDays(-1).DateTime)]),
            CreatePartner(name: "Partner 8", isActive: false),
                
            CreatePartner(name: "Partner 9", isActive: true,  
                limits: [CreateLimit(10, endDate: DateProvider.GetUtcNow().AddDays(-1).DateTime)])
        ];
    }
}