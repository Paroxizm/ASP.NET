#nullable enable
using System;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners.Helpers;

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