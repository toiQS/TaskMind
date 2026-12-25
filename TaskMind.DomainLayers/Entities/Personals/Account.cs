using System;
using System.Collections.Generic;
using System.Text;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.Personals
{
    public abstract class Account : EntityBase
    {
        public string Name { get; private set; }
        public Address Address { get; private set; } 
    }
}
