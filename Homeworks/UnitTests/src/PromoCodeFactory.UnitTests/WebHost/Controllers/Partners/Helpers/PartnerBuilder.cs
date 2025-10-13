#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners.Helpers;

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