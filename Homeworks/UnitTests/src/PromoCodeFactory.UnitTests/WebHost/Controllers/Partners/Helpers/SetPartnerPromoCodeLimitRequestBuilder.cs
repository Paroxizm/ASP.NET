#nullable enable
using System;
using Moq;
using PromoCodeFactory.WebHost.Models;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners.Helpers;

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