using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.DomainLayers.Enums
{
    public enum ContractStatus { Draft, PendingSignature, Active, Expired, Terminated, Cancelled }

    public enum ContractSide { A, B }
}
