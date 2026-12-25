using System;
using System.Collections.Generic;
using System.Text;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.Personals
{
    public class AdminCompany 
    {
        public AccountGroup Group { get; private set; } = AccountGroup.Companies;

    }
}
