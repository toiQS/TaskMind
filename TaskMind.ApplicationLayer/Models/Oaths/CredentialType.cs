using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.ApplicationLayer.Models.Oaths
{
    public enum CredentialType
    {
        None = 0,
        Drive = 1,
        Translate = 2,
        Gmail = 3,
    }
    public class InputCredential 
    {
        public CredentialType Type { get; set; }
        public string Path { get; set; }
    }
}
