using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.ApplicationLayer.Models.Users
{
    public class FacilityRegistrationRequest
    {
        public Guid UserId { get; set; }
        public string FacilityName { get; set; } = string.Empty;
        public string FacilityAddress { get; set; } = string.Empty;
        public string FacilityPhoneNumber { get; set; } = string.Empty;
        public string FacilityEmail { get; set; } = string.Empty;
        public FacilityType FacilityType { get; set; }

        
    }
    
}
